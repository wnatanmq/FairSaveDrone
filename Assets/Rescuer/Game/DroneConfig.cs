using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    [CreateAssetMenu(menuName = "Rescuer/Drone Config")]
    public class DroneConfig : ScriptableObject
    {
        public DroneFlightSpec flight = new DroneFlightSpec();
        public DroneConditionSpec condition = new DroneConditionSpec();

        [Header("Camera")]
        public float maxPitch = 80f;
        [Tooltip("Camera roll at full sideways speed, in degrees. 0 disables it.")]
        public float strafeRoll = 3f;
        [Tooltip("Shake in degrees while a propeller scrapes or a rotor is badly damaged. 0 disables it.")]
        public float shake = 1.2f;

        [Header("Look")]
        [Tooltip("Degrees per mouse count.")]
        public float mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick.")]
        public float stickLookSpeed = 130f;

        [Header("Sound")]
        [Range(0f, 1f)] public float motorVolume = 0.18f;
        [Range(0f, 1f)] public float scrapeVolume = 0.7f;
        [Range(0f, 1f)] public float crashVolume = 0.8f;
    }
}
