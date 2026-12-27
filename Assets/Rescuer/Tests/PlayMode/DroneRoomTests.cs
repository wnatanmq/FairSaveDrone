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
        yield return new WaitForFixedUpdate();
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
}
