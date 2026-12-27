using NUnit.Framework;
using Rescuer.Core;

public class RescueMissionTests
{
    readonly RescueMissionSpec spec = new RescueMissionSpec();
    RescueMission mission;

    [SetUp] public void SetUp() => mission = new RescueMission(spec, 0f);

    [Test]
    public void LosingSightRestartsTheConfirmation()
    {
        mission.Tick(0, true, false, false, spec.scanTime * 0.9f);
        mission.Tick(-1, true, false, false, 0.02f);
        Assert.AreEqual(0f, mission.HoldProgress);
        mission.Tick(0, true, false, false, spec.scanTime * 0.9f);
        Assert.AreEqual(RescuePhase.Searching, mission.Phase);
    }

    [Test]
    public void SeeingWithoutConfirmingIsNotEnough()
    {
        mission.Tick(0, false, true, false, 10f);
        Assert.AreEqual(RescuePhase.Searching, mission.Phase);
    }

    [Test]
    public void BaseOnlyCompletesAfterConfirmation()
    {
        mission.Tick(-1, false, true, false, 1f);
        Assert.AreEqual(RescuePhase.Searching, mission.Phase);
        mission.Tick(0, true, false, false, spec.scanTime);
        Assert.AreEqual(RescuePhase.Returning, mission.Phase);
        mission.Tick(-1, false, true, false, 1f);
        Assert.AreEqual(RescuePhase.Completed, mission.Phase);
        float time = mission.Elapsed;
        mission.Tick(-1, false, true, false, 5f);
        Assert.AreEqual(time, mission.Elapsed);
    }

    [Test]
    public void VictimsAreLostOnTimeButMarkedOnesAreSafe()
    {
        mission = new RescueMission(spec, 10f, 20f);
        mission.Tick(0, true, false, false, spec.scanTime);
        mission.Tick(-1, false, false, false, 15f);
        Assert.AreEqual(VictimStatus.Marked, mission.Status(0));
        Assert.AreEqual(RescuePhase.Searching, mission.Phase);
        mission.Tick(-1, false, false, false, 5f);
        Assert.AreEqual(VictimStatus.Lost, mission.Status(1));
        Assert.AreEqual(RescuePhase.Returning, mission.Phase);
    }

    [Test]
    public void LandingToRechargeDoesNotEndTheMissionButHoldingConfirmDoes()
    {
        mission = new RescueMission(spec, 100f, 100f);
        mission.Tick(-1, false, true, false, 10f);
        Assert.AreEqual(RescuePhase.Searching, mission.Phase);
        mission.Tick(-1, true, true, false, spec.scanTime);
        Assert.AreEqual(RescuePhase.Completed, mission.Phase);
        Assert.IsFalse(mission.DroneLost);
    }

    [Test]
    public void LosingTheDroneEndsTheMissionAndKeepsWhoWasMarked()
    {
        mission = new RescueMission(spec, 100f, 100f);
        mission.Tick(1, true, false, false, spec.scanTime);
        mission.Tick(-1, false, false, true, 0.02f);
        Assert.AreEqual(RescuePhase.Completed, mission.Phase);
        Assert.IsTrue(mission.DroneLost);
        Assert.AreEqual(1, mission.Count(VictimStatus.Marked));
    }

    [Test]
    public void MaintenanceRestoresBatteryAndRotorsThenReportsDone()
    {
        var drone = new DroneCondition(new DroneConditionSpec());
        drone.Tick(1f, 100f);
        drone.Scrape(new System.Numerics.Vector4(0.25f), 1f, 10f);
        var service = new MaintenanceSpec();
        Assert.IsTrue(drone.Service(service, 0.1f));
        drone.Service(service, 60f);
        Assert.AreEqual(100f, drone.Battery);
        Assert.AreEqual(0f, drone.AverageDamage, 0.0001f);
        Assert.IsFalse(drone.Service(service, 0.1f));
    }
}
