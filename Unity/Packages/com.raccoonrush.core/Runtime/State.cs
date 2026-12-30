using System.Collections.Generic;

namespace RaccoonRush.Core
{
    /// <summary>One player's controls for one tick. This is all a client ever sends.</summary>
    public struct PlayerInput { public Vec2 Move; public bool Dash, UseGadget; }

    public sealed partial class Raccoon
    {
        public int Id;
        public Vec2 Pos, Facing = new Vec2(1, 0), Can;
        public readonly List<int> Carried = new List<int>();   // loot kinds, latest last
        public Gadget Held;
        public int Banked;
        public float Stun, Protected, DashLeft, DashCooldown;
        /// <summary>Glued to the floor: can't move, can still throw.</summary>
        public float Stuck;
        /// <summary>Tomato on the screen.</summary>
        public float Splat;
        public Vec2 Vel;
        public Vec2 Knock;
        public int Tackles, TrapHits, OwnTrapHits, TimesCaught, HumanTrips, GoldenBanked;

        public int Weight { get { int w = 0; foreach (int k in Carried) w += LootKind.All[k].Weight; return w; } }
        public int CarriedValue { get { int v = 0; foreach (int k in Carried) v += LootKind.All[k].Value; return v; } }
        public bool CanAct => Stun <= 0;
    }

    public sealed class Loot { public int Id, Kind; public Vec2 Pos; public float GrabDelay; }
    public sealed class Pickup { public Gadget Kind; public Vec2 Pos; public float Respawn; }
    /// <summary>Look is the loot kind a FakeLoot trap pretends to be.</summary>
    public sealed class Trap { public int Id, Owner, Look; public Gadget Kind; public Vec2 Pos; public float Arm; }
    /// <summary>A thrown gadget, or thrown loot when LootKind is 0 or more.</summary>
    public sealed class Projectile { public int Id, Owner, LootKind = -1; public Gadget Kind; public Vec2 Pos, Dir; public float Left; }

    public sealed class Cloud { public int Id; public Vec2 Pos; public float Left; }

    /// <summary>Patrols the garden and goes for raccoons carrying loot. Never enters the house.</summary>
    public sealed class Dog
    {
        public Vec2 Pos, LurePos; public int Target = -1, Waypoint; public float ChaseLeft, Rest, Trip, LureLeft;
    }

    public sealed class Human
    {
        public bool Awake; public Vec2 Pos; public float HuntLeft, Trip, LureLeft; public Vec2 LurePos;
        public int Target = -1;
    }

    /// <summary>
    /// Player is who did it or whom it happened to, Other the second one. For TrapSprung Player is the victim and Other the trap's owner,
    /// for HumanWoke Player is the loudest, for Dropped whoever lost it, or -1.
    /// </summary>
    public enum EventKind
    {
        Grabbed, Dropped, Banked, GadgetTaken, Dashed, Tackled, Thrown, Hit, Squeaked, TrapPlaced,
        TrapSprung, HumanWoke, HumanSlept, HumanTripped, Caught, GoldenAppeared, MatchEnded,
        Splatted, SockBurst, DogBarked, DogBit, DogTripped
    }

    /// <summary>Something the client should show or play a sound for.</summary>
    public readonly struct GameEvent
    {
        public readonly EventKind Kind; public readonly int Player, Other, Value; public readonly Vec2 Pos;
        public GameEvent(EventKind kind, Vec2 pos, int player = -1, int other = -1, int value = 0)
        { Kind = kind; Pos = pos; Player = player; Other = other; Value = value; }
    }
}
