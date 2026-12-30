using System.Collections.Generic;
using UnityEngine;

namespace RaccoonRush.Game
{
    public enum Tune { None, Menu, Match }

    /// <summary>
    /// Plays everything you hear. Clips are in Resources/Sound, made by tools/Sound. Music is loops that never stop but fade:
    /// the match has two that run in step, and the second one joins in while the human is awake.
    /// </summary>
    public static class Sound
    {
        const int Voices = 24; const float MusicLevel = 0.55f, EffectLevel = 0.85f;
        sealed class Loop { public AudioSource Source; public AudioLowPassFilter Muffle; public float Level, Want, Speed = 1; }

        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>(); static readonly Dictionary<string, int> Variants = new Dictionary<string, int>(), Last = new Dictionary<string, int>(); static readonly Dictionary<string, float> Heard = new Dictionary<string, float>();
        static readonly List<AudioSource> Pool = new List<AudioSource>(); static readonly List<float> Until = new List<float>(); static Loop _menu, _sneak, _chase, _garden, _house; static float _duck, _duckFor, _muffled; static Tune _tune; static bool _awake, _restart;

        /// <summary>Where the player's raccoon is: everything is heard from there.</summary>
        public static Vector3 Ear;
        public static bool MusicOn { get; private set; } = PlayerPrefs.GetInt("music", 1) == 1;
        public static bool EffectsOn { get; private set; } = PlayerPrefs.GetInt("sounds", 1) == 1;
        public static void ToggleMusic() { MusicOn = !MusicOn; PlayerPrefs.SetInt("music", MusicOn ? 1 : 0); PlayerPrefs.Save(); }
        public static void ToggleEffects() { EffectsOn = !EffectsOn; PlayerPrefs.SetInt("sounds", EffectsOn ? 1 : 0); PlayerPrefs.Save(); }

        public static void Start(GameObject host)
        {
            // A smaller buffer, so a sound comes with the touch and not after it.
            var c = AudioSettings.GetConfiguration(); if (c.dspBufferSize != 512) { c.dspBufferSize = 512; AudioSettings.Reset(c); }
            var ear = Object.FindFirstObjectByType<AudioListener>(); if (ear == null) ear = host.AddComponent<AudioListener>(); ear.gameObject.AddComponent<Limiter>();
            foreach (var a in Resources.LoadAll<AudioClip>("Sound")) { Clips[a.name] = a; string s = a.name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); if (s != a.name) { Variants.TryGetValue(s, out int n); Variants[s] = n + 1; } }
            for (int i = 0; i < Voices; i++) { Pool.Add(Source(host, "Voice")); Until.Add(0); }
            _menu = Endless(host, "music_menu"); _sneak = Endless(host, "music_sneak"); _chase = Endless(host, "music_chase"); _garden = Endless(host, "amb_garden"); _house = Endless(host, "amb_house"); StartLoops();
            // Plugging in headphones stops every source, so start again.
            AudioSettings.OnAudioConfigurationChanged += changed => _restart = true;
        }

