using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>Motor hum, propeller scraping and hits. Heard from the drone's own microphone, so it is 2D.</summary>
    [RequireComponent(typeof(DroneController))]
    public class DroneAudio : MonoBehaviour
    {
        const int Rate = 44100;

        DroneController drone;
        AudioSource motor, scrape, hits;
        AudioClip crash;

        public float ScrapeVolume => scrape.volume;

        void Awake()
        {
            drone = GetComponent<DroneController>();
            motor = Loop("Motor", DroneSoundSynth.MotorLoop(Rate));
            scrape = Loop("Scrape", DroneSoundSynth.ScrapeLoop(Rate));
            hits = gameObject.AddComponent<AudioSource>();
            crash = Clip("Crash", DroneSoundSynth.Crash(Rate));
        }

        void OnEnable() => drone.Crashed += PlayCrash;
        void OnDisable() => drone.Crashed -= PlayCrash;

        void PlayCrash(float speed)
        {
            float force = Mathf.Clamp01(speed / drone.Config.flight.maxSpeed);
            hits.PlayOneShot(crash, drone.Config.crashVolume * Mathf.Lerp(0.3f, 1f, force));
        }

        void Update()
        {
            var config = drone.Config;
            var condition = drone.Condition;
            bool down = condition.IsDown;
            float scraping = down ? 0f : drone.Scraping;
            float throttle = Mathf.Clamp01(drone.Velocity.magnitude / config.flight.maxSpeed);
            float wobble = condition.AverageDamage * 0.08f * Mathf.Sin(Time.time * 40f);

            // The motors bog down while a blade is caught, which is what sells the snag.
            float pitch = down ? 0.2f : 1f + 0.25f * throttle - 0.35f * scraping + wobble;
            float ease = 1f - Mathf.Exp(-12f * Time.deltaTime);
            motor.pitch = Mathf.Lerp(motor.pitch, pitch, ease);
            motor.volume = Mathf.Lerp(motor.volume, down ? 0f : config.motorVolume, down ? ease * 0.3f : ease);
            scrape.pitch = Mathf.Lerp(0.8f, 1.15f, scraping);
            scrape.volume = Mathf.Lerp(scrape.volume, scraping > 0f ? config.scrapeVolume * Mathf.Lerp(0.4f, 1f, scraping) : 0f, ease * 2f);
        }

        AudioSource Loop(string clipName, float[] samples)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = Clip(clipName, samples);
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.Play();
            return source;
        }

        static AudioClip Clip(string clipName, float[] samples)
        {
            var clip = AudioClip.Create(clipName, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
