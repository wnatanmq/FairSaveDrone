using System;
using System.Numerics;
using NUnit.Framework;
using Rescuer.Core;

public class DroneConditionTests
{
    readonly DroneConditionSpec spec = new DroneConditionSpec();
    DroneCondition drone;

    [SetUp] public void SetUp() => drone = new DroneCondition(spec);

    [Test]
    public void GentleTouchIsFree()
    {
        Assert.IsFalse(drone.Impact(DroneCondition.ContactShare(Vector3.UnitZ), spec.safeImpactSpeed));
        Assert.AreEqual(100f, drone.Battery);
    }

    [Test]
    public void FrontalHitDamagesOnlyFrontRotorsAndCostsBattery()
    {
        Assert.IsTrue(drone.Impact(DroneCondition.ContactShare(Vector3.UnitZ), 3f));
        Assert.Less(drone.Battery, 100f);
        Assert.Less(drone.Rotor(0), 1f);
        Assert.AreEqual(drone.Rotor(0), drone.Rotor(1), 0.0001f);
        Assert.AreEqual(1f, drone.Rotor(2), 0.0001f);
        Assert.AreEqual(1f, drone.Rotor(3), 0.0001f);
    }

    [Test]
    public void DamagedRightSidePullsRight()
    {
        drone.Impact(DroneCondition.ContactShare(Vector3.UnitX), 5f);
        Assert.Greater(drone.Pull.X, 0f);
        Assert.AreEqual(0f, drone.Pull.Y, 0.0001f);
    }

    [Test]
    public void FloorSparesRotorsAndCeilingHitsAllFour()
    {
        Assert.AreEqual(Vector4.Zero, DroneCondition.ContactShare(-Vector3.UnitY));
        Assert.AreEqual(new Vector4(0.25f), DroneCondition.ContactShare(Vector3.UnitY));
    }

    [Test]
    public void RuinedRotorsNeverDownTheDroneButEmptyBatteryDoes()
    {
        drone.Scrape(new Vector4(0.25f), 1f, 90f);
        Assert.AreEqual(1f, drone.AverageDamage, 0.0001f);
        Assert.AreEqual(spec.ruinedSpeedFactor, drone.SpeedFactor, 0.0001f);
        Assert.IsFalse(drone.IsDown);
        drone.Tick(1f, 1000f);
        Assert.IsTrue(drone.IsDown);
    }

    [Test]
    public void SynthesisedSoundsAreAudibleAndLoopWithoutAJump()
    {
        foreach (var loop in new[] { DroneSoundSynth.MotorLoop(44100), DroneSoundSynth.ScrapeLoop(44100), DroneSoundSynth.Crash(44100), DroneSoundSynth.KnockLoop(44100),
                     DroneSoundSynth.RumbleLoop(44100), DroneSoundSynth.Collapse(44100) })
        {
            float peak = 0f, energy = 0f;
            foreach (float x in loop)
            {
                Assert.IsFalse(float.IsNaN(x));
                peak = MathF.Max(peak, MathF.Abs(x));
                energy += x * x;
            }
            Assert.AreEqual(0.9f, peak, 0.001f);
            Assert.Greater(MathF.Sqrt(energy / loop.Length), 0.02f);
        }
        var motor = DroneSoundSynth.MotorLoop(44100);
        Assert.Less(MathF.Abs(motor[0] - motor[motor.Length - 1]), 0.2f);
    }
}
