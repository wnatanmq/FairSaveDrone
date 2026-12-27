using System;

namespace Rescuer.Core
{
    [Serializable]
    public class AftershockSpec
    {
        /// <summary>Seconds until the first strike, picked between these two.</summary>
        public float firstMin = 40f, firstMax = 55f;
        /// <summary>Seconds between strikes.</summary>
        public float intervalMin = 45f, intervalMax = 65f;
        /// <summary>Seconds of rumble before the strike.</summary>
        public float warning = 3f;
        /// <summary>Seconds of rumble fading out after it.</summary>
        public float fade = 2f;
        /// <summary>Passages that try to open and to close in each strike.</summary>
        public int opened = 2, closed = 4;
    }

    /// <summary>Says when the ground shakes. The same random source always gives the same times.</summary>
    public class AftershockClock
    {
        readonly AftershockSpec spec;
        readonly Random random;
        float untilStrike, sinceStrike = float.PositiveInfinity;

        public AftershockClock(AftershockSpec spec, Random random)
        {
            this.spec = spec;
            this.random = random;
            untilStrike = Between(spec.firstMin, spec.firstMax);
        }

        /// <summary>Rumble strength, 0 to 1. Peaks at the strike.</summary>
        public float Intensity { get; private set; }
        /// <summary>The rumble is announcing a strike that has not happened yet.</summary>
        public bool Warning => untilStrike <= spec.warning;
        public float SinceStrike => sinceStrike;

        /// <summary>Returns true on the tick in which the building changes.</summary>
        public bool Tick(float dt)
        {
            untilStrike -= dt;
            sinceStrike += dt;
            bool strike = untilStrike <= 0f;
            if (strike)
            {
                sinceStrike = 0f;
                untilStrike = Between(spec.intervalMin, spec.intervalMax);
            }
            float rising = Warning ? 1f - untilStrike / MathF.Max(spec.warning, 0.01f) : 0f;
            float fading = 1f - sinceStrike / MathF.Max(spec.fade, 0.01f);
            Intensity = Math.Clamp(MathF.Max(rising, fading), 0f, 1f);
            return strike;
        }

        float Between(float min, float max) => min + (max - min) * (float)random.NextDouble();
    }
}
