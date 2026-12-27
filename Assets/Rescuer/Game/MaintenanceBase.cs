using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>Landing pad that recharges and repairs the drone while it sits on it.</summary>
    public class MaintenanceBase : MonoBehaviour
    {
        [SerializeField] DroneController drone;
        [SerializeField] MaintenanceSpec spec = new MaintenanceSpec();
        [SerializeField] float radius = 0.7f;
        [SerializeField] float height = 0.6f;

        public bool DroneLanded { get; private set; }
        public bool Working { get; private set; }

        void FixedUpdate()
        {
            Vector3 offset = drone.transform.position - transform.position;
            DroneLanded = !drone.Condition.IsDown && offset.y < height && new Vector2(offset.x, offset.z).magnitude < radius;
            Working = DroneLanded && drone.Condition.Service(spec, Time.fixedDeltaTime);
        }
    }
}
