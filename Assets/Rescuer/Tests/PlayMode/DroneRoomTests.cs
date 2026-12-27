using System.Collections;
using NUnit.Framework;
using Rescuer.Core;
using Rescuer.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Flies the real scene. The door is centred on x = 0, in the wall at z = 0.</summary>
public class DroneRoomTests
{
    DroneController drone;

    [UnitySetUp]
    public IEnumerator Load()
    {
        Application.runInBackground = true;
        yield return SceneManager.LoadSceneAsync("DroneRoom");
        drone = Object.FindFirstObjectByType<DroneController>();
        drone.GetComponent<DronePlayerInput>().enabled = false;
        Time.timeScale = 4f; // Same physics step, just more of them per frame.
        yield return new WaitForFixedUpdate();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.timeScale = 1f;
        yield break;
    }

    IEnumerator Fly(DroneCommand command, float seconds)
    {
        drone.Command = command;
        for (float t = 0f; t < seconds; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
    }

    [UnityTest]
    public IEnumerator StopsWithinHalfASecond()
    {
        yield return Fly(new DroneCommand { Forward = 1f }, 0.7f);
        Assert.Greater(drone.Velocity.magnitude, drone.Config.flight.maxSpeed * 0.95f);
        yield return Fly(default, 0.5f);
        Assert.Less(drone.Velocity.magnitude, 0.01f);
    }

    [UnityTest]
    public IEnumerator HoversInPlace()
    {
        Vector3 start = drone.transform.position;
        yield return Fly(default, 1f);
        Assert.Less(Vector3.Distance(start, drone.transform.position), 0.01f);
    }

    [UnityTest]
    public IEnumerator CrossesDoorHoldingForward([Values(-0.35f, 0f, 0.35f)] float offset)
    {
        // At 0.35 m off-centre the drone clips the frame; it must slide through, not get stuck.
        var body = drone.GetComponent<Rigidbody>();
        body.position = new Vector3(offset, body.position.y, body.position.z);
        yield return Fly(new DroneCommand { Forward = 1f }, 2.2f);
        Assert.Greater(drone.transform.position.z, 0.5f);
    }

    [UnityTest]
    public IEnumerator StaysInsideWhenPushingAgainstWalls()
    {
        yield return Fly(new DroneCommand { Right = 1f, Up = 1f, Forward = -1f }, 3f);
        Vector3 p = drone.transform.position;
        Assert.That(p.x, Is.InRange(-3f, 3f));
        Assert.That(p.y, Is.InRange(0f, 2.8f));
        Assert.That(p.z, Is.InRange(-5f, 0f));
    }

    [UnityTest]
    public IEnumerator HittingTheWallCostsBatteryAndScrapesTheSideThatTouched()
    {
        float before = drone.Condition.Battery;
        yield return Fly(new DroneCommand { Right = 1f }, 2f);
        Assert.Less(drone.Condition.Battery, before - 3f);
        Assert.Less(drone.Condition.Rotor(1), 1f);
        Assert.Less(drone.Condition.Rotor(3), 1f);
        Assert.AreEqual(1f, drone.Condition.Rotor(0), 0.0001f);
        Assert.Greater(drone.Scraping, 0.9f);
        Assert.Greater(drone.GetComponent<DroneAudio>().ScrapeVolume, 0.3f);

        yield return Fly(new DroneCommand { Right = -1f }, 0.5f);
        Assert.AreEqual(0f, drone.Scraping);
        Assert.Less(drone.GetComponent<DroneAudio>().ScrapeVolume, 0.05f);
    }

    [UnityTest]
    public IEnumerator EmptyBatteryDropsTheDroneAndRespawnRestoresIt()
    {
        drone.Condition.Tick(1f, 10000f);
        yield return Fly(new DroneCommand { Up = 1f }, 1.5f);
        Assert.Less(drone.transform.position.y, 0.3f);
        Assert.Less(drone.Velocity.magnitude, 0.05f);

        drone.Respawn();
        yield return Fly(default, 0.5f);
        Assert.AreEqual(1.3f, drone.transform.position.y, 0.01f);
        Assert.Greater(drone.Condition.Battery, 99f);
    }

    // Yaw stays at 0 while travelling, so stick axes match world axes.
    IEnumerator FlyTo(Vector3 target)
    {
        for (float t = 0f; t < 6f; t += Time.fixedDeltaTime)
        {
            Vector3 stick = Vector3.ClampMagnitude((target - drone.transform.position) * 1.5f, 1f);
            if (stick.magnitude < 0.1f) break;
            drone.Command = new DroneCommand { Right = stick.x, Up = stick.y, Forward = stick.z };
            yield return new WaitForFixedUpdate();
        }
        Assert.Less(Vector3.Distance(target, drone.transform.position), 0.2f, "Could not reach " + target);
        yield return Fly(default, 0.4f);
    }

    [UnityTest]
    public IEnumerator FullMissionFindConfirmReturnAndMaintenance()
    {
        var controller = Object.FindFirstObjectByType<RescueMissionController>();
        yield return FlyTo(new Vector3(0f, 1.3f, 0.6f));
        drone.Look(40f, 5f);
        yield return Fly(new DroneCommand { Confirm = true }, 0.3f);
        Assert.AreEqual(-1, controller.VictimInView, "The fallen cabinet should hide the victim from the door.");
        drone.Look(-40f, -5f);

        yield return FlyTo(new Vector3(0f, 1.3f, 3.5f));
        yield return FlyTo(new Vector3(0.6f, 1.2f, 3.5f));
        drone.Look(90f, 12f);
        yield return Fly(default, 0.2f);
        Assert.IsTrue(controller.CanScan);
        yield return Fly(new DroneCommand { Confirm = true }, 1.7f);
        Assert.AreEqual(RescuePhase.Returning, controller.Mission.Phase);
        drone.Look(-90f, -12f);

        drone.Condition.Scrape(new System.Numerics.Vector4(0.25f), 1f, 20f);
        float battery = drone.Condition.Battery, damage = drone.Condition.AverageDamage;
        yield return FlyTo(new Vector3(0f, 1.3f, 3.5f));
        yield return FlyTo(new Vector3(0f, 1.3f, -4f));
        Assert.AreEqual(RescuePhase.Returning, controller.Mission.Phase, "Hovering above the base is not landing.");
        yield return Fly(new DroneCommand { Up = -1f }, 1.5f);
        Assert.AreEqual(RescuePhase.Completed, controller.Mission.Phase);
        yield return Fly(default, 3f);
        Assert.Greater(drone.Condition.Battery, battery);
        Assert.Less(drone.Condition.AverageDamage, damage);

        drone.Respawn();
        Assert.AreEqual(RescuePhase.Searching, controller.Mission.Phase);
    }
}
