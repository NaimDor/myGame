using System.Linq;
using RaccoonRush.Core;
using UnityEngine;
using static RaccoonRush.Core.Words;

namespace RaccoonRush.Game
{
    /// <summary>Everything drawn over the game: menus, scores, buttons. Chunky rounded shapes, one cartoon font, and icons that are pictures of the real models.</summary>
    public sealed partial class GameApp
    {
        static readonly Color Gold = Art.Hex("ffd25a"), Ink = Art.Hex("1c2148"), Orange = Art.Hex("ff8f2e"), Blue = Art.Hex("3b8df2"), Purple = Art.Hex("8757ee"), Green = Art.Hex("35ad6c"), Slate = Art.Hex("515b8c"), Red = Art.Hex("e83e3a"), Cream = Art.Hex("fff6e6");
        GUIStyle _text; Texture2D _splat, _arrow;

        // The layout is 100 units tall and up to 178 wide, so squarer screens such as iPads scale by width.
        float U => Mathf.Min(Screen.height / 100f, Screen.width / 178f);

        void OnGUI()
        {
            if (_text == null) { _text = new GUIStyle { font = Resources.Load<Font>("UI/RaccoonRush"), alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow }; _splat = MakeSplat(); _arrow = MakeArrow(); }
            float cx = Screen.width / 2f;
            switch (_screen)
            {
                case Screens.Menu: if (Insight.Ask || _asking) AskScreen(cx + 38 * U); else if (_gift) GiftScreen(cx + 38 * U); else MenuScreen(cx + 38 * U); break;
                case Screens.Raccoons: RaccoonScreen(cx + 38 * U); break;
                case Screens.Settings: SettingsScreen(cx); break;
                case Screens.Language: LanguageScreen(cx); break;
                case Screens.Wardrobe: WardrobeScreen(cx + 35 * U); break;
                case Screens.Countdown:
                    if (_photo) break; Hud(); float part = _count - Mathf.Floor(_count); Title(cx, 45, 24 * (0.85f + 0.35f * part * part), Mathf.CeilToInt(_count).ToString(), Color.white);
                    if (_match.Twist != Twist.None) { Panel(Units(cx, 74, 92, 20), Fade(Ink, 0.82f), 5); Title(cx, 70.5f, 8, T(TwistNames[(int)_match.Twist]), Gold, 1, 84); Label(cx, 79, 4, T(TwistHints[(int)_match.Twist]), Color.white, fit: 86); }
                    break;
                case Screens.Playing: if (_photo) break; Hud(); Touch(); break;
                case Screens.Results: if (_stats) StatsScreen(cx); else { StageCrowd(i => Names[i]); EmoteRow(cx - 47.8f * U, 90); Results(cx + 36 * U); } break;
                case Screens.Friends: FriendsScreen(cx + 38 * U); break;
                case Screens.Join: JoinScreen(cx); break;
                case Screens.Lobby: StageCrowd(i => _stage.Count > 1 ? Called(_party.Taken[i]) : ""); EmoteRow(cx - 47 * U, 90); LobbyScreen(cx + 36 * U); break;
            }
            if (_fps.ShowCounter) Label(Screen.safeArea.xMax - 12 * U, 5, 3.4f, T("{0} fps", _fps.Measured), new Color(0.6f, 1f, 0.6f));
        }

        void Begin() { NewMatch(); _screen = Screens.Countdown; _count = 3; Count(); }

        // ---- Menus ----

        static readonly Color[] LevelColors = { Green, Blue, Art.Hex("e0433f") };

