using System;
using UnityEngine;

namespace LastExit
{
    public static class DisplaySettings
    {
        private const string ModeKey = "LastExit.WindowMode";
        private const string WidthKey = "LastExit.WindowWidth", HeightKey = "LastExit.WindowHeight";

        public static FullScreenMode SavedMode
        {
            get
            {
                var mode = (FullScreenMode)PlayerPrefs.GetInt(ModeKey, (int)FullScreenMode.Windowed);
                return Supported(mode) ? mode : FullScreenMode.Windowed;
            }
        }

        private static bool Supported(FullScreenMode mode) => mode == FullScreenMode.Windowed ||
            mode == FullScreenMode.FullScreenWindow || mode == FullScreenMode.ExclusiveFullScreen;

        public static void ApplySavedMode() => Apply(SavedMode);

        public static void SetMode(FullScreenMode mode)
        {
            if (!Supported(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (Screen.fullScreenMode == FullScreenMode.Windowed)
            {
                PlayerPrefs.SetInt(WidthKey, Screen.width);
                PlayerPrefs.SetInt(HeightKey, Screen.height);
            }
#endif
            PlayerPrefs.SetInt(ModeKey, (int)mode);
            PlayerPrefs.Save();
            Apply(mode);
        }

        private static void Apply(FullScreenMode mode)
        {
            // Editor Play mode stores the choice without resizing or changing the Game view.
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (Screen.fullScreenMode == mode) return;
            var desktop = Screen.currentResolution;
            int width = Mathf.Max(1, desktop.width), height = Mathf.Max(1, desktop.height);
            if (mode == FullScreenMode.Windowed)
            {
                width = Mathf.Clamp(PlayerPrefs.GetInt(WidthKey, 1366), 1, width);
                height = Mathf.Clamp(PlayerPrefs.GetInt(HeightKey, 768), 1, height);
            }
            Screen.SetResolution(width, height, mode, desktop.refreshRateRatio);
#endif
        }
    }
}
