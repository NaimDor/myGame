using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>What a vibration should feel like. The numbers match Plugins/iOS/Haptics.mm.</summary>
    public enum Buzz { Light, Medium, Heavy, Success, Alarm }

    /// <summary>Vibration you can feel the difference in: a tick for a cookie, a thump for a tackle.</summary>
    public static class Haptics
    {
        static float _next; static Buzz _last;
        public static bool On { get; private set; } = PlayerPrefs.GetInt("haptics", 1) == 1;
        public static void Toggle() { On = !On; PlayerPrefs.SetInt("haptics", On ? 1 : 0); PlayerPrefs.Save(); Play(Buzz.Medium); }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void RaccoonHaptic(int kind);
#endif

        public static void Play(Buzz b)
        {
            // Several things often happen at once. Only a stronger one may interrupt.
            if (!On || Time.time < _next && b <= _last) return; _next = Time.time + (b == Buzz.Light ? 0.05f : 0.15f); _last = b;
#if UNITY_IOS && !UNITY_EDITOR
            RaccoonHaptic((int)b);
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (b >= Buzz.Heavy) Handheld.Vibrate();
#endif
        }
    }
}
