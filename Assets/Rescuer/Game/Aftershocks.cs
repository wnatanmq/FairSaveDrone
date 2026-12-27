using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>Shakes the building during the mission: rumble as a warning, then some ways close and others open.</summary>
    [RequireComponent(typeof(BuildingBuilder))]
    public class Aftershocks : MonoBehaviour
    {
        /// <summary>Nothing collapses or opens this close to the drone, so it is never crushed.</summary>
        const float SafeDistance = 1.3f;

        [SerializeField] RescueMissionController mission;
        [SerializeField] AftershockSpec spec = new AftershockSpec();
        [Tooltip("Camera shake in degrees at the peak.")]
        [SerializeField] float cameraShake = 3f;
        [Range(0f, 1f)] [SerializeField] float volume = 0.8f;
        [Tooltip("Material of the grit falling from the ceiling.")]
        [SerializeField] Material dustMaterial;

        BuildingBuilder building;
        System.Random random;
        AudioSource rumble;
        AudioClip collapse;
        ParticleSystem dust;

        public AftershockClock Clock { get; private set; }
        /// <summary>Set before the scene starts to change the rhythm.</summary>
        public AftershockSpec Spec { set => spec = value; }

        void Start()
        {
            building = GetComponent<BuildingBuilder>();
            Configure(spec);

            const int rate = 44100;
            rumble = gameObject.AddComponent<AudioSource>();
            rumble.clip = Clip("Rumble", DroneSoundSynth.RumbleLoop(rate), rate);
            rumble.loop = true;
            rumble.volume = 0f;
            rumble.Play();
            collapse = Clip("Collapse", DroneSoundSynth.Collapse(rate), rate);
            dust = CreateDust();
        }

        /// <summary>Restarts the clock with another rhythm.</summary>
        public void Configure(AftershockSpec newSpec)
        {
            spec = newSpec;
            random = new System.Random(building.Plan.Seed + 7919);
            Clock = new AftershockClock(spec, random);
        }

        void FixedUpdate()
        {
            if (mission.Mission.Phase == RescuePhase.Completed || !Clock.Tick(Time.fixedDeltaTime)) return;

            Vector3 drone = mission.Drone.transform.position;
            var change = building.Plan.Shake(random, spec.opened, spec.closed,
                p => Vector3.Distance(BuildingBuilder.PassagePosition(p), drone) > SafeDistance);
            building.Apply(change);

            // Heard from where it happened: the only hint about what changed.
            foreach (var p in change.Closed) AudioSource.PlayClipAtPoint(collapse, BuildingBuilder.PassagePosition(p), volume);
            foreach (var p in change.Opened) AudioSource.PlayClipAtPoint(collapse, BuildingBuilder.PassagePosition(p), volume * 0.6f);
        }

        void Update()
        {
            float strength = mission.Mission.Phase == RescuePhase.Completed ? 0f : Clock.Intensity;
            mission.Drone.ExternalShake = strength * cameraShake;
            rumble.volume = strength * volume;
            building.SetLightLevel(1f - strength * Mathf.PerlinNoise(Time.time * 14f, 0.5f));

            Vector3 drone = mission.Drone.transform.position;
            dust.transform.position = drone + Vector3.up * 1.1f;
            var emission = dust.emission;
            emission.rateOverTime = BuildingBuilder.IsInside(drone) ? strength * 120f : 0f;
        }

        ParticleSystem CreateDust()
        {
            var particles = new GameObject("Dust").AddComponent<ParticleSystem>();
            particles.transform.SetParent(transform, false);
            var main = particles.main;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.045f);
            main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.5f, 0.1f, 2.5f);
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.sharedMaterial = dustMaterial;
            return particles;
        }

        static AudioClip Clip(string clipName, float[] samples, int rate)
        {
            var clip = AudioClip.Create(clipName, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
