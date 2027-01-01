using System;

namespace RaccoonRush.Core
{
    /// <summary>How well the bots play. Medium is what the daily house and matches with friends always use.</summary>
    public enum Level { Easy, Medium, Hard }

    /// <summary>Plays through the same inputs as a person, and has no advantage on any level: no extra speed, strength or sight. Greed and Mischief give each bot a personality.</summary>
    public sealed class Bot
    {
        /// <summary>Easy bots stroll, in share of full speed, and lose interest this often per second.</summary>
        const float Stroll = 0.6f, Distracted = 0.25f;

        readonly int _id; readonly Rng _rng; readonly Level _level = Level.Medium; float _pause;
        public readonly float Greed, Mischief, Skill;
        int _goal = -1; bool _bank; float _think; bool _useGadget, _dash; Vec2 _wander;

        public Bot(int id, ulong seed, float skill = 0.7f)
        {
            _id = id; _rng = new Rng(seed * 31 + (ulong)id + 7); Skill = skill;
            Greed = _rng.Range(0.25f, 1f); Mischief = _rng.Range(0.1f, 1f);
        }

        /// <summary>A bot for a match against you.</summary>
        public static Bot For(Level level, int id, ulong seed) => new Bot(id, seed, level, level == Level.Easy ? 0.1f : level == Level.Hard ? 1f : 0.55f);
        Bot(int id, ulong seed, Level level, float skill) : this(id, seed, skill) { _level = level; if (level == Level.Hard) Mischief = 0.6f + 0.4f * Mischief; }

        public PlayerInput Decide(Match m)
        {
            var me = m.Players[_id]; var input = new PlayerInput();
            if (!me.CanAct || m.Over) return input;
            _dash = _useGadget = false;
            if ((_think -= Rules.Dt) <= 0) { _think = _level == Level.Easy ? _rng.Range(0.6f, 1.4f) : _rng.Range(0.15f, 0.55f - 0.35f * Skill); Think(m, me); }
            if (_level == Level.Easy)
            {
                // Easily distracted: now and then it wanders off and then just looks around.
                if (_pause > 0) _pause -= Rules.Dt; else if (_rng.Value() < Distracted * Rules.Dt) _pause = _rng.Range(2f, 5f);
                if (_pause > 0 && !m.Human.Awake) { if (_pause > 1) input.Move = m.House.Steer(me.Pos, _wander) * Stroll; return input; }
            }

            float home = m.House.PathLength(me.Pos, me.Can) / m.SpeedOf(me);
            bool goHome = me.CarriedValue > 0 && ((_level == Level.Hard ? _bank : me.CarriedValue >= 25 + 60 * Greed) || me.Carried.Count >= m.Rules.MaxCarried
                || me.Carried.Contains(LootKind.Golden) || m.Rules.MatchLength - m.Time < home + 3f
                || (m.Human.Awake && me.CarriedValue > 30));

            Vec2 threat = me.Pos - m.Human.Pos;
            if (m.Human.Awake && m.Human.Trip <= 0 && me.Protected <= 0 && threat.Length < (_level == Level.Hard ? 5f : 3.5f) && m.House.Sees(me.Pos, m.Human.Pos))
            {
                input.Move = Flee(m, me); _dash = me.DashCooldown <= 0 && threat.Length < 2f;
            }
            else if (goHome) input.Move = m.House.Steer(me.Pos, me.Can);
            else
            {
                Vec2 at = _wander; bool found = false;
                foreach (var l in m.Loot) if (l.Id == _goal) { at = l.Pos; found = true; }
                foreach (var t in m.Traps) if (t.Id == _goal) { at = t.Pos; found = true; }
                if (!found && _goal >= 0) { _goal = -1; _think = 0; }
                input.Move = m.House.Steer(me.Pos, at);
            }
            if (_level == Level.Easy) input.Move = input.Move * Stroll;
            // A hard bot also dashes to get somewhere sooner, while that isn't about to wake the human.
            else if (_level == Level.Hard && !_dash && me.DashCooldown <= 0 && m.Noise < 0.6f * m.Rules.WakeAt && Vec2.Dot(input.Move.Normalized, me.Facing) > 0.97f && home > 1f) _dash = true;
            // Tomato in the eyes: stagger about.
            if (me.Splat > 0) input.Move = new Vec2(input.Move.X + _rng.Range(-1.2f, 1.2f), input.Move.Y + _rng.Range(-1.2f, 1.2f));
            input.Dash = _dash; input.UseGadget = _useGadget;
            return input;
        }

