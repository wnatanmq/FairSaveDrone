using System;

namespace Rescuer.Core
{
    [Serializable]
    public class RescueMissionSpec
    {
        /// <summary>Farthest distance at which a victim can be confirmed, in metres.</summary>
        public float scanRange = 3f;
        /// <summary>How far from the centre of the view the victim may be, in degrees.</summary>
        public float scanAngle = 20f;
        /// <summary>Seconds of holding the confirm button.</summary>
        public float scanTime = 1.5f;
    }

    public enum RescuePhase { Searching, Returning, Completed }

    /// <summary>Find the victim, confirm them, get back to base.</summary>
    public class RescueMission
    {
        readonly RescueMissionSpec spec;

        public RescueMission(RescueMissionSpec spec) => this.spec = spec;

        public RescuePhase Phase { get; private set; }
        /// <summary>0 to 1. Lost when the victim leaves the view or the button is released.</summary>
        public float ScanProgress { get; private set; }
        /// <summary>Seconds flown, frozen once the mission is completed.</summary>
        public float Elapsed { get; private set; }

        public void Tick(bool canScan, bool confirmHeld, bool atBase, float dt)
        {
            if (Phase == RescuePhase.Completed) return;
            Elapsed += dt;

            if (Phase == RescuePhase.Returning)
            {
                if (atBase) Phase = RescuePhase.Completed;
                return;
            }

            ScanProgress = canScan && confirmHeld ? ScanProgress + dt / MathF.Max(spec.scanTime, 0.01f) : 0f;
            if (ScanProgress < 1f) return;
            ScanProgress = 1f;
            Phase = RescuePhase.Returning;
        }
    }
}
