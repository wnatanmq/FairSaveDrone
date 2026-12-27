using NUnit.Framework;
using Rescuer.Core;

public class RescueMissionTests
{
    readonly RescueMissionSpec spec = new RescueMissionSpec();
    RescueMission mission;

    [SetUp] public void SetUp() => mission = new RescueMission(spec);

    [Test]
    public void LosingSightRestartsTheConfirmation()
    {
        mission.Tick(true, true, false, spec.scanTime * 0.9f);
        mission.Tick(false, true, false, 0.02f);
        Assert.AreEqual(0f, mission.ScanProgress);
        mission.Tick(true, true, false, spec.scanTime * 0.9f);
        Assert.AreEqual(RescuePhase.Searching, mission.Phase);
    }

    [Test]
    public void SeeingWithoutConfirmingIsNotEnough()
    {
        mission.Tick(true, false, true, 10f);
        Assert.AreEqual(RescuePhase.Searching, mission.Phase);
    }

    [Test]
    public void BaseOnlyCompletesAfterConfirmation()
    {
        mission.Tick(false, false, true, 1f);
        Assert.AreEqual(RescuePhase.Searching, mission.Phase);
        mission.Tick(true, true, false, spec.scanTime);
        Assert.AreEqual(RescuePhase.Returning, mission.Phase);
        mission.Tick(false, false, true, 1f);
        Assert.AreEqual(RescuePhase.Completed, mission.Phase);
        float time = mission.Elapsed;
        mission.Tick(false, false, true, 5f);
        Assert.AreEqual(time, mission.Elapsed);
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
