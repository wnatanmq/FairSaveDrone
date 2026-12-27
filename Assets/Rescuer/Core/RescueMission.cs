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

    /// <summary>Marked: the ground team is on its way and the clock stops. Lost: no signal any more.</summary>
    public enum VictimStatus { Waiting, Marked, Lost }

    /// <summary>Returning means nobody is left to look for; landing at the base ends the mission.</summary>
    public enum RescuePhase { Searching, Returning, Completed }

    /// <summary>
    /// Mark victims so the ground team can reach them, then land at the base.
    /// Holding the confirm button on the base ends the mission early.
    /// </summary>
    public class RescueMission
    {
        const int None = -1, EndMission = -2;

        readonly RescueMissionSpec spec;
        readonly VictimStatus[] status;
        readonly float[] timeLeft;
        int holdTarget = None;

        /// <param name="survivalTimes">Seconds each victim can wait; 0 or less means no limit.</param>
        public RescueMission(RescueMissionSpec spec, params float[] survivalTimes)
        {
            this.spec = spec;
            status = new VictimStatus[survivalTimes.Length];
            timeLeft = new float[survivalTimes.Length];
            for (int i = 0; i < timeLeft.Length; i++)
                timeLeft[i] = survivalTimes[i] > 0f ? survivalTimes[i] : float.PositiveInfinity;
        }

        public RescuePhase Phase { get; private set; }
        public bool DroneLost { get; private set; }
        /// <summary>0 to 1. Lost when the target leaves the view or the button is released.</summary>
        public float HoldProgress { get; private set; }
        /// <summary>Seconds flown, frozen once the mission is over.</summary>
        public float Elapsed { get; private set; }
        /// <summary>Moment the last victim was lost, or negative infinity.</summary>
        public float LastLossAt { get; private set; } = float.NegativeInfinity;

        public int VictimCount => status.Length;
        public VictimStatus Status(int victim) => status[victim];
        public float TimeLeft(int victim) => timeLeft[victim];

        public int Count(VictimStatus wanted)
        {
            int count = 0;
            foreach (var s in status) if (s == wanted) count++;
            return count;
        }

        /// <param name="scannable">Index of the victim in view and in range, or -1.</param>
        public void Tick(int scannable, bool confirmHeld, bool atBase, bool droneDown, float dt)
        {
            if (Phase == RescuePhase.Completed) return;
            if (droneDown)
            {
                DroneLost = true;
                Phase = RescuePhase.Completed;
                HoldProgress = 0f;
                return;
            }

            Elapsed += dt;
            for (int i = 0; i < status.Length; i++)
            {
                if (status[i] != VictimStatus.Waiting) continue;
                timeLeft[i] -= dt;
                if (timeLeft[i] > 0f) continue;
                timeLeft[i] = 0f;
                status[i] = VictimStatus.Lost;
                LastLossAt = Elapsed;
            }

            if (Phase == RescuePhase.Searching && Hold(scannable, confirmHeld, atBase, dt))
            {
                HoldProgress = 0f;
                if (holdTarget == EndMission) Phase = RescuePhase.Completed;
                else status[holdTarget] = VictimStatus.Marked;
                holdTarget = None;
            }

            if (Phase == RescuePhase.Searching && Count(VictimStatus.Waiting) == 0) Phase = RescuePhase.Returning;
            if (Phase == RescuePhase.Returning && atBase) Phase = RescuePhase.Completed;
        }

        bool Hold(int scannable, bool confirmHeld, bool atBase, float dt)
        {
            int target = !confirmHeld ? None
                : scannable >= 0 && status[scannable] == VictimStatus.Waiting ? scannable
                : atBase ? EndMission : None;
            if (target != holdTarget) HoldProgress = 0f;
            holdTarget = target;
            if (target == None) return false;
            HoldProgress = MathF.Min(1f, HoldProgress + dt / MathF.Max(spec.scanTime, 0.01f));
            return HoldProgress >= 1f;
        }
    }
}
