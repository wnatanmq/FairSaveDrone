using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    [CreateAssetMenu(menuName = "Rescuer/Drone Config")]
    public class DroneConfig : ScriptableObject
    {
        public DroneFlightSpec flight = new DroneFlightSpec();

        [Header("Camera")]
        public float maxPitch = 80f;
        [Tooltip("Camera roll at full sideways speed, in degrees. 0 disables it.")]
        public float strafeRoll = 3f;

        [Header("Look")]
        [Tooltip("Degrees per mouse count.")]
        public float mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick.")]
        public float stickLookSpeed = 130f;
    }
}
