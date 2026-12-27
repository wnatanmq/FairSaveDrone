using System;
using System.IO;
using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>The single save file. Tests point it elsewhere so they never touch the player's.</summary>
    public static class SaveStore
    {
        static string overridePath;

        public static string FilePath
        {
            get => overridePath ?? Path.Combine(Application.persistentDataPath, "save.json");
            set => overridePath = value;
        }

        /// <summary>Null when there is no save. An unreadable one is kept aside, not deleted.</summary>
        public static CareerSave Load()
        {
            if (!File.Exists(FilePath)) return null;
            try
            {
                var save = JsonUtility.FromJson<CareerSave>(File.ReadAllText(FilePath));
                if (save != null && save.version == 1 && !string.IsNullOrEmpty(save.operatorName) && save.owned.Count > 0) return save;
            }
            catch (Exception error) when (error is ArgumentException || error is IOException)
            {
                Debug.LogWarning("Could not read the save: " + error.Message);
            }
            File.Copy(FilePath, FilePath + ".broken", true);
            return null;
        }

        /// <summary>Written to a second file first, so a crash cannot leave half a save.</summary>
        public static void Write(CareerSave save)
        {
            string temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(save, true));
            if (File.Exists(FilePath)) File.Replace(temporary, FilePath, null);
            else File.Move(temporary, FilePath);
        }
    }
}
