using UnityEngine;

namespace Game.Monetization
{
    /// <summary>
    /// Development builds send nothing to Firebase unless this is on (tuning panel, read at launch), so testing never
    /// mixes into soft-launch data while the emulator check can still reach DebugView and Crashlytics.
    /// </summary>
    public static class FirebaseDevSwitch
    {
        private const string Key = "smash.dev.firebase";

        public static bool IsOn => PlayerPrefs.GetInt(Key, 0) == 1;

        public static void Toggle()
        {
            PlayerPrefs.SetInt(Key, IsOn ? 0 : 1);
            PlayerPrefs.Save();
        }
    }
}
