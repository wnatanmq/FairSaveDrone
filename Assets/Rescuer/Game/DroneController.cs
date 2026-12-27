using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>Applies the flight model to a Rigidbody. Knows nothing about input devices.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class DroneController : MonoBehaviour
    {
        [SerializeField] DroneConfig config;
        [Tooltip("Child holding the camera. The body itself never rotates, so walls cannot turn the view.")]
        [SerializeField] Transform gimbal;

        Rigidbody body;
        Vector3 spawnPosition;
        float spawnYaw, yaw, pitch, roll;

        public DroneConfig Config => config;
        public DroneCommand Command { get; set; }
        public Vector3 Velocity => body.linearVelocity;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            spawnPosition = body.position;
            spawnYaw = yaw = gimbal.eulerAngles.y;
        }

        public void Look(float yawDegrees, float pitchDegrees)
        {
            yaw = Mathf.Repeat(yaw + yawDegrees, 360f);
            pitch = Mathf.Clamp(pitch + pitchDegrees, -config.maxPitch, config.maxPitch);
        }

        public void Respawn()
        {
            Command = default;
            body.linearVelocity = Vector3.zero;
            body.position = transform.position = spawnPosition;
            yaw = spawnYaw;
            pitch = roll = 0f;
        }

        void FixedUpdate()
        {
            // Start from the body's real velocity: speed lost against a wall stays lost.
            Vector3 v = body.linearVelocity;
            var next = DroneFlight.Step(config.flight, new System.Numerics.Vector3(v.x, v.y, v.z),
                Command, yaw * Mathf.Deg2Rad, Time.fixedDeltaTime);
            body.linearVelocity = new Vector3(next.X, next.Y, next.Z);
        }

        void LateUpdate()
        {
            float sideways = Vector3.Dot(body.linearVelocity, Quaternion.Euler(0f, yaw, 0f) * Vector3.right);
            float targetRoll = -config.strafeRoll * sideways / Mathf.Max(config.flight.maxSpeed, 0.01f);
            roll = Mathf.Lerp(roll, targetRoll, 1f - Mathf.Exp(-10f * Time.deltaTime));
            gimbal.localRotation = Quaternion.Euler(pitch, yaw, roll);
        }
    }
}
