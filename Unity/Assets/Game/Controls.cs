using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>Floating stick on the left half of the screen, two buttons on the right. Arrow keys, Space and E in the editor.</summary>
    public sealed class Controls
    {
        int _stickFinger = -1; bool _dash, _gadget;
        public Vector2 StickOrigin { get; private set; }
        public Vector2 StickNow { get; private set; }
        public bool StickActive => _stickFinger >= 0;
        static float Unit => Screen.height / 100f;
        public static float StickRadius => 13 * Unit;

        // Screen pixels, origin bottom left.
        public static Vector2 DashCentre => new Vector2(Screen.safeArea.xMax - 16 * Unit, Screen.safeArea.yMin + 18 * Unit);
        public static Vector2 GadgetCentre => new Vector2(Screen.safeArea.xMax - 40 * Unit, Screen.safeArea.yMin + 14 * Unit);
        public static float ButtonRadius => 11 * Unit;

        public void Poll()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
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
        }

        /// <summary>Controls for one tick. Button presses are used up so none is lost or repeated.</summary>
        public PlayerInput Take()
        {
            Vector2 move = StickActive ? (StickNow - StickOrigin) / StickRadius : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            var p = new PlayerInput { Move = new Vec2(move.x, -move.y), Dash = _dash, UseGadget = _gadget };   // map rows run down the screen
            _dash = _gadget = false; return p;
        }

        public void Reset() { _stickFinger = -1; _dash = _gadget = false; }
    }
}
