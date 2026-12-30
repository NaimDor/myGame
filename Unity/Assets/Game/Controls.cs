using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Floating stick on the left half of the screen, two buttons on the right. Arrow keys, Space and E in the editor.</summary>
    public sealed class Controls
    {
        int _stickFinger = -1; bool _dash, _gadget; float _open; int _emote = -1;
        public Vector2 StickOrigin { get; private set; }
        public Vector2 StickNow { get; private set; }
        public bool StickActive => _stickFinger >= 0;
        public static float Unit => Screen.height / 100f;
        public static float StickRadius => 13 * Unit;

        // Screen pixels, origin bottom left.
        public static Vector2 DashCentre => new Vector2(Screen.safeArea.xMax - 16 * Unit, Screen.safeArea.yMin + 18 * Unit);
        public static Vector2 GadgetCentre => new Vector2(Screen.safeArea.xMax - 40 * Unit, Screen.safeArea.yMin + 14 * Unit);
        public static float ButtonRadius => 11 * Unit;

        public static Vector2 EmoteCentre => new Vector2(Screen.safeArea.xMax - 12 * Unit, Screen.safeArea.yMin + 41 * Unit);
        public static float EmoteRadius => 5.6f * Unit;
        /// <summary>Two rows of three, beside the button. The size is in units.</summary>
        public static Vector2 EmoteSpot(int i) => new Vector2(Screen.safeArea.xMax - (31 + 22.5f * (2 - i % 3)) * Unit, Screen.safeArea.yMin + (i < 3 ? 47 : 35.5f) * Unit);
        public static readonly Vector2 EmoteSize = new Vector2(21, 9.6f);
        /// <summary>Closes by itself after a few seconds.</summary>
        public bool EmoteOpen => Time.time < _open;
        /// <summary>What was picked since the last call, or -1.</summary>
        public int TakeEmote() { int e = _emote; _emote = -1; return e; }
        public void Open(bool on) => _open = on ? Time.time + 3.5f : 0;

        bool Emoting(Vector2 at)
        {
            if (EmoteOpen) for (int i = 0; i < Emote.All.Length; i++) { Vector2 d = at - EmoteSpot(i); if (Mathf.Abs(d.x) < (EmoteSize.x / 2 + 0.7f) * Unit && Mathf.Abs(d.y) < (EmoteSize.y / 2 + 0.9f) * Unit) { _emote = i; Open(false); return true; } }
            if (Vector2.Distance(at, EmoteCentre) > EmoteRadius * 1.35f) return false; Open(!EmoteOpen); return true;
        }

        public void Poll()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (Emoting(t.position)) continue;
                    if (Vector2.Distance(t.position, DashCentre) < ButtonRadius * 1.2f) _dash = true;
                    else if (Vector2.Distance(t.position, GadgetCentre) < ButtonRadius * 1.2f) _gadget = true;
                    else if (_stickFinger < 0 && t.position.x < Screen.width * 0.5f) { _stickFinger = t.fingerId; StickOrigin = StickNow = t.position; }
                }
                else if (t.fingerId == _stickFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) _stickFinger = -1; else StickNow = t.position;
                }
            }
            if (Input.touchCount == 0) _stickFinger = -1;
            if (Input.GetKeyDown(KeyCode.Space)) _dash = true;
            if (Input.GetKeyDown(KeyCode.E)) _gadget = true;
            for (int i = 0; i < Emote.All.Length; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) _emote = i;
        }

        /// <summary>Controls for one tick. Button presses are used up so none is lost or repeated.</summary>
        public PlayerInput Take()
        {
            Vector2 move = StickActive ? (StickNow - StickOrigin) / StickRadius : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            var p = new PlayerInput { Move = new Vec2(move.x, -move.y), Dash = _dash, UseGadget = _gadget };   // map rows run down the screen
            _dash = _gadget = false; return p;
        }

        public void Reset() { _stickFinger = -1; _dash = _gadget = false; _open = 0; _emote = -1; }
    }
}
