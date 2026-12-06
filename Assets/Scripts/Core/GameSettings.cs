using System;
using UnityEngine;

namespace ImpossibleSpaces.Core
{
    /// <summary>Player options, persisted in PlayerPrefs.</summary>
    internal static class GameSettings
    {
        internal static event Action Changed;

        internal static float Sensitivity { get => PlayerPrefs.GetFloat("sensitivity", 0.12f); set => Set("sensitivity", value); }
        internal static float FieldOfView { get => PlayerPrefs.GetFloat("fov", 72f); set => Set("fov", value); }
        internal static float Volume { get => PlayerPrefs.GetFloat("volume", 0.8f); set => Set("volume", value); }
        internal static bool HeadBob { get => PlayerPrefs.GetInt("headBob", 1) == 1; set => Set("headBob", value ? 1f : 0f, true); }
        internal static bool Captions { get => PlayerPrefs.GetInt("captions", 1) == 1; set => Set("captions", value ? 1f : 0f, true); }
        internal static bool ThrowPreview { get => PlayerPrefs.GetInt("throwPreview", 1) == 1; set => Set("throwPreview", value ? 1f : 0f, true); }
        internal static bool MotionBlur { get => PlayerPrefs.GetInt("motionBlur", 1) == 1; set => Set("motionBlur", value ? 1f : 0f, true); }
        internal static bool VSync { get => PlayerPrefs.GetInt("vsync", 1) == 1; set => Set("vsync", value ? 1f : 0f, true); }
        internal static bool GentleRoll { get => PlayerPrefs.GetInt("gentleRoll", 0) == 1; set => Set("gentleRoll", value ? 1f : 0f, true); }
        internal static int PortalDepthCap { get => PlayerPrefs.GetInt("portalDepth", 8); set => Set("portalDepth", value, true); }

        /// <summary>Even frame pacing matters more than a high, uneven frame rate.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyDisplay()
        {
            Changed -= ApplyVSync;
            Changed += ApplyVSync;
            ApplyVSync();
        }

        private static void ApplyVSync() => QualitySettings.vSyncCount = VSync ? 1 : 0;

        private static void Set(string key, float value, bool integer = false)
        {
            if (integer)
                PlayerPrefs.SetInt(key, Mathf.RoundToInt(value));
            else
                PlayerPrefs.SetFloat(key, value);
            Changed?.Invoke();
        }
    }
}
