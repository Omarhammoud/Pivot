using System;
using System.IO;
using Pivot.Core;
using UnityEngine;

namespace Pivot.Game
{
    /// <summary>Keeps the profile in one local file. Writes to a temporary file first and keeps a backup, so a crash cannot lose progress.</summary>
    public sealed class SaveManager
    {
        /// <summary>Tests point this at a scratch file so they never touch real progress.</summary>
        public static string PathOverride;

        readonly string _path;
        public Profile Profile { get; private set; }

        public SaveManager()
        {
            _path = PathOverride ?? Path.Combine(Application.persistentDataPath, "pivot.json");
            Profile = Read(_path) ?? Read(_path + ".bak") ?? new Profile();
            Profile.Repair();
        }

        static Profile Read(string path)
        {
            try { return File.Exists(path) ? JsonUtility.FromJson<Profile>(File.ReadAllText(path)) : null; }
            catch (Exception e) { Debug.LogWarning($"PIVOT could not read {Path.GetFileName(path)}: {e.Message}"); return null; }
        }

        public void Save()
        {
            try
            {
                string temporary = _path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(Profile));
                if (File.Exists(_path)) File.Copy(_path, _path + ".bak", true);
                File.Copy(temporary, _path, true);
                File.Delete(temporary);
            }
            catch (Exception e) { Debug.LogError("PIVOT could not save: " + e.Message); }
        }
    }
}
