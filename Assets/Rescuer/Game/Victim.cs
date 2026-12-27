using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>Someone to find. Knocks for help until confirmed; the sound is 3D so it can be followed.</summary>
    public class Victim : MonoBehaviour
    {
        [Tooltip("Point the drone has to see, usually the head.")]
        [SerializeField] Transform scanPoint;
        [Range(0f, 1f)] [SerializeField] float knockVolume = 0.9f;
        [SerializeField] float knockRange = 12f;

        [Tooltip("Seconds until the signal is lost. 0 means no limit.")]
        [SerializeField] float survivalTime;

        AudioSource knocks;

        public int Floor { get; private set; }
        public Severity Severity { get; private set; }
        public float SurvivalTime => survivalTime;

        public Vector3 ScanPoint => scanPoint.position;

        void Awake()
        {
            const int rate = 44100;
            float[] samples = DroneSoundSynth.KnockLoop(rate);
            var clip = AudioClip.Create("Knocks", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);

            knocks = gameObject.AddComponent<AudioSource>();
            knocks.clip = clip;
            knocks.loop = true;
            knocks.volume = knockVolume;
            knocks.spatialBlend = 1f;
            knocks.dopplerLevel = 0f;
            knocks.rolloffMode = AudioRolloffMode.Linear;
            knocks.minDistance = 1f;
            knocks.maxDistance = knockRange;
        }

        /// <param name="knockPitch">Slightly different for each victim, so they can be told apart.</param>
        public void Configure(int floor, Severity severity, float survivalSeconds, float knockPitch)
        {
            Floor = floor;
            Severity = severity;
            survivalTime = survivalSeconds;
            knocks.pitch = knockPitch;
        }

        public void SetCalling(bool calling)
        {
            if (calling && !knocks.isPlaying) knocks.Play();
            else if (!calling && knocks.isPlaying) knocks.Stop();
        }
    }
}
