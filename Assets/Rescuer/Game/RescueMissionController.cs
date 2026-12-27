using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>Feeds the mission rules with what the drone can see and where it is.</summary>
    public class RescueMissionController : MonoBehaviour
    {
        [SerializeField] DroneController drone;
        [SerializeField] Victim victim;
        [SerializeField] MaintenanceBase maintenanceBase;
        [SerializeField] RescueMissionSpec spec = new RescueMissionSpec();

        public DroneController Drone => drone;
        public MaintenanceBase Base => maintenanceBase;
        public RescueMission Mission { get; private set; }
        /// <summary>The victim is near the centre of the view with nothing in between, at any distance.</summary>
        public bool VictimInView { get; private set; }
        /// <summary>In view and close enough to confirm.</summary>
        public bool CanScan { get; private set; }

        void Awake() => Mission = new RescueMission(spec);

        void OnEnable() => drone.Respawned += Restart;
        void OnDisable() => drone.Respawned -= Restart;
        void Start() => victim.SetCalling(true);

        void Restart()
        {
            Mission = new RescueMission(spec);
            victim.SetCalling(true);
        }

        void FixedUpdate()
        {
            if (drone.Condition.IsDown)
            {
                VictimInView = CanScan = false;
                return;
            }

            Transform eye = drone.Eye;
            Vector3 toVictim = victim.ScanPoint - eye.position;
            VictimInView = Vector3.Angle(eye.forward, toVictim) <= spec.scanAngle && HasLineOfSight(eye.position);
            CanScan = VictimInView && toVictim.magnitude <= spec.scanRange;

            var before = Mission.Phase;
            Mission.Tick(CanScan, drone.Command.Confirm, maintenanceBase.DroneLanded, Time.fixedDeltaTime);
            if (before == RescuePhase.Searching && Mission.Phase != before) victim.SetCalling(false);
        }

        bool HasLineOfSight(Vector3 from) =>
            !Physics.Linecast(from, victim.ScanPoint, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(victim.transform);
    }
}
