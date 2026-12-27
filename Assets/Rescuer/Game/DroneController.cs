using System;
using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>Applies the flight and condition models to a Rigidbody. Knows nothing about input devices.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class DroneController : MonoBehaviour
    {
        [SerializeField] DroneConfig config;
        [Tooltip("Child holding the camera. The body itself never rotates, so walls cannot turn the view.")]
        [SerializeField] Transform gimbal;

        Rigidbody body;
        SphereCollider hull;
        PhysicsMaterial flyingMaterial;
        Vector3 spawnPosition;
        float spawnYaw, yaw, pitch, roll, kick;
        System.Numerics.Vector4 scrapeShare;
        float scrapeIntensity;

        public DroneConfig Config => config;
        public DroneCommand Command { get; set; }
        public DroneCondition Condition { get; private set; }
        /// <summary>Where the camera is and what it looks at.</summary>
        public Transform Eye => gimbal;
        public Vector3 Velocity => body.linearVelocity;

        /// <summary>How hard a propeller is rubbing right now, 0 to 1.</summary>
        public float Scraping { get; private set; }
        /// <summary>Battery use multiplier. Set it before the drone wakes up.</summary>
        public float DrainScale { get; set; } = 1f;
        /// <summary>Extra camera shake in degrees, set by the environment.</summary>
        public float ExternalShake { get; set; }
        /// <summary>Raised on a hit that cost something, with its speed in m/s.</summary>
        public event Action<float> Crashed;
        public event Action Respawned;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            hull = GetComponent<SphereCollider>();
            flyingMaterial = hull.sharedMaterial;
            spawnPosition = body.position;
            spawnYaw = yaw = gimbal.eulerAngles.y;
            Condition = new DroneCondition(config.condition, DrainScale);
        }

        public void Look(float yawDegrees, float pitchDegrees)
        {
            if (Condition.IsDown) return;
            yaw = Mathf.Repeat(yaw + yawDegrees, 360f);
            pitch = Mathf.Clamp(pitch + pitchDegrees, -config.maxPitch, config.maxPitch);
        }

        /// <summary>Back to the start with a repaired, fully charged drone.</summary>
        public void Respawn()
        {
            Command = default;
            Condition = new DroneCondition(config.condition, DrainScale);
            body.useGravity = false;
            hull.sharedMaterial = flyingMaterial;
            body.linearVelocity = Vector3.zero;
            body.position = transform.position = spawnPosition;
            yaw = spawnYaw;
            pitch = roll = kick = Scraping = scrapeIntensity = 0f;
            Respawned?.Invoke();
        }

        void FixedUpdate()
        {
            if (Condition.IsDown)
            {
                if (!body.useGravity) Fall();
                return;
            }

            float dt = Time.fixedDeltaTime;
            Scraping = scrapeIntensity;
            scrapeIntensity = 0f; // Collision callbacks run after this and fill it in again.

            Condition.Tick(new Vector3(Command.Right, Command.Up, Command.Forward).magnitude, dt);
            if (Scraping > 0f) Condition.Scrape(scrapeShare, Scraping, dt);
            if (Condition.IsDown) return;

            // Start from the body's real velocity: speed lost against a wall stays lost.
            Vector3 v = body.linearVelocity;
            float snag = Mathf.Lerp(1f, config.condition.scrapeSpeedFactor, Scraping);
            var next = DroneFlight.Step(config.flight, new System.Numerics.Vector3(v.x, v.y, v.z),
                Command, yaw * Mathf.Deg2Rad, dt, Condition.SpeedFactor * snag, Condition.Pull);
            body.linearVelocity = new Vector3(next.X, next.Y, next.Z);
        }

        void Fall()
        {
            Scraping = 0f;
            body.useGravity = true;
            hull.sharedMaterial = null; // Regular friction, so it does not slide forever.
            body.WakeUp();
        }

        void OnCollisionEnter(Collision collision)
        {
            if (Condition.IsDown) return;
            Vector3 normal = collision.GetContact(0).normal;
            float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
            if (!Condition.Impact(ShareOf(normal), speed)) return;

            kick = Mathf.Min(1f, kick + speed / config.flight.maxSpeed);
            Crashed?.Invoke(speed);
        }

        void OnCollisionStay(Collision collision)
        {
            if (Condition.IsDown) return;
            Vector3 normal = collision.GetContact(0).normal;
            var share = ShareOf(normal);
            if (share == System.Numerics.Vector4.Zero) return;

            // Resting against a wall is silent; pushing into it or sliding along it is not.
            Vector3 wanted = Quaternion.Euler(0f, yaw, 0f) * new Vector3(Command.Right, 0f, Command.Forward) + Vector3.up * Command.Up;
            float push = Vector3.Dot(wanted, -normal);
            float slide = Vector3.ProjectOnPlane(body.linearVelocity, normal).magnitude / config.flight.maxSpeed;
            float intensity = Mathf.Clamp01(Mathf.Max(push, slide));
            if (intensity < 0.1f || intensity <= scrapeIntensity) return;
            scrapeIntensity = intensity;
            scrapeShare = share;
        }

        System.Numerics.Vector4 ShareOf(Vector3 normal)
        {
            Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * -normal;
            return DroneCondition.ContactShare(new System.Numerics.Vector3(local.x, local.y, local.z));
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            kick = Mathf.MoveTowards(kick, 0f, 3f * dt);

            float targetRoll;
            if (Condition.IsDown)
            {
                targetRoll = 25f;
            }
            else
            {
                float sideways = Vector3.Dot(body.linearVelocity, Quaternion.Euler(0f, yaw, 0f) * Vector3.right);
                targetRoll = -config.strafeRoll * sideways / Mathf.Max(config.flight.maxSpeed, 0.01f);
            }
            roll = Mathf.Lerp(roll, targetRoll, 1f - Mathf.Exp(-10f * dt));

            float vibration = Condition.IsDown ? 0f : Mathf.Clamp01(Scraping * 0.6f + Condition.AverageDamage * 0.5f);
            float shake = config.shake * (vibration + kick * 2f) + ExternalShake;
            float t = Time.time * 18f;
            gimbal.localRotation = Quaternion.Euler(
                pitch + shake * (Mathf.PerlinNoise(t, 0f) - 0.5f),
                yaw,
                roll + shake * (Mathf.PerlinNoise(0f, t) - 0.5f) * 2f);
        }
    }
}