        void Think(Match m, Raccoon me)
        {
            float best = -1; _goal = -1;
            foreach (var l in m.Loot)
            {
                int d = m.House.PathLength(me.Pos, l.Pos); if (d < 0 || (m.Twist == Twist.PowerCut && d > m.Rules.DarkSight && l.Kind != LootKind.Golden)) continue;
                var k = LootKind.All[l.Kind];
                float score = k.Value / (d + 3f + k.Weight * 0.8f) * _rng.Range(0.6f + 0.4f * Skill, 1f);
                if (score > best) { best = score; _goal = l.Id; }
            }
            if (_level == Level.Hard) Plan(m, me);
            // Bots fall for fake loot too, the weaker ones more often.
            foreach (var t in m.Traps)
            {
                if (t.Kind != Gadget.FakeLoot || t.Owner == me.Id || _rng.Value() < Skill) continue;
                float score = LootKind.All[t.Look].Value / (m.House.PathLength(me.Pos, t.Pos) + 5f);
                if (score > best) { best = score; _goal = t.Id; }
            }
            if (_wander.Length < 0.1f || Vec2.Distance(me.Pos, _wander) < 1.5f) _wander = m.House.IndoorFloor[_rng.Range(m.House.IndoorFloor.Count)];

            foreach (var o in m.Players)
            {
                if (o == me || o.Protected > 0) continue;
                float d = Vec2.Distance(me.Pos, o.Pos); bool ahead = Vec2.Dot((o.Pos - me.Pos).Normalized, me.Facing) > 0.93f;
                if (d > 6f || !ahead || !m.House.Sees(me.Pos, o.Pos)) continue;
                bool worth = o.CarriedValue >= 10 && _rng.Value() < (_level == Level.Easy ? 0.06f : 0.3f + 0.7f * Mischief);
                if (!worth) continue;
                if (d < 1.9f && me.DashCooldown <= 0) _dash = true;
                else if (me.Held == Gadget.Pillow || me.Held == Gadget.Tomato || me.Held == Gadget.StinkySock) _useGadget = true;
            }
            // Traps belong in doorways; toys are for sending the human somewhere else.
            if ((me.Held == Gadget.BananaPeel || me.Held == Gadget.PotsOnString || me.Held == Gadget.GluePuddle) && Doorway(m.House, me.Pos) && _rng.Value() < (_level == Level.Easy ? 0.1f : Mischief)) _useGadget = true;
            if (me.Held == Gadget.FakeLoot && !m.House.Garden(me.Pos) && _rng.Value() < 0.3f * Mischief) _useGadget = true;
            if ((me.Held == Gadget.SqueakyToy || me.Held == Gadget.StinkySock) && m.Human.Awake && m.Human.Target == me.Id) _useGadget = true;
        }

        /// <summary>How a hard bot chooses: whatever brings in the most for the time it takes, all the way to the can. Going home now is one of the choices.</summary>
        void Plan(Match m, Raccoon me)
        {
            const float slower = 0.03f; float patience = 12f + 10f * Greed;
            float pace = 1 + slower * me.Weight, best = me.CarriedValue / (m.House.PathLength(me.Pos, me.Can) * pace + patience); _bank = me.CarriedValue > 0; _goal = -1;
            if (me.Carried.Count >= m.Rules.MaxCarried) return;
            foreach (var l in m.Loot)
            {
                int d = m.House.PathLength(me.Pos, l.Pos); if (d < 0 || (m.Twist == Twist.PowerCut && d > m.Rules.DarkSight && l.Kind != LootKind.Golden)) continue;
                var k = LootKind.All[l.Kind]; float value = k.Value, mine = Vec2.Distance(me.Pos, l.Pos);
                foreach (var o in m.Players) if (o != me && o.CanAct && Vec2.Distance(o.Pos, l.Pos) + 1f < mine) { value *= 0.8f; break; }   // someone else may get there first
                float score = (me.CarriedValue + value) / (d * pace + m.House.PathLength(l.Pos, me.Can) * (pace + slower * k.Weight) + patience);
                if (score > best) { best = score; _goal = l.Id; _bank = false; }
            }
        }

        static Vec2 Flee(Match m, Raccoon me)
        {
            int[] f = m.House.Field(m.Human.Pos); Vec2 best = Vec2.Zero; int bestD = -1;
            int x = (int)me.Pos.X, y = (int)me.Pos.Y;
            for (int k = 0; k < 4; k++)
            {
                int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                if (m.House.Solid(nx, ny) || f[ny * m.House.Width + nx] <= bestD) continue;
                bestD = f[ny * m.House.Width + nx]; best = (new Vec2(nx + 0.5f, ny + 0.5f) - me.Pos).Normalized;
            }
            return best;
        }

        static bool Doorway(House h, Vec2 p)
        {
            int x = (int)Math.Floor(p.X), y = (int)Math.Floor(p.Y);
            return (h.Solid(x - 1, y) && h.Solid(x + 1, y)) || (h.Solid(x, y - 1) && h.Solid(x, y + 1));
        }
    }
}
