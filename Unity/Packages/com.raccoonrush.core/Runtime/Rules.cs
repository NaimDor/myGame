namespace RaccoonRush.Core
{
    /// <summary>Every balance number in one place. Times are seconds, distances metres.</summary>
    public sealed class Rules
    {
        public const int TickRate = 30;
        public const float Dt = 1f / TickRate;

        public float MatchLength = 180f;
        public float GoldenAt = 150f;

        // Raccoon
        public float Radius = 0.35f;
        public float Speed = 5.2f;
        public float SlowPerWeight = 0.055f;
        public float MinSpeedFactor = 0.45f;
        public int MaxCarried = 8;
        public float GrabRange = 0.8f;
        public float BankRange = 1.3f;
        public float DashSpeed = 12f, DashTime = 0.18f, DashCooldown = 2.5f;
        public float StunTime = 1f, ProtectTime = 3f;

        // Gadgets
        public float ThrowSpeed = 13f, ThrowRange = 8f, AimAssistDegrees = 20f, HitRange = 0.7f;
        public float TrapRange = 0.55f, TrapArmTime = 0.8f, NoTrapNearCan = 2.5f;
        public int MaxTraps = 2;
        public float GadgetRespawn = 9f;

        public float SplatTime = 2f;
        public float CloudRadius = 1.8f, CloudTime = 5f, CloudSpeedFactor = 0.5f;
        public float GlueTime = 0.8f, GluePerWeight = 0.1f, GlueMax = 2.2f;
        public float FakeNoise = 8f;

        // Twists
        public float DarkHumanSight = 4f, DarkSight = 9f;
        public float IceGrip = 0.09f;   // share of the wanted speed gained each tick
        public float DogSpeed = 4.8f, DogSight = 4.5f, DogChase = 3f, DogRest = 4f, DogSafeNearCan = 2.5f, BarkNoise = 8f;

        // Noise and the human
        public float WakeAt = 100f;
        public float QuietPerSecond = 2.2f;
        public float NoisePerWeightMetre = 0.055f;
        public float DashNoise = 0.7f, TackleNoise = 4f, SqueakNoise = 6f, PotsNoise = 22f;
        public float HuntTime = 14f, NoiseAfterHunt = 35f;
        public float HumanSpeed = 4.3f, CatchRange = 0.75f, HumanSight = 9f;
        public float HumanTripTime = 2.2f, LureTime = 3f, CaughtStun = 1.5f;

        // Loot
        public int LootCount = 26;
        public float LootRespawn = 6f;
        public int GoldenValue = 60, GoldenWeight = 5;
    }

    public readonly struct LootKind
    {
        public readonly string Name; public readonly int Value, Weight;
        public LootKind(string name, int value, int weight) { Name = name; Value = value; Weight = weight; }

        public const int Golden = 6;
        public static readonly LootKind[] All =
        {
            new LootKind("Cookie", 5, 1), new LootKind("Cheese", 8, 1), new LootKind("Necklace", 15, 1),
            new LootKind("Cake", 18, 3), new LootKind("Vase", 24, 4), new LootKind("Television", 35, 6),
            new LootKind("Golden Trash Can", 60, 5),
        };
        /// <summary>How often each ordinary kind appears.</summary>
        public static readonly int[] Frequency = { 30, 24, 12, 16, 11, 7 };
    }

    public enum Gadget { None, Pillow, SqueakyToy, BananaPeel, PotsOnString, Tomato, StinkySock, GluePuddle, FakeLoot }

    /// <summary>One rule change that lasts the whole match.</summary>
    public enum Twist { None, PowerCut, SlipperyFloors, GuardDog }
}