        void MenuScreen(float bx)
        {
            Title(bx - 21 * U, 12, 13, "RACCOON", Gold); Title(bx + 27 * U, 13.5f, 13, "RUSH", Orange); Label(bx, 24.5f, 3.6f, T("Grab loot, bank it, don't wake the human."), Cream, fit: 84);
            if (Press(bx, 35.5f, "PLAY", 76, 15.5f, Orange, Icons.Loot(LootKind.Golden), 9)) { _daily = NoDaily; Begin(); }
            for (int i = 0; i < LevelNames.Length; i++)
                if (Press(bx + Side * (i - 1) * 25.7f * U, 49, LevelNames[i], 24.5f, 9, i == (int)_level ? LevelColors[i] : Slate, null, 4)) { Choose((Level)i); PlayerPrefs.SetInt("bots", i); PlayerPrefs.Save(); }
            int todays = PlayerPrefs.GetInt(DailyKey(Today), 0); var wait = DailyHouse.UntilNext(System.DateTime.UtcNow);
            if (Press(bx - 19.5f * U, 61.5f, "FRIENDS", 37, 12, Green, Icons.Face((_who + 1) % RaccoonModel.All.Length), 4.4f)) { _notice = ""; _screen = Screens.Friends; }
            if (Press(bx + 19.5f * U, 61.5f, "DAILY", 37, 12, Blue, Icons.Human(false), 4.8f)) { _daily = Today; Begin(); }
            Label(bx, 71, 3.1f, (todays > 0 ? T("Today's best: {0}.", todays) : T("Daily house: the same for everyone.")) + "  " + T("New one in {0}h {1}m", (int)wait.TotalHours, wait.Minutes), Cream, fit: 84);
            if (Press(bx - 26.5f * U, 80, "RACCOON", 25, 12.5f, Purple, Icons.Face(_who), 3.4f, true)) _screen = Screens.Raccoons;
            if (Press(bx, 80, "OUTFITS", 25, 12.5f, Purple, Icons.Outfit(_who, Catalog.Find("crown")), 3.4f, true)) { _screen = Screens.Wardrobe; _page = 0; }
            if (Press(bx + 26.5f * U, 80, "SETTINGS", 25, 12.5f, Slate, null, 4)) _screen = Screens.Settings;
            Chip(_best > 0 ? bx - 19 * U : bx, 93.5f, $"{_wardrobe.Shinies}", Icons.Model("air_coin", 20, 5)); if (_best > 0) Chip(bx + 19 * U, 93.5f, T("Best {0}", _best), Icons.Loot(LootKind.Golden));
        }

        void SettingsScreen(float cx)
        {
            Panel(Units(cx, 50, 152, 92), Fade(Ink, 0.90f), 7); Title(cx, 12, 8, T("SETTINGS"), Gold);
            bool Switch(int n, float y, string name, bool on) => Press(cx + Side * (n - 1) * 47 * U, y, T(name) + ": " + T(on ? "on" : "off"), 44, y > 60 ? 11.5f : 13, on ? Green : Slate, null, y > 60 ? 4.4f : 4.8f, id: name + (on ? ": on" : ": off"));
            if (Switch(0, 28, "Music", Sound.MusicOn)) Sound.ToggleMusic(); if (Switch(1, 28, "Sounds", Sound.EffectsOn)) Sound.ToggleEffects(); if (Switch(2, 28, "Vibration", Haptics.On)) Haptics.Toggle();
            Label(cx, 41.5f, 4.6f, T("Frame rate"), Color.white); int[] options = _fps.Options.ToArray();
            for (int n = 0; n < options.Length; n++)
                if (Press(cx + (n - (options.Length - 1) / 2f) * 44 * U, 52, T("{0} fps", options[n]), 40, 13, _fps.Chosen == options[n] ? Green : Slate, null, 5.2f, id: options[n] + " fps")) _fps.Choose(options[n]);
            Label(cx, 63, 3.6f, T(FrameRate.Hint(_fps.Chosen)), Cream);
            if (Switch(0, 73, "FPS counter", _fps.ShowCounter)) _fps.ToggleCounter();
            if (Switch(1, 73, "Share play data", Insight.On)) { Insight.Answer(!Insight.On); if (Insight.On) OpenSession(); else Mark(false); }
            if (Press(cx + Side * 47 * U, 73, T("Language") + ": " + Own[(int)Now], 44, 11.5f, Purple, null, 4.4f, id: "Language")) _screen = Screens.Language;
            if (Press(cx, 87.5f, "BACK", 40, 11.5f, Blue, null, 5.2f)) _screen = Screens.Menu;
        }

        /// <summary>Every language in its own words.</summary>
        void LanguageScreen(float cx)
        {
            Panel(Units(cx, 50, 152, 92), Fade(Ink, 0.90f), 7); Title(cx, 12, 8, T("LANGUAGE"), Gold);
            for (int i = 0; i < Own.Length; i++)
                if (Press(cx + (i == 4 ? 0 : i % 2 == 0 ? -1 : 1) * 34 * U, 29 + i / 2 * 17, Own[i], 62, 13, i == (int)Now ? Green : Slate, null, 6, id: Codes[i]) && i != (int)Now) { Speak((Tongue)i); PlayerPrefs.SetString("language", Codes[i]); PlayerPrefs.Save(); Insight.Add("language", ("to", Codes[i])); }
            if (Press(cx, 87.5f, "BACK", 40, 11.5f, Blue, null, 5.2f)) _screen = Screens.Settings;
        }

