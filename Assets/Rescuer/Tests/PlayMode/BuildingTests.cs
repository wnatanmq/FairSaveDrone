using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rescuer.Core;
using Rescuer.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// A bot that knows the plan flies the real building, most urgent victim first, while
/// aftershocks far more frequent than in the game keep changing it.
/// </summary>
public class BuildingTests
{
    const float Cruise = 1.2f;
    DroneController drone;
    RescueMissionController controller;

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.timeScale = 1f;
        BuildingBuilder.NextSeed = null;
        yield break;
    }

    [UnityTest]
    public IEnumerator BotMarksEveryVictimAndReturns([Values(1, 2, 3, 4, 5, 6)] int seed)
    {
        Application.runInBackground = true;
        BuildingBuilder.NextSeed = seed;
        yield return SceneManager.LoadSceneAsync("Building");
        drone = Object.FindFirstObjectByType<DroneController>();
        controller = Object.FindFirstObjectByType<RescueMissionController>();
        drone.GetComponent<DronePlayerInput>().enabled = false;
        yield return new WaitForFixedUpdate();
        controller.Building.Aftershocks.Configure(new AftershockSpec
            { firstMin = 3f, firstMax = 5f, intervalMin = 4f, intervalMax = 6f, warning = 1f, fade = 1f });
        Time.timeScale = 6f; // Same physics step, just more of them per frame.

        var plan = controller.Building.Plan;
        Assert.AreEqual(seed, plan.Seed);
        int room = BuildingPlan.StairCell;
        yield return FlyTo(BuildingBuilder.RoomCenter(room) + Vector3.up * Cruise);

        foreach (int i in Enumerable.Range(0, 3).OrderBy(i => plan.Victims[i].Severity))
        {
            yield return Follow(plan, room, plan.Victims[i].Room);
            room = plan.Victims[i].Room;
            yield return LookAt(controller.Victims[i].ScanPoint);
            Assert.AreEqual(i, controller.VictimInView, $"Seed {seed}: victim {i} is not visible from the middle of the room.");
            Assert.IsTrue(controller.CanScan);
            yield return Hold(new DroneCommand { Confirm = true }, 1.7f);
            Assert.AreEqual(VictimStatus.Marked, controller.Mission.Status(i));
            yield return LookAt(drone.Eye.position + Vector3.forward);
        }

        yield return Follow(plan, room, BuildingPlan.StairCell);
        yield return FlyTo(controller.Base.transform.position + Vector3.up * Cruise);
        yield return Hold(new DroneCommand { Up = -1f }, 1.5f);
        Assert.AreEqual(RescuePhase.Completed, controller.Mission.Phase);
        Assert.IsFalse(controller.Mission.DroneLost);
        Debug.Log($"BOT seed {seed}: {controller.Mission.Elapsed:0} s, battery {drone.Condition.Battery:0}%, damage {drone.Condition.AverageDamage:0.00}, passages {plan.Passages.Count}");
    }

    IEnumerator Follow(BuildingPlan plan, int from, int to)
    {
        int room = from;
        for (int guard = 0; room != to; guard++)
        {
            Assert.Less(guard, 60, "The bot is going in circles.");
            // Planned again at every room, because an aftershock may have changed the way.
            var passage = plan.FindPath(room, to)[0];
            int next = passage.Other(room);
            Vector3 a = BuildingBuilder.RoomCenter(room), b = BuildingBuilder.RoomCenter(next);
            Vector3 middle = BuildingBuilder.PassagePosition(passage);
            bool Collapsed() => !plan.TryGetPassage(passage.A, passage.B, out _)
                && Vector3.Distance(drone.transform.position, middle) > 0.9f
                && Vector3.Distance(drone.transform.position, a) < Vector3.Distance(drone.transform.position, b);

            if (a.y == b.y)
            {
                Vector2 heights = BuildingBuilder.OpeningHeights(passage.Kind);
                Vector3 up = Vector3.up * Mathf.Min((heights.x + heights.y) / 2f, Mathf.Max(heights.x + 0.5f, Cruise));
                yield return FlyTo(a + up);
                if (!Collapsed()) yield return FlyTo(b + up, Collapsed);
            }
            else if (!Collapsed()) yield return FlyTo(b + Vector3.up * Cruise, Collapsed);

            if (!Collapsed()) room = next;
            yield return FlyTo(BuildingBuilder.RoomCenter(room) + Vector3.up * Cruise);
        }
    }

    // Yaw is 0 while travelling, so stick axes match world axes.
    IEnumerator FlyTo(Vector3 target, System.Func<bool> abort = null)
    {
        for (float t = 0f; t < 8f; t += Time.fixedDeltaTime)
        {
            if (abort != null && abort()) yield break;
            Vector3 to = target - drone.transform.position;
            if (to.magnitude < 0.12f) break;
            Vector3 stick = Vector3.ClampMagnitude(to * 1.5f, 1f);
            if (stick.magnitude < 0.25f) stick = stick.normalized * 0.25f;
            drone.Command = new DroneCommand { Right = stick.x, Up = stick.y, Forward = stick.z };
            yield return new WaitForFixedUpdate();
        }
        Assert.Less(Vector3.Distance(target, drone.transform.position), 0.25f, $"Stuck at {drone.transform.position} going to {target}");
        drone.Command = default;
    }

    IEnumerator LookAt(Vector3 point)
    {
        yield return Hold(default, 0.4f);
        Vector3 euler = Quaternion.LookRotation(point - drone.Eye.position).eulerAngles, now = drone.Eye.eulerAngles;
        drone.Look(Mathf.DeltaAngle(now.y, euler.y), Mathf.DeltaAngle(now.x, euler.x));
        yield return Hold(default, 0.3f);
    }

    IEnumerator Hold(DroneCommand command, float seconds)
    {
        drone.Command = command;
        for (float t = 0f; t < seconds; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
    }
}
