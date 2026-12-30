using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>
    /// Everything heard and felt during a match. Sounds also carry news: how the human snores tells how close they are to waking,
    /// heavy slippers tell where they are, and the clatter behind you is a rival's pots going off.
    /// </summary>
    public sealed class MatchSound
    {
        public static readonly float[] Tone = { 1f, 1.16f, 0.94f, 0.86f, 0.80f, 1.08f };   // one voice each, in the order of RaccoonModel.All
        static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16 };   // every item you add to the stack rings a little higher
        readonly Match _m; readonly HousePlan _plan; readonly int _me; readonly int[] _cast; readonly float[] _walked = new float[6]; float _snore = 0.6f, _heart, _grumble = 1.5f, _owl = 9, _inside = 0.5f; int _second = 99, _chased = -1; bool _over;

        public MatchSound(Match m, HousePlan plan, int me, int[] cast) { _m = m; _plan = plan; _me = me; _cast = (int[])cast.Clone(); }

        void Voice(string mood, int who, Vector3 at, float volume = 1, float after = 0) { float v = volume * (who == _me ? 1 : 0.6f); Sound.At("voice_" + mood, at, v, Tone[_cast[who]], 5, -1, after); }

        public void Hear(GameEvent e)
        {
            Vector3 at = MatchView.World(e.Pos); bool mine = e.Player == _me, hitMe = e.Other == _me; float near = mine ? 1 : 0.5f;
            switch (e.Kind)
            {
                case EventKind.Grabbed:
                    Sound.At("grab", at, near, 1, 5, e.Value); if (!mine) break; int stack = Mathf.Clamp(_m.Players[_me].Carried.Count - 1, 0, Scale.Length - 1);
                    Sound.Play("grab_pop", 0.9f, Mathf.Pow(2, Scale[stack] / 12f), 0, -1, 0, false); if (e.Value >= 4) Voice("happy", _me, at, 0.8f, 0.10f); Haptics.Play(e.Value >= 4 ? Buzz.Medium : Buzz.Light); break;
                case EventKind.GadgetTaken: Sound.At("take", at, near); if (mine) Haptics.Play(Buzz.Light); break;
                case EventKind.Banked:
                    if (!mine) { Sound.At("bank_other", at, 0.8f); break; }
                    Sound.Play("bank", 1, 1, 0, e.Value >= 60 ? 2 : e.Value >= 25 ? 1 : 0, 0, false); Voice("happy", _me, at, 0.9f, 0.32f); Haptics.Play(Buzz.Success); break;
                case EventKind.Dashed: Sound.At("dash", at, near); Voice("go", e.Player, at, 0.8f); if (mine) Haptics.Play(Buzz.Light); break;
                case EventKind.Thrown: Sound.At("throw", at, near); if (mine) Haptics.Play(Buzz.Light); break;
                case EventKind.Tackled: Sound.At("tackle", at, mine || hitMe ? 1 : 0.6f); Voice("hurt", e.Other, at, 1, 0.05f); Feel(mine, hitMe); break;
                case EventKind.Hit: Sound.At(e.Value == (int)Gadget.Pillow ? "pillow" : "tackle", at, mine || hitMe ? 1 : 0.6f); Voice("hurt", e.Other, at, 1, 0.05f); Feel(mine, hitMe); break;
                case EventKind.Splatted: Sound.At("splat", at, mine || hitMe ? 1 : 0.6f); Voice("hurt", e.Other, at, 0.8f, 0.10f); Feel(mine, hitMe); break;
                case EventKind.SockBurst: Sound.At("sock", at, 0.9f); break;
                case EventKind.Squeaked: Sound.At("squeak", at, 1, 1, 8); Sound.At("squeak", at, 0.8f, 1.05f, 8, -1, 0.42f); break;
                case EventKind.TrapPlaced: Sound.At("set", at, near, 1, 4); if (mine) Haptics.Play(Buzz.Light); break;
                case EventKind.TrapSprung:
                    var g = (Gadget)e.Value; Sound.At(g == Gadget.BananaPeel ? "slip" : g == Gadget.PotsOnString ? "pots" : g == Gadget.GluePuddle ? "glue" : "fake", at, 1, 1, g == Gadget.PotsOnString ? 11 : 6); Voice("hurt", e.Player, at, 0.9f, 0.18f); Feel(hitMe && !mine, mine); break;
                case EventKind.Dropped: Sound.At("drop", at, 0.7f); break;
                case EventKind.HumanWoke: Sound.Sting("sting_wake"); Sound.At("gasp", at, 1, 1, 14, -1, 0.10f); _grumble = 1.6f; Haptics.Play(Buzz.Alarm); break;
                case EventKind.HumanSlept: Sound.At("yawn", at, 1, 1, 14); _snore = 2.6f; break;
                case EventKind.HumanTripped: Sound.At("human_fall", at, 1, 1, 10); break;
                case EventKind.Caught: Sound.At("caught", at, mine ? 1 : 0.7f); Voice("hurt", e.Player, at, 1, 0.10f); if (mine) { Haptics.Play(Buzz.Heavy); Sound.Hush(0.6f); } break;
                case EventKind.DogBarked: Sound.At("bark", at, 1, 1, 9); Sound.At("bark", at, 1, 1.04f, 9, -1, 0.30f); if (mine) Haptics.Play(Buzz.Medium); break;
                case EventKind.DogBit: Sound.At("dog_bite", at, 1, 1, 8); Voice("hurt", e.Player, at, 1, 0.08f); Feel(false, mine); break;
                case EventKind.DogTripped: Sound.At("slip", at, 0.8f, 1.1f, 8); Sound.At("dog_yelp", at, 0.9f, 1, 8, -1, 0.25f); break;
                case EventKind.GoldenAppeared: Sound.Sting("sting_gold"); break;
                case EventKind.MatchEnded: _over = true; Sound.Sting("sting_end"); Haptics.Play(Buzz.Heavy); break;
            }
        }
        static void Feel(bool did, bool got) { if (got) Haptics.Play(Buzz.Heavy); else if (did) Haptics.Play(Buzz.Medium); }

        /// <summary>One step for every stretch walked. Returns true when a foot comes down.</summary>
        bool Foot(int i, float speed, float stride, float dt) { if (speed < 0.4f) { _walked[i] = stride * 0.7f; return false; } _walked[i] += speed * dt; if (_walked[i] < stride) return false; _walked[i] = Mathf.Min(_walked[i] - stride, stride); return true; }

        string Floor(Vector3 at)
        {
            int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(-at.z); if (x < 0 || y < 0 || x >= _m.House.Width || y >= _m.House.Height) return "step_grass";
            switch (_plan.At(x, y)) { case Room.Garden: return "step_grass"; case Room.Kitchen: case Room.Bath: return "step_tile"; case Room.Living: case Room.Study: return "step_wood"; default: return "step_carpet"; }
        }

        /// <summary>Call every frame, with places on the floor and speeds in metres per second. dog may be missing: speed below 0.</summary>
        public void Step(System.Func<int, (Vector3 At, float Speed)> raccoon, (Vector3 At, float Speed) human, (Vector3 At, float Speed) dog, bool running, float dt)
        {
            Vector3 me = Sound.Ear = raccoon(_me).At; bool indoors = Floor(me) != "step_grass"; _inside = Mathf.MoveTowards(_inside, indoors ? 1 : 0, dt * 1.6f); Sound.Surroundings(_over ? 0 : 0.35f + 0.65f * (1 - _inside), _over ? 0 : _inside);
            Raccoon p = _m.Players[_me]; Sound.Muffled(running && (p.Stun > 0 || p.Splat > 0)); if (!running || _over) return; float left = _m.Rules.MatchLength - _m.Time; Sound.Music(Tune.Match, _m.Human.Awake, left <= 30 ? 1.07f : 1);
            foreach (var r in _m.Players)
            {
                var (at, speed) = raccoon(r.Id); bool loaded = r.Carried.Count > 0; if (r.Stun > 0 || !Foot(r.Id, speed, loaded ? 0.72f : 1.0f, dt)) continue;
                Sound.At(Floor(at), at, r.Id == _me ? 0.85f : 0.6f, (loaded ? 0.92f : 1) * (0.5f + 0.5f * Tone[_cast[r.Id]]), 4);
            }
            var h = _m.Human; int chased = h.Awake && h.Trip <= 0 ? h.Target : -1;
            if (chased != _chased) { _chased = chased; if (chased >= 0) { Voice("scared", chased, raccoon(chased).At); if (chased == _me) Haptics.Play(Buzz.Medium); } }
            if (h.Awake && h.Trip <= 0)
            {
                if (Foot(4, human.Speed, 1.05f, dt)) Sound.At("slipper", human.At, 1, 1, 9);
                if (h.Target >= 0 && (_grumble -= dt) <= 0) { _grumble = Random.Range(2.6f, 4.6f); Sound.At("grumble", human.At, 0.9f, 1, 9); }
            }
            if (dog.Speed >= 0 && Foot(5, dog.Speed, 0.8f, dt)) Sound.At("dogstep", dog.At, 0.8f, 1, 6);
            if (!h.Awake)
            {
                // Deep asleep: slow snores. Nearly awake: snorts, then nothing but your own heart.
                float n = _m.Noise / _m.Rules.WakeAt;
                if ((_snore -= dt) <= 0) { if (n < 0.55f) { Sound.At("snore", human.At, 0.9f, 1, 12); _snore = 4.1f; } else if (n < 0.82f) { Sound.At("snort", human.At, 1, Random.Range(0.92f, 1.08f), 12); _snore = Random.Range(1.5f, 2.6f); } else _snore = 0.4f; }
                if (n > 0.70f && (_heart -= dt) <= 0) { _heart = Mathf.Lerp(0.85f, 0.42f, Mathf.InverseLerp(0.70f, 1, n)); Sound.Play("heart", 0.5f + 0.5f * Mathf.InverseLerp(0.70f, 1, n)); }
            }
            if (!indoors && (_owl -= dt) <= 0) { _owl = Random.Range(16f, 30f); Sound.Play("owl", 0.8f, 1, Random.value < 0.5f ? -0.7f : 0.7f); }
            int second = Mathf.CeilToInt(left); if (second != _second) { _second = second; if (second <= 10 && second > 0) { Sound.Play("tick", second <= 5 ? 1 : 0.7f, 1, 0, second % 2, 0, false); if (second <= 5) Haptics.Play(Buzz.Light); } }
        }
    }
}