        void RaccoonScreen(float bx)
        {
            Title(bx, 9, 7, T("CHOOSE YOUR RACCOON"), Gold, 1, 88);
            for (int i = 0; i < RaccoonModel.All.Length; i++)
            {
                Color c = Art.Hex(RaccoonModel.Colors[i]); float x = bx + Side * (i % 3 - 1) * 28 * U, y = 31 + i / 3 * 29; bool on = i == _who;
                if (on) Panel(Units(x, y + 0.4f, 28.4f, 29), Color.white, 5.6f);
                if (Card(x, y, 25.5f, 26, on ? c : Color.Lerp(c, Ink, 0.38f), Icons.Face(i), T(RaccoonModel.Names[i]), "", 4.6f) && !on) { _who = i; Insight.Add("raccoon", ("name", RaccoonModel.Names[i])); PlayerPrefs.SetInt("raccoon", i); PlayerPrefs.Save(); Dress(); Sound.Play("ui_pick"); Sound.Play("voice_happy", 0.9f, MatchSound.Tone[i], 0, -1, 0.12f); Haptics.Play(Buzz.Light); }
            }
            Label(bx, 78, 3.8f, T(Lines[_who]), Cream, fit: 88); if (Press(bx, 89.5f, "BACK", 40, 12, Blue, null, 5.5f)) _screen = Screens.Menu;
        }

        int Who => _party != null && _party.Seat >= 0 ? _party.Taken[_party.Seat].Raccoon : _who;   // in a room you may have got another one
        void Dress() => _stage.Dress(Who, _wardrobe.Outfit.ToArray());

        void WardrobeScreen(float cx)
        {
            const int perPage = 6; int pages = (Catalog.All.Length + perPage - 1) / perPage; Title(cx - 14 * U, 8, 7.5f, T("OUTFITS"), Gold, 1, 58); Chip(cx + 27 * U, 8, $"{_wardrobe.Shinies}", Icons.Model("air_coin", 20, 5));
            for (int n = 0; n < perPage && _page * perPage + n < Catalog.All.Length; n++)
            {
                Item i = Catalog.All[_page * perPage + n]; float x = cx + Side * (n % 3 - 1) * 31 * U, y = 32 + n / 3 * 34; bool worn = _wardrobe.Worn(i.Slot) == i, owned = _wardrobe.Owns(i), can = _wardrobe.Shinies >= i.Price && i.Goal == Goal.None;
                string state = worn ? T("Wearing") : owned ? T("Tap to wear") : i.Goal != Goal.None ? T(GoalText(i.Goal)) + $" {Mathf.Min(_wardrobe.Progress(i.Goal), i.GoalCount)}/{i.GoalCount}" : N("{0} shinies", i.Price);
                if (Card(x, y, 29, 31.5f, worn ? Green : owned ? Blue : can ? Orange : Slate, Icons.Outfit(Who, i), T(i.Name), state, 3.1f)) { bool ok = owned ? _wardrobe.Toggle(i) : _wardrobe.Buy(i); Insight.Add("shop", ("item", i.Id), ("did", ok ? owned ? worn ? "off" : "wear" : "buy" : i.Goal != Goal.None ? "locked" : "too_dear"), ("price", i.Price), ("shinies", _wardrobe.Shinies)); Sound.Play(!ok ? "ui_no" : owned ? "ui_wear" : "ui_buy"); Haptics.Play(!ok ? Buzz.Medium : owned ? Buzz.Light : Buzz.Success); if (ok) { SaveWardrobe(); Dress(); if (_party != null) _party.Change(_party.Hosting ? Named(Mine(Who)) : Mine(Who)); } }
            }
            if (Press(cx - 27 * U, 91.5f, "BACK", 34, 11, Blue, null, 5)) { _screen = _party != null ? Screens.Lobby : Screens.Menu; _lined = 0; }
            if (Press(cx + 27 * U, 91.5f, T("MORE  {0}/{1}", _page + 1, pages), 34, 11, Purple, null, 5, id: "MORE")) _page = (_page + 1) % pages;
        }

        static string GoalText(Goal g)
        {
            switch (g)
            {
                case Goal.Wins: return "Win matches";
                case Goal.HumanTrips: return "Trip the human";
                case Goal.GoldenCans: return "Bank golden cans";
                case Goal.OwnTraps: return "Hit your own trap";
                case Goal.Tackles: return "Tackle rivals";
                case Goal.DailyHouses: return "Daily houses";
                default: return "Play matches";
            }
        }