        static AudioSource Source(GameObject host, string name) { var g = new GameObject(name); g.transform.SetParent(host.transform, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; return a; }
        static Loop Endless(GameObject host, string clip) { var l = new Loop { Source = Source(host, clip) }; l.Source.clip = Clip(clip); l.Source.loop = true; l.Source.volume = 0; l.Source.priority = 0; l.Muffle = l.Source.gameObject.AddComponent<AudioLowPassFilter>(); l.Muffle.cutoffFrequency = 22000; l.Muffle.enabled = false; return l; }
        static AudioClip Clip(string name) { if (Clips.TryGetValue(name, out var c)) return c; Debug.LogError("No sound called " + name); return null; }
        static void StartLoops() { double at = AudioSettings.dspTime + 0.1; foreach (var l in new[] { _menu, _sneak, _chase, _garden, _house }) { l.Source.Stop(); l.Source.PlayScheduled(at); } }

        /// <summary>Which music, and whether the danger layer is on. fast is how much quicker it goes near the end.</summary>
        public static void Music(Tune tune, bool awake = false, float fast = 1)
        {
            if (tune != _tune) { if (tune == Tune.Match) { _sneak.Source.timeSamples = 0; _chase.Source.timeSamples = 0; } if (tune == Tune.Menu) _menu.Source.timeSamples = 0; _tune = tune; }
            // While the danger layer is silent, put it exactly in step again.
            if (awake && !_awake && _chase.Level < 0.01f) _chase.Source.timeSamples = _sneak.Source.timeSamples; _awake = awake;
            _menu.Want = tune == Tune.Menu ? 1 : 0; _sneak.Want = tune == Tune.Match ? awake ? 0.8f : 1 : 0; _chase.Want = tune == Tune.Match && awake ? 1 : 0; _sneak.Speed = _chase.Speed = Mathf.MoveTowards(_sneak.Speed, fast, 0.05f * Time.deltaTime);
        }

        /// <summary>garden and house are 0 to 1.</summary>
        public static void Surroundings(float garden, float house) { _garden.Want = garden; _house.Want = house; }

        /// <summary>For a dazed player: the music sounds as if through a pillow.</summary>
        public static void Muffled(bool on) { _muffled = Mathf.MoveTowards(_muffled, on ? 1 : 0, Time.deltaTime * (on ? 9 : 2.2f)); }

        public static void Step(float dt)
        {
            if (_restart) { _restart = false; StartLoops(); }
            _duckFor -= dt; _duck = Mathf.MoveTowards(_duck, _duckFor > 0 ? 1 : 0, dt * (_duckFor > 0 ? 12 : 1.4f)); float music = MusicOn ? MusicLevel * (1 - 0.72f * _duck) : 0, around = EffectsOn ? 1 : 0;
            Fade(_menu, music, dt, 1.2f); Fade(_sneak, music, dt, 1.6f); Fade(_chase, music, dt, _awake ? 4 : 0.7f); Fade(_garden, around, dt, 1.5f); Fade(_house, around, dt, 1.5f);
        }

        static void Fade(Loop l, float level, float dt, float rate)
        {
            l.Level = Mathf.MoveTowards(l.Level, l.Want, rate * dt); l.Source.volume = l.Level * level; l.Source.pitch = l.Speed;
            bool dull = _muffled > 0.01f; if (l.Muffle.enabled != dull) l.Muffle.enabled = dull; if (dull) l.Muffle.cutoffFrequency = 22000 * Mathf.Pow(700f / 22000, _muffled);
        }

        /// <summary>Lowers the music for a moment so that something important is heard.</summary>
        public static void Hush(float seconds) => _duckFor = Mathf.Max(_duckFor, seconds);

        /// <summary>Plays a sound. When there are numbered variants it picks one, never the same twice in a row, unless which says so. after is in seconds.</summary>
        public static void Play(string name, float volume = 1, float pitch = 1, float pan = 0, int which = -1, float after = 0, bool vary = true)
        {
            if (!EffectsOn || volume < 0.015f || Pool.Count == 0) return; string id = name;
            if (Variants.TryGetValue(name, out int n)) { if (which < 0) { Last.TryGetValue(name, out int was); which = n < 2 ? 0 : (was + Random.Range(1, n)) % n; Last[name] = which; } id = name + Mathf.Min(which, n - 1); }
            // Ten things dropped at once are one sound, not ten times as loud.
            float now = Time.time; if (after <= 0 && Heard.TryGetValue(id, out float t) && now - t < 0.045f) return; Heard[id] = now;
            int best = -1; float quietest = volume; for (int i = 0; i < Pool.Count; i++) { if (now >= Until[i] && !Pool[i].isPlaying) { best = i; break; } if (Pool[i].volume < quietest) { quietest = Pool[i].volume; best = i; } }
            if (best < 0) return; var clip = Clip(id); if (clip == null) return; var a = Pool[best]; a.Stop(); a.clip = clip; a.volume = volume * EffectLevel; a.pitch = pitch * (vary ? Random.Range(0.96f, 1.04f) : 1); a.panStereo = Mathf.Clamp(pan, -0.8f, 0.8f); Until[best] = now + after + clip.length / a.pitch; if (after > 0) a.PlayDelayed(after); else a.Play();
        }

        /// <summary>Plays a sound at a place in the house: quieter further away, and from its own side. reach is where it is half as loud.</summary>
        public static void At(string name, Vector3 where, float volume = 1, float pitch = 1, float reach = 6, int which = -1, float after = 0)
        {
            Vector3 to = where - Ear; to.y = 0; float far = to.magnitude; if (far > reach * 4) return; Play(name, volume / (1 + far * far / (reach * reach)), pitch, to.x / 9, which, after);
        }

        /// <summary>A short piece of music over everything else.</summary>
        public static void Sting(string name, float volume = 0.9f) { if (!MusicOn && !EffectsOn) return; Hush(Clip(name) == null ? 0 : Clip(name).length * 0.7f); if (EffectsOn) Play(name, volume, 1, 0, -1, 0, false); else { var a = Pool[0]; a.Stop(); a.clip = Clip(name); a.volume = volume * EffectLevel; a.pitch = 1; a.panStereo = 0; a.Play(); } }
    }
}
