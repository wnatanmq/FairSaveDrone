using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>What travels between the map and the mission scenes.</summary>
    public static class CareerSession
    {
        public const string MapScene = "Central", MissionScene = "Building";

        public static Career Career { get; set; }
        /// <summary>The mission being flown, or null when the building was opened on its own.</summary>
        public static OpenMission Mission { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Career = null;
            Mission = null;
        }
    }
}
