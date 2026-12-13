using System;
using UnityEngine;

namespace MemoryPaint
{
    [Serializable]
    internal sealed class ContinueSave
    {
        private const string Key = "MemoryPaint.Continue.v1";
        public int version = 1;
        public string scene;
        public string[] pages;
        public string[] puzzles;
        public string[] clues;
        public string[] areas;

        public static bool TryRead(out ContinueSave save)
        {
            save = null;
            var json = PlayerPrefs.GetString(Key);
            if (string.IsNullOrWhiteSpace(json)) return false;
            try { save = JsonUtility.FromJson<ContinueSave>(json); }
            catch (ArgumentException) { return false; }
            return save != null && save.version == 1 && !string.IsNullOrWhiteSpace(save.scene)
                && Application.CanStreamedLevelBeLoaded(save.scene);
        }

        public void Write()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