        void Results(float cx)
        {
            int[] rank = _match.Ranking(); int mine = System.Array.IndexOf(rank, Me), score = _match.Players[Me].Banked;   // the winner dances on the left
            Title(cx, 10, 11, T(Places[mine]), mine == 0 ? Gold : Color.white, 1, 84);
            // Always name the nearest rival: that gap is the reason to play again.
            string near = mine == 0 ? T("{0} ahead of {1}", score - _match.Players[rank[1]].Banked, Names[rank[1]]) : T("Only {0} behind {1}", _match.Players[rank[mine - 1]].Banked - score, Names[rank[mine - 1]]); Label(cx, 20.5f, 4.2f, near + (_newBest ? "   " + T("New best!") : ""), Cream, fit: 84);
            for (int i = 0; i < 4; i++)
            {
                int id = rank[i]; float y = 29.5f + 9 * i; Panel(Units(cx, y, 78, 8.3f), id == Me ? Fade(Color.white, 0.95f) : Fade(Ink, 0.80f), 4.3f); Color c = id == Me ? Ink : Color.white;
                Badge(cx - Side * 34.5f * U, y, 4.1f, _cast[id]); Label(cx - Side * 27 * U, y, 4.8f, $"{i + 1}.  {Apart(Names[id])}", c, Lead, id != Me, 46); Label(cx + Side * 35 * U, y, 5.2f, _match.Players[id].Banked.ToString(), id == Me ? Art.Hex("d9822b") : Gold, Trail, id != Me);
            }
            string award = Award(); Label(cx, 64.3f, 3.5f, award, Cream, fit: 82); if (Press(cx, 71.5f, "WHO GOT WHO?", 52, 7.6f, Purple, null, 4.4f)) { _stats = true; _statsAt = Time.time; }
            Label(cx, 79.3f, 3.8f, (_daily != NoDaily ? T("Best today: {0}", PlayerPrefs.GetInt(DailyKey(_daily), 0)) + "   " : "") + N("+{0} shinies", _reward.Shinies) + (_reward.DailyBonus ? " " + T("(daily bonus!)") : "") + string.Concat(_reward.Unlocked.Select(i => "   " + T("UNLOCKED: {0}!", T(i.Name)))), Gold, fit: 84);
            if (Time.time - _resultsAt < 0.8f) return;   // stops an accidental tap
            if (_party != null) { ResultsOnline(cx); return; }
            if (Press(cx + 20 * U, 90, "ONE MORE", 48, 14, Orange, null, 6.5f)) Begin();
            if (Press(cx - 26 * U, 90, "MENU", 36, 14, Blue, null, 5.5f)) { _daily = NoDaily; _screen = Screens.Menu; Dress(); }
        }

        // ---- During a match ----

        void Hud()
        {
            var me = _match.Players[Me]; bool up = _match.Human.Awake; if (up) Danger(); MatchCrowd(); if (me.Splat > 0) Splat();
            Rect safe = Screen.safeArea; float cx = Screen.width / 2f; int left = Mathf.CeilToInt(_match.Rules.MatchLength - _match.Time); bool late = left <= 30;
            Panel(Units(cx, 6.5f, 24, 10), late ? Fade(Red, 0.92f) : Fade(Ink, 0.80f), 5); Label(cx, 6.4f, late ? 6.6f + 0.5f * Mathf.Abs(Mathf.Sin(Time.time * 6)) : 6.4f, $"{left / 60}:{left % 60:00}", Color.white);
            // How close the human is to waking up.
            float w = 50, n = up ? 1 : Mathf.Clamp01(_match.Noise / _match.Rules.WakeAt), shake = n > 0.75f ? Mathf.Sin(Time.time * 45) * 0.35f * U : 0; Panel(Units(cx, 16, w, 5.4f), Fade(Ink, 0.80f), 2.7f);
            if (n > 0.03f) { var fill = Units(cx, 16, w - 1.4f, 4); fill.width = Mathf.Max(4 * U, fill.width * n); Round(fill, Color.Lerp(Color.Lerp(Green, Gold, n * 2), Red, n * 2 - 1), 2); Round(new Rect(fill.x + U, fill.y + 0.5f * U, fill.width - 2 * U, 1.1f * U), Fade(Color.white, 0.35f), 0.55f); }
            Label(cx + 2 * U, 16, 3, T(up ? "RUN!" : "NOISE"), Color.white); Icon(new Rect(cx - w / 2 * U - 5 * U + shake, 10.5f * U, 11 * U, 11 * U), Icons.Human(up));
            int row = 0;
            foreach (int id in _match.Ranking())
            {
                float y = _row[id] = 7 + 8.6f * row++, x = safe.xMin + 5 * U; var r = new Rect(x, (y - 3.6f) * U, 37 * U, 7.2f * U); Panel(r, Fade(id == Me ? Color.Lerp(Ink, Art.PlayerColors[id], 0.45f) : Ink, 0.78f), 3.6f);
                float At(float from) => x + (Rtl ? 37 - from : from) * U; Badge(At(4), y, 4, _cast[id]); Label(At(9.5f), y, 3.7f, Names[id], Color.white, Lead, true, 17); Label(At(34.5f), y, 4.4f, _match.Players[id].Banked.ToString(), Gold, Trail);
            }
            News(); if (me.CarriedValue > 0) Chip(cx, 93, T("Carrying {0}", me.CarriedValue), Icons.Loot(me.Carried[me.Carried.Count - 1]));
            if (_party is GuestParty g && g.Silence > 45) Title(cx, 42, 6, T("Waiting for the host..."), Gold);
            if (_bannerLeft > 0) Title(cx, 31, 8.5f * (1 + 0.45f * Mathf.Exp(-_bannerAge * 14)), _banner, Color.white, Mathf.Clamp01(_bannerLeft * 5), 150);
        }

