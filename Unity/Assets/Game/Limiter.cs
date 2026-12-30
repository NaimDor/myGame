using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Sits on the listener. When many sounds come together it turns everything down for a moment, where the speaker would crackle.</summary>
    public sealed class Limiter : MonoBehaviour
    {
        const float Top = 0.89f, Louder = 1.35f;   // phone speakers are small
        float _gain = 1, _back;
        /// <summary>Loudest moment before limiting and how many samples needed it, for the test run.</summary>
        public static float Peak; public static long Caught, All;

        void Awake() => _back = 1f / (0.15f * AudioSettings.outputSampleRate);

        // Runs on the sound thread: no Unity calls and no new objects here.
        void OnAudioFilterRead(float[] x, int channels)
        {
            for (int i = 0; i + channels <= x.Length; i += channels)
            {
                float p = 0; for (int c = 0; c < channels; c++) { float v = x[i + c] * Louder; if (v < 0) v = -v; if (v > p) p = v; }
                if (p > Peak) Peak = p; All++; _gain += (1 - _gain) * _back; if (p * _gain > Top) { _gain = Top / p; Caught++; }
                for (int c = 0; c < channels; c++) x[i + c] *= Louder * _gain;
            }
        }
    }
}
