using System.Collections.Generic;
using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>Feeds the mission rules with what the drone can see and where it is.</summary>
    public class RescueMissionController : MonoBehaviour
    {
        [SerializeField] DroneController drone;
        [SerializeField] List<Victim> victims = new List<Victim>();
        [SerializeField] MaintenanceBase maintenanceBase;
        [SerializeField] RescueMissionSpec spec = new RescueMissionSpec();

        public DroneController Drone => drone;
        public MaintenanceBase Base => maintenanceBase;
        /// <summary>Null in hand-made test rooms.</summary>
        public BuildingBuilder Building { get; private set; }
        public IReadOnlyList<Victim> Victims => victims;
        public RescueMission Mission { get; private set; }
        /// <summary>Waiting victim nearest the centre of the view with nothing in between, or -1.</summary>
        public int VictimInView { get; private set; } = -1;
        /// <summary>The victim in view is close enough to confirm.</summary>
        public bool CanScan { get; private set; }

        /// <summary>Called by the builder before this component wakes up.</summary>
        public void SetBuilding(BuildingBuilder building, List<Victim> found)
        {
            Building = building;
            victims = found;
        }

        void Awake() => Restart();
        void OnEnable() => drone.Respawned += Restart;
        void OnDisable() => drone.Respawned -= Restart;

        void Restart() => Mission = new RescueMission(spec, victims.ConvertAll(v => v.SurvivalTime).ToArray());

        void FixedUpdate()
        {
            bool down = drone.Condition.IsDown;
            VictimInView = down ? -1 : FindVictimInView();
            CanScan = VictimInView >= 0 && Vector3.Distance(drone.Eye.position, victims[VictimInView].ScanPoint) <= spec.scanRange;
            Mission.Tick(CanScan ? VictimInView : -1, drone.Command.Confirm, maintenanceBase.DroneLanded, down, Time.fixedDeltaTime);

            bool over = Mission.Phase == RescuePhase.Completed;
            for (int i = 0; i < victims.Count; i++)
                victims[i].SetCalling(!over && Mission.Status(i) == VictimStatus.Waiting);
        }

        int FindVictimInView()
        {
            Transform eye = drone.Eye;
            int best = -1;
            float bestAngle = spec.scanAngle;
            for (int i = 0; i < victims.Count; i++)
            {
                if (Mission.Status(i) != VictimStatus.Waiting) continue;
                float angle = Vector3.Angle(eye.forward, victims[i].ScanPoint - eye.position);
                if (angle > bestAngle || !HasLineOfSight(eye.position, victims[i])) continue;
                best = i;
                bestAngle = angle;
            }
            return best;
        }

        static bool HasLineOfSight(Vector3 from, Victim victim) =>
            !Physics.Linecast(from, victim.ScanPoint, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(victim.transform);
    }
}
