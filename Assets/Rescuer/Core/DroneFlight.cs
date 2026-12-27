using System;
using System.Numerics;

namespace Rescuer.Core
{
    /// <summary>Tunable flight attributes. Lives in data (see DroneConfig), never hard-coded in behaviour.</summary>
    [Serializable]
    public class DroneFlightSpec
    {
        /// <summary>Top horizontal speed, m/s.</summary>
        public float maxSpeed = 3.5f;
        /// <summary>Top climb/descent speed, m/s.</summary>
        public float maxVerticalSpeed = 2f;
        /// <summary>Seconds from standstill to top speed.</summary>
        public float accelerationTime = 0.45f;
        /// <summary>Seconds from top speed to standstill once the stick is released.</summary>
        public float stopTime = 0.35f;
    }

    /// <summary>Pilot intent, each axis in [-1, 1], relative to where the drone is facing.</summary>
    public struct DroneCommand
    {
        public float Right;
        public float Up;
        public float Forward;
    }

    /// <summary>
    /// Assisted flight: the stick asks for a velocity and the drone brakes by itself when released.
    /// Y is up, +Z is forward at yaw 0, and positive yaw turns right (same convention as Unity).
    /// </summary>
    public static class DroneFlight
    {
        public static Vector3 Step(DroneFlightSpec spec, Vector3 velocity, DroneCommand command, float yawRadians, float dt)
        {
            var stick = new Vector2(command.Right, command.Forward);
            if (stick.LengthSquared() > 1f) stick = Vector2.Normalize(stick);

            float sin = MathF.Sin(yawRadians), cos = MathF.Cos(yawRadians);
            var target = new Vector2(stick.X * cos + stick.Y * sin, stick.Y * cos - stick.X * sin) * spec.maxSpeed;
            var horizontal = Approach(new Vector2(velocity.X, velocity.Z), target, spec.maxSpeed, spec, dt);

            float climb = Math.Clamp(command.Up, -1f, 1f) * spec.maxVerticalSpeed;
            var vertical = Approach(new Vector2(velocity.Y, 0f), new Vector2(climb, 0f), spec.maxVerticalSpeed, spec, dt);

            return new Vector3(horizontal.X, vertical.X, horizontal.Y);
        }

        static Vector2 Approach(Vector2 current, Vector2 target, float topSpeed, DroneFlightSpec spec, float dt)
        {
            // Slowing down or changing direction uses the (stronger) brakes, so turns do not drift.
            bool braking = Vector2.Dot(target, current) < current.LengthSquared();
            float seconds = MathF.Max(braking ? spec.stopTime : spec.accelerationTime, 0.01f);
            float maxDelta = topSpeed / seconds * dt;

            var delta = target - current;
            float distance = delta.Length();
            return distance <= maxDelta ? target : current + delta / distance * maxDelta;
        }
    }
}
