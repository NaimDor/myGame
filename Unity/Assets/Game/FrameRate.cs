using System.Collections.Generic;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>
    /// The player's frame rate choice and the fps counter. It changes only how often the picture is drawn:
    /// match rules always run at Rules.TickRate, so nobody gains an advantage from a faster phone.
    /// </summary>
    public sealed class FrameRate
    {
        const int Standard = 60;
        readonly int _screenMax; float _time; int _frames;
        public int Chosen { get; private set; }
        public bool ShowCounter { get; private set; }
        /// <summary>Average over the last half second.</summary>
        public int Measured { get; private set; }

        public FrameRate()
        {
#if UNITY_2022_2_OR_NEWER
            _screenMax = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
#else
            _screenMax = Screen.currentResolution.refreshRate;
#endif
            ShowCounter = PlayerPrefs.GetInt("showFps", 0) == 1;
            int saved = PlayerPrefs.GetInt("fps", Standard); Apply(new List<int>(Options).Contains(saved) ? saved : Standard);
        }

        /// <summary>30 and 60 everywhere, and 120 only where the screen can show it.</summary>
        public IEnumerable<int> Options { get { yield return 30; yield return 60; if (_screenMax >= 119) yield return 120; } }

        public static string Hint(int fps) => fps == 30 ? "Saves battery" : fps == 60 ? "Recommended" : "Smoothest, uses more battery";

        public void Choose(int fps) { Apply(fps); PlayerPrefs.SetInt("fps", fps); PlayerPrefs.Save(); }
        public void ToggleCounter() { ShowCounter = !ShowCounter; PlayerPrefs.SetInt("showFps", ShowCounter ? 1 : 0); PlayerPrefs.Save(); }

        void Apply(int fps) { Chosen = fps; QualitySettings.vSyncCount = 0; Application.targetFrameRate = fps; }

        /// <summary>Call once per frame.</summary>
        public void Count()
        {
            _time += Time.unscaledDeltaTime; _frames++;
            if (_time < 0.5f) return;
            Measured = Mathf.RoundToInt(_frames / _time); _time = 0; _frames = 0;
        }
    }
}