        /// <summary>When the human is up but out of view, a red mark at the edge of the screen shows which way they are.</summary>
        void Danger()
        {
            Vector2 p = _view.HumanOnScreen(); if (p.x > 0.02f && p.x < 0.98f && p.y > 0 && p.y < 1) return;
            Vector2 way = new Vector2((p.x - 0.5f) * Screen.width, (0.5f - p.y) * Screen.height); Rect safe = Screen.safeArea; float hx = safe.width / 2 - 10 * U, hy = Screen.height / 2f - 26 * U, angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            way *= Mathf.Min(hx / Mathf.Max(1, Mathf.Abs(way.x)), hy / Mathf.Max(1, Mathf.Abs(way.y))); float near = 1 - Mathf.Clamp01((Vec2.Distance(_match.Human.Pos, _match.Players[Me].Pos) - 5) / 15);
            float size = (5.5f + 2.5f * near) * U * (1 + 0.08f * Mathf.Sin(Time.time * (8 + 8 * near))); var at = new Vector2(safe.center.x + way.x, Screen.height / 2f + way.y);
            Matrix4x4 was = GUI.matrix; GUIUtility.RotateAroundPivot(angle, at); Draw(new Rect(at.x + size * 0.75f, at.y - size * 0.55f, size * 0.9f, size * 1.1f), _arrow, Red); GUI.matrix = was;
            Circle(at, size * 1.14f, Color.white); Circle(at, size, Red); Icon(new Rect(at.x - size, at.y - size * 1.05f, size * 2, size * 2), Icons.Human(true));
        }

        /// <summary>Tomato over the middle of the screen, sliding down. The buttons stay visible.</summary>
        void Splat()
        {
            float left = _match.Players[Me].Splat, age = _match.Rules.SplatTime - left, r = 38 * U * Mathf.Min(1, 0.6f + age * 6); Draw(new Rect(Screen.width / 2f - r * 1.15f, 52 * U + age * 6 * U - r, r * 2.3f, r * 2), _splat, new Color(1, 1, 1, 0.96f * Mathf.Clamp01(left * 2)));
        }

        void Touch()
        {
            EmoteButton(); var me = _match.Players[Me]; float rest = Mathf.Clamp01(me.DashCooldown / _match.Rules.DashCooldown); bool usable = me.Held != Gadget.None || me.Carried.Count > 0; float r = Controls.ButtonRadius;
            Knob(Controls.DashCentre, r, Blue, rest, Icons.Model("air_dash", 0, 0), 0.95f); Knob(Controls.GadgetCentre, r, usable ? Orange : Slate, usable ? 0 : 1, me.Held != Gadget.None ? Icons.Gadget(me.Held) : me.Carried.Count > 0 ? Icons.Loot(me.Carried[me.Carried.Count - 1]) : null, 1.35f);
            if (usable) { string name = T(GadgetNames[(int)me.Held]); float y = (Screen.height - Controls.GadgetCentre.y + r * 0.84f) / U; Panel(Units(Controls.GadgetCentre.x, y, 4.5f + Wide(name) * 2.8f, 4.4f), Fade(Ink, 0.88f), 2.2f); Label(Controls.GadgetCentre.x, y, 2.8f, name, Color.white); }
            if (!_controls.StickActive) return; Vector2 o = Flip(_controls.StickOrigin), to = Flip(_controls.StickOrigin + Vector2.ClampMagnitude(_controls.StickNow - _controls.StickOrigin, Controls.StickRadius));
            Circle(o, Controls.StickRadius, Fade(Ink, 0.30f)); Ring(o, Controls.StickRadius, Fade(Color.white, 0.45f), 0.7f * U); Circle(to + new Vector2(0, 0.8f * U), Controls.StickRadius * 0.48f, Fade(Ink, 0.45f)); Circle(to, Controls.StickRadius * 0.46f, Fade(Color.white, 0.92f));
        }

