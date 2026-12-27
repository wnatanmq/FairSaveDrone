using System;
using System.Numerics;

namespace Rescuer.Core
{
    /// <summary>Tunable battery and damage attributes. Battery is in percent, rotor health in [0, 1].</summary>
    [Serializable]
    public class DroneConditionSpec
    {
        /// <summary>Battery % per second just hovering.</summary>
        public float hoverDrain = 0.3f;
        /// <summary>Extra battery % per second at full stick.</summary>
        public float moveDrain = 0.3f;

        /// <summary>Touches slower than this (m/s) are free.</summary>
        public float safeImpactSpeed = 0.6f;
        /// <summary>Battery % lost per m/s above the safe speed.</summary>
        public float impactDrain = 1.5f;
        /// <summary>Rotor health lost per m/s above the safe speed, shared by the rotors that hit.</summary>
        public float impactDamage = 0.08f;

        /// <summary>Battery % per second while a propeller scrapes at full force.</summary>
        public float scrapeDrain = 1f;
        /// <summary>Rotor health per second while a propeller scrapes at full force.</summary>
        public float scrapeDamage = 0.05f;
        /// <summary>Share of speed kept while a propeller scrapes at full force.</summary>
        public float scrapeSpeedFactor = 0.75f;

        /// <summary>Share of speed kept with all rotors ruined.</summary>
        public float ruinedSpeedFactor = 0.6f;
        /// <summary>Drift in m/s towards a ruined rotor.</summary>
        public float ruinedPull = 0.5f;
    }

    [Serializable]
    public class MaintenanceSpec
    {
        /// <summary>Battery % restored per second.</summary>
        public float recharge = 20f;
        /// <summary>Health restored per second on every rotor.</summary>
        public float repair = 0.2f;
    }

    /// <summary>
    /// Battery and the four rotors. Rotor order: front-left, front-right, back-left, back-right.
    /// Damage never kills the drone by itself; it makes it slower and pulls it to the weak side.
    /// </summary>
    public class DroneCondition
    {
        public const int RotorCount = 4;

        // (right, forward) direction of each rotor arm.
        static readonly Vector2[] Arms =
        {
            Vector2.Normalize(new Vector2(-1, 1)), Vector2.Normalize(new Vector2(1, 1)),
            Vector2.Normalize(new Vector2(-1, -1)), Vector2.Normalize(new Vector2(1, -1)),
        };

        readonly DroneConditionSpec spec;
        readonly float[] rotors = { 1f, 1f, 1f, 1f };

        readonly float drainScale;

        /// <param name="drainScale">Below 1 the battery lasts longer.</param>
        public DroneCondition(DroneConditionSpec spec, float drainScale = 1f)
        {
            this.spec = spec;
            this.drainScale = drainScale;
        }

        /// <summary>Remaining battery, 0 to 100.</summary>
        public float Battery { get; private set; } = 100f;
        public bool IsDown => Battery <= 0f;
        public float Rotor(int index) => rotors[index];
        public float AverageDamage => 1f - (rotors[0] + rotors[1] + rotors[2] + rotors[3]) / RotorCount;
        public float SpeedFactor => 1f + (spec.ruinedSpeedFactor - 1f) * AverageDamage;

        /// <summary>Drift as (right, forward), m/s. Damage on opposite rotors cancels out.</summary>
        public Vector2 Pull
        {
            get
            {
                var sum = Vector2.Zero;
                for (int i = 0; i < RotorCount; i++) sum += Arms[i] * (1f - rotors[i]);
                return sum * spec.ruinedPull;
            }
        }

        /// <summary>
        /// How much of a contact each rotor takes, adding up to 1 (or 0 when only the belly touches).
        /// The direction points from the drone to the obstacle: X right, Y up, Z forward.
        /// </summary>
        public static Vector4 ContactShare(Vector3 direction)
        {
            if (direction.Y > 0.7f) return new Vector4(0.25f); // Ceiling: the propellers are on top.
            if (direction.Y < -0.7f) return Vector4.Zero;      // Floor: landing gear.

            var flat = Vector2.Normalize(new Vector2(direction.X, direction.Z));
            var share = new Vector4(
                MathF.Max(0f, Vector2.Dot(flat, Arms[0])), MathF.Max(0f, Vector2.Dot(flat, Arms[1])),
                MathF.Max(0f, Vector2.Dot(flat, Arms[2])), MathF.Max(0f, Vector2.Dot(flat, Arms[3])));
            return share / (share.X + share.Y + share.Z + share.W);
        }

        /// <param name="throttle">Stick deflection, 0 to 1.</param>
        public void Tick(float throttle, float dt) =>
            Drain((spec.hoverDrain + spec.moveDrain * Math.Clamp(throttle, 0f, 1f)) * dt);

        /// <summary>Returns true when the hit was hard enough to cost something.</summary>
        public bool Impact(Vector4 share, float speed)
        {
            float excess = speed - spec.safeImpactSpeed;
            if (excess <= 0f) return false;
            Drain(excess * spec.impactDrain);
            Damage(share * (excess * spec.impactDamage));
            return true;
        }

        /// <param name="intensity">0 is barely touching, 1 is full force.</param>
        public void Scrape(Vector4 share, float intensity, float dt)
        {
            Drain(spec.scrapeDrain * intensity * dt);
            Damage(share * (spec.scrapeDamage * intensity * dt));
        }

        /// <summary>Recharges and repairs. Returns false when there is nothing left to do.</summary>
        public bool Service(MaintenanceSpec spec, float dt)
        {
            bool needed = Battery < 99f || AverageDamage > 0f; // Hovering always drains a little.
            Battery = MathF.Min(100f, Battery + spec.recharge * dt);
            for (int i = 0; i < RotorCount; i++) rotors[i] = MathF.Min(1f, rotors[i] + spec.repair * dt);
            return needed;
        }

        void Drain(float amount) => Battery = MathF.Max(0f, Battery - amount * drainScale);

        void Damage(Vector4 amount)
        {
            rotors[0] = MathF.Max(0f, rotors[0] - amount.X);
            rotors[1] = MathF.Max(0f, rotors[1] - amount.Y);
            rotors[2] = MathF.Max(0f, rotors[2] - amount.Z);
            rotors[3] = MathF.Max(0f, rotors[3] - amount.W);
        }
    }
}
