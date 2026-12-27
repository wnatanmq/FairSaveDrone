using System;
using System.Numerics;
using NUnit.Framework;
using Rescuer.Core;

public class DroneFlightTests
{
    const float Dt = 0.02f;
    readonly DroneFlightSpec spec = new DroneFlightSpec();

    Vector3 Run(Vector3 v, DroneCommand c, float seconds, float yaw = 0f)
    {
        int steps = (int)MathF.Ceiling(seconds / Dt);
        for (int i = 0; i < steps; i++) v = DroneFlight.Step(spec, v, c, yaw, Dt);
        return v;
    }

    [Test]
    public void ReachesTopSpeedAndNeverExceedsItDiagonally()
    {
        var v = Run(Vector3.Zero, new DroneCommand { Forward = 1f, Right = 1f }, 2f);
        Assert.AreEqual(spec.maxSpeed, v.Length(), 0.001f);
    }

    [Test]
    public void ReleasingTheStickStopsWithinSpecTime()
    {
        var v = new Vector3(0f, spec.maxVerticalSpeed, spec.maxSpeed);
        v = Run(v, default, spec.stopTime + Dt);
        Assert.AreEqual(0f, v.Length(), 0.0001f);
    }

    [Test]
    public void ForwardFollowsYaw()
    {
        var v = Run(Vector3.Zero, new DroneCommand { Forward = 1f }, 2f, MathF.PI / 2f);
        Assert.AreEqual(spec.maxSpeed, v.X, 0.001f);
        Assert.AreEqual(0f, v.Z, 0.001f);
    }

    [Test]
    public void HoversWithoutInput() =>
        Assert.AreEqual(Vector3.Zero, Run(Vector3.Zero, default, 1f));
}