        /// <summary>A round button with a lip. rest is how much of its waiting time is left.</summary>
        void Knob(Vector2 screen, float r, Color c, float rest, Texture icon, float iconSize)
        {
            Vector2 at = Flip(screen); Circle(at + new Vector2(0, 1.2f * U), r, Fade(Ink, 0.55f)); Circle(at + new Vector2(0, 0.7f * U), r, Color.Lerp(c, Ink, 0.45f)); Circle(at, r * 0.97f, rest > 0 ? Color.Lerp(c, Ink, 0.55f) : c);
            if (rest > 0 && rest < 1) Circle(at, r * 0.97f * (1 - rest), Fade(c, 0.85f)); Circle(at - new Vector2(0, r * 0.42f), r * 0.55f, Fade(Color.white, 0.10f)); Ring(at, r, Fade(Color.white, rest > 0 ? 0.35f : 0.85f), 0.55f * U);
            float s = r * iconSize; Icon(new Rect(at.x - s / 2 * 1.15f, at.y - s / 2 * 1.15f, s * 1.15f, s * 1.15f), icon, rest > 0 ? 0.55f : 1);
        }

        // ---- Building blocks. Sizes are in layout units, x is in pixels. ----

        Rect Units(float x, float y, float width, float height) => new Rect(x - width / 2 * U, (y - height / 2) * U, width * U, height * U);
        static Vector2 Flip(Vector2 p) => new Vector2(p.x, Screen.height - p.y);
        static Color Fade(Color c, float a) { c.a = a; return c; }

        void Round(Rect r, Color c, float corner) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, Mathf.Min(corner * U, r.height / 2, r.width / 2));
        static void Circle(Vector2 at, float r, Color c) => GUI.DrawTexture(new Rect(at.x - r, at.y - r, r * 2, r * 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, r);
        static void Ring(Vector2 at, float r, Color c, float width) => GUI.DrawTexture(new Rect(at.x - r, at.y - r, r * 2, r * 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, width, r);
        static void Draw(Rect r, Texture t, Color c) { var was = GUI.color; GUI.color = c; GUI.DrawTexture(r, t); GUI.color = was; }
        static void Icon(Rect r, Texture t, float alpha = 1) { if (t != null) Draw(r, t, new Color(1, 1, 1, alpha)); }

        void Panel(Rect r, Color c, float corner) { Round(new Rect(r.x, r.y + 0.7f * U, r.width, r.height), new Color(0.03f, 0.04f, 0.12f, 0.30f * c.a), corner); Round(r, c, corner); }

        /// <summary>A raccoon's face on its own colour.</summary>
        void Badge(float x, float y, float r, int who) { var at = new Vector2(x, y * U); Circle(at, r * 1.06f * U, Color.white); Circle(at, r * 0.92f * U, Art.Hex(RaccoonModel.Colors[who])); Icon(new Rect(x - r * 0.92f * U, (y - r * 0.92f) * U, r * 1.84f * U, r * 1.84f * U), Icons.Face(who)); }

        /// <summary>A small dark pill with a picture and a number.</summary>
        void Chip(float x, float y, string s, Texture icon)
        {
            float w = Mathf.Max(22, 14 + Wide(s) * 4.4f); Panel(Units(x, y, w, 8.4f), Fade(Ink, 0.82f), 4.2f); Icon(Units(x - Side * (w / 2 - 4.4f) * U, y, 10.8f, 10.8f), icon); Label(x + Side * 3.6f * U, y, 4.4f, s, Gold);
        }

        /// <summary>The raised face of something you can tap. Moves down while a finger is on it. Returns how far.</summary>
        float Raise(Rect r, Color c, float corner)
        {
            bool held = Input.GetMouseButton(0) && r.Contains(Event.current.mousePosition); float lip = 1.5f * U, down = held ? lip * 0.7f : 0; Round(new Rect(r.x - 0.5f * U, r.y - 0.5f * U, r.width + U, r.height + lip + 1.2f * U), Fade(Ink, 0.55f), corner + 0.6f);
            Round(new Rect(r.x, r.y + lip, r.width, r.height), Color.Lerp(c, Ink, 0.45f), corner); var face = new Rect(r.x, r.y + down, r.width, r.height); Round(face, c, corner); Round(new Rect(r.x + 1.2f * U, r.y + down + 0.9f * U, r.width - 2.4f * U, r.height * 0.36f), Fade(Color.white, 0.16f), corner * 0.8f); return down;
        }

        /// <summary>A button. s is what the code calls it and gets translated, unless there is an id: then s is ready to be drawn.</summary>
        bool Press(float x, float y, string s, float width, float height, Color c, Texture icon, float size, bool above = false, string id = null)
        {
            string text = id == null ? T(s) : s; id = id ?? s;
            var r = Units(x, y, width, height); float down = Raise(r, c, Mathf.Min(4.5f, height / 2)) / U;
            if (icon == null) Label(x, y + down, size, text, Color.white, fit: width - Mathf.Min(5, width * 0.14f));
            else if (above) { float k = height * 1.0f; Icon(new Rect(x - k / 2 * U, r.y + (down - height * 0.20f) * U, k * U, k * U), icon); Label(x, y + down + height * 0.30f, size, text, Color.white, fit: width - 2); }
            else { float k = height * 1.18f; float off = width < 50 ? k * 0.5f + 0.4f : height * 0.42f; Icon(new Rect(Rtl ? r.xMax - (1.5f + k) * U : r.x + 1.5f * U, r.y + (down - height * 0.13f) * U, k * U, k * U), icon); Label(x + Side * off * U, y + down, size, text, Color.white, fit: 2 * Mathf.Min(width / 2 - off - (width < 50 ? 0.7f : 2), width / 2 + off - k - 2)); }
            if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return false;
            Sound.Play(id == "BACK" || id == "MENU" || id == "LEAVE" || id == "CANCEL" ? "ui_back" : "ui_tap", 1, 1, 0, -1, 0, false); Haptics.Play(Buzz.Light); Tapped(id); return true;
        }

        bool Card(float x, float y, float width, float height, Color c, Texture icon, string name, string state, float size)
        {
            var r = Units(x, y, width, height); float down = Raise(r, c, 4.5f), pad = 1.3f * U, tall = r.height - (state == "" ? 7.6f : 10.6f) * U; Round(new Rect(r.x + pad, r.y + down + pad, r.width - pad * 2, tall), Fade(Ink, 0.34f), 3.4f);
            float k = Mathf.Min(r.width - pad * 2, tall); Icon(new Rect(x - k / 2, r.y + down + pad + (tall - k) / 2, k, k), icon); float under = (r.y + down + pad + tall) / U;
            Label(x, under + (state == "" ? 3.2f : 2.7f), size, name, Color.white, fit: width - 2.4f); if (state != "") Label(x, under + 6.6f, 2.7f, state, Cream, fit: width - 2.4f);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        // ---- Text. Languages that run from right to left also mirror each row: its picture and first words are on the right. ----

        static float Side => Rtl ? -1 : 1;
        static TextAnchor Lead => Rtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        static TextAnchor Trail => Rtl ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        readonly System.Collections.Generic.Dictionary<string, string> _drawn = new System.Collections.Generic.Dictionary<string, string>(); readonly System.Collections.Generic.Dictionary<string, float> _wide = new System.Collections.Generic.Dictionary<string, float>(); int _measuredAt;

        /// <summary>The language the phone is set to, or the one picked in Settings.</summary>
        void StartWords()
        {
            Read(Resources.Load<TextAsset>("Words").text); int saved = System.Array.IndexOf(Codes, PlayerPrefs.GetString("language", "")); if (saved >= 0) { Speak((Tongue)saved); return; }
            switch (Application.systemLanguage) { case SystemLanguage.Hebrew: Speak(Tongue.Hebrew); break; case SystemLanguage.Russian: Speak(Tongue.Russian); break; case SystemLanguage.Spanish: Speak(Tongue.Spanish); break; case SystemLanguage.Arabic: Speak(Tongue.Arabic); break; default: Speak(Tongue.English); break; }
        }

        void Speak(Tongue t) { Now = t; _drawn.Clear(); _wide.Clear(); Names[Me] = T("You"); }

        /// <summary>The characters in the order they are drawn.</summary>
        string Drawn(string s) { if (!_drawn.TryGetValue(s, out var v)) { if (_drawn.Count > 1500) _drawn.Clear(); _drawn[s] = v = Script.Visual(s, Rtl); } return v; }

        /// <summary>How wide a text is, in units, when its size is 1.</summary>
        float Wide(string s)
        {
            int px = Mathf.Max(16, Mathf.RoundToInt(5 * U)); if (px != _measuredAt) { _measuredAt = px; _wide.Clear(); }
            if (!_wide.TryGetValue(s, out float w)) { if (_wide.Count > 1500) _wide.Clear(); _text.fontSize = px; _wide[s] = w = _text.CalcSize(new GUIContent(Drawn(s))).x / px; } return w;
        }

        void Write(Rect r, string s, Color c) { _text.normal.textColor = QualitySettings.activeColorSpace == ColorSpace.Linear ? new Color(c.gamma.r, c.gamma.g, c.gamma.b, c.a) : c; GUI.Label(r, Drawn(s), _text); }   // text colours skip Unity's usual conversion

        /// <summary>fit is the widest it may be. Longer texts get smaller.</summary>
        void Label(float x, float y, float size, string s, Color c, TextAnchor at = TextAnchor.MiddleCenter, bool shadow = true, float fit = 0)
        {
            if (fit > 0) size = Mathf.Min(size, fit / Mathf.Max(0.01f, Wide(s))); _text.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * U)); _text.alignment = at; float w = 200 * U; var r = new Rect(at == TextAnchor.MiddleLeft ? x : at == TextAnchor.MiddleRight ? x - w : x - w / 2, (y - size) * U, w, size * 2 * U);
            if (shadow) Write(new Rect(r.x, r.y + Mathf.Max(1, size * 0.09f * U), w, r.height), s, new Color(0.05f, 0.06f, 0.18f, 0.75f * c.a)); Write(r, s, c);
        }

        /// <summary>Big text with a thick dark outline.</summary>
        void Title(float x, float y, float size, string s, Color c, float alpha = 1, float fit = 0)
        {
            if (fit > 0) size = Mathf.Min(size, fit / Mathf.Max(0.01f, Wide(s))); _text.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * U)); _text.alignment = TextAnchor.MiddleCenter; float w = 220 * U, e = size * 0.075f * U; var r = new Rect(x - w / 2, (y - size) * U, w, size * 2 * U); Color ink = Fade(Ink, alpha * alpha);
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; Write(new Rect(r.x + Mathf.Cos(a) * e, r.y + Mathf.Sin(a) * e + (Mathf.Sin(a) > 0.3f ? e * 0.9f : 0), w, r.height), s, ink); }
            Write(r, s, Fade(c, alpha));
        }

        // ---- Two shapes worked out once ----

        static Texture2D MakeSplat()
        {
            const int n = 320; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var px = new Color[n * n]; var blobs = new System.Collections.Generic.List<Vector3> { new Vector3(0, 0, 0.42f) }; var rng = new Rng(12);
            float R(float a, float b) => a + (b - a) * rng.Range(1000) / 999f;
            for (int i = 0; i < 13; i++) { float a = i * 0.483f + R(-0.12f, 0.12f), far = R(0.42f, 0.62f), r = R(0.07f, 0.15f); blobs.Add(new Vector3(Mathf.Cos(a) * far, Mathf.Sin(a) * far, r)); if (i % 3 == 0) blobs.Add(new Vector3(Mathf.Cos(a) * 0.84f, Mathf.Sin(a) * 0.84f, R(0.03f, 0.06f))); }
            float Field(float x, float y) { float f = 0; foreach (var b in blobs) { float d = (x - b.x) * (x - b.x) + (y - b.y) * (y - b.y); f += b.z * b.z / (d + 0.0004f); } return f; }
            Color deep = Art.Hex("b3161c"), red = Art.Hex("e8322a"), seed = Art.Hex("ffd98a");
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                float x = (i + 0.5f) / n * 2 - 1, y = (j + 0.5f) / n * 2 - 1, f = Field(x, y), inside = Mathf.Clamp01((f - 1) * 9); if (f < 0.9f) { px[j * n + i] = Fade(deep, 0); continue; }
                // Thick at the edge like real sauce: lit from the top left.
                float slope = (Field(x + 0.012f, y - 0.012f) - Field(x - 0.012f, y + 0.012f)) / f, bulge = Mathf.Clamp01(2.4f - f), shine = Mathf.Clamp01(slope * 5 * bulge - 0.25f), dark = Mathf.Clamp01(-slope * 4 * bulge); Color c = Color.Lerp(Color.Lerp(red, deep, dark * 0.8f), Color.white, shine * 0.75f);
                for (int k = 0; k < 11; k++) { float a = k * 2.4f, q = 0.09f + 0.027f * k, sx = x - Mathf.Cos(a) * q, sy = y - Mathf.Sin(a) * q, u = sx * Mathf.Cos(a) + sy * Mathf.Sin(a), v = sy * Mathf.Cos(a) - sx * Mathf.Sin(a); c = Color.Lerp(c, seed, Mathf.Clamp01((1 - (u * u / 0.0011f + v * v / 0.0004f)) * 3) * 0.9f); }
                px[j * n + i] = Fade(c, inside);
            }
            t.SetPixels(px); t.Apply(true, true); return t;
        }

        static Texture2D MakeArrow()
        {
            const int n = 96; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float x = (i + 0.5f) / n, y = Mathf.Abs((j + 0.5f) / n * 2 - 1); t.SetPixel(i, j, new Color(1, 1, 1, Mathf.Clamp01((0.94f - x - y * 0.9f) * n / 3))); }
            t.Apply(true, true); return t;
        }
    }
}
