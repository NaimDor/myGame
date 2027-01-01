using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RaccoonRush.Core;
using Xunit;

/// <summary>These change the language, which is one for the whole program, so they never run at the same time as other tests that read texts.</summary>
[CollectionDefinition("Words", DisableParallelization = true)] public class WordsCollection { }

[Collection("Words")]
public class LanguageTests : IDisposable
{
    static readonly string Root = Find(); static string Find() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "Unity"))) d = d.Parent; return Path.Combine(d.FullName, "Unity"); }
    public LanguageTests() => Words.Read(File.ReadAllText(Path.Combine(Root, "Assets/Resources/Words.txt")));
    public void Dispose() { Words.Now = Tongue.English; Words.Missing.Clear(); }
    static string In(Tongue t, Func<string> f) { Words.Now = t; return f(); }

    [Fact] public void Every_text_is_there_in_every_language()
    {
        Assert.True(Words.All.Count > 200);
        foreach (var (key, all) in Words.All)
        {
            string[] Holes(string s) => Regex.Matches(s, @"\{\d\}").Select(m => m.Value).Distinct().OrderBy(x => x).ToArray();
            for (int i = 1; i < Words.Codes.Length; i++)
            {
                Assert.False(string.IsNullOrWhiteSpace(all[i]), $"{Words.Codes[i]}: {key}"); Assert.True(all[i] == all[i].Trim(), $"{Words.Codes[i]}: spaces around {key}");
                if (!all[i].Contains('|')) Assert.True(Holes(all[i]).SequenceEqual(Holes(key)), $"{Words.Codes[i]}: other places to fill in: {key}"); else Assert.Contains("{0}", all[i].Split('|').Last());
            }
        }
    }

    /// <summary>Looks through the code: what it says must be in the file, and nothing in the file may be left over.</summary>
    [Fact] public void The_file_and_the_code_agree()
    {
        string code = string.Join("\n", Directory.GetFiles(Path.Combine(Root, "Assets/Game"), "*.cs").Concat(Directory.GetFiles(Path.Combine(Root, "Packages/com.raccoonrush.core/Runtime"), "*.cs", SearchOption.AllDirectories)).Select(File.ReadAllText));
        var said = Regex.Matches(code, "\"((?:[^\"\\\\\n]|\\\\.)*)\"").Select(m => m.Groups[1].Value).ToHashSet();
        Assert.Equal("", string.Join(" # ", Words.All.Keys.Except(said)));
        var asked = new HashSet<string>(Regex.Matches(code, "\\b[TN]\\(\"((?:[^\"\\\\\n]|\\\\.)*)\"").Select(m => m.Groups[1].Value));
        foreach (System.Text.RegularExpressions.Match m in Regex.Matches(code, "Press\\([^;]*?, \"([A-Z][^\"]*)\", [\\d.f]+, [\\d.f]+, ")) asked.Add(m.Groups[1].Value);
        foreach (var i in Catalog.All) asked.Add(i.Name); foreach (string n in RaccoonModel.Names) asked.Add(n);
        foreach (System.Text.RegularExpressions.Match m in Regex.Matches(code, "new Emote\\(\"([^\"]*)\"")) asked.Add(m.Groups[1].Value);
        foreach (string list in new[] { "Lines", "GadgetNames", "Places", "LevelNames", "TwistNames", "TwistHints" }) foreach (System.Text.RegularExpressions.Match m in Regex.Matches(Regex.Match(code, "string\\[\\] " + list + " = \\{(.*?)\\};").Groups[1].Value, "\"([^\"]+)\"")) asked.Add(m.Groups[1].Value);
        foreach (string source in new[] { "Closed = [^;]*;", "Error = [^;]*;", "Refuse\\(g, [^;]*;", "Thrown\\(\"[^;]*;", "_notice = \"[^;]*;", "Tale\\([^;]*;", "Trap\\(a, b[^;]*;", "Add\\(\"[A-Z' ]+\"[^;]*;", "new Award\\(\"[^;]*;", "case Goal\\.\\w+: return [^;]*;", "Hint\\(int fps\\)[^;]*;", "Switch\\(\\d, \\d+, [^)]*\\)" })
            foreach (System.Text.RegularExpressions.Match m in Regex.Matches(code, source)) foreach (System.Text.RegularExpressions.Match s in Regex.Matches(m.Value, "\"((?:[^\"\\\\]|\\\\.)+)\"")) asked.Add(s.Groups[1].Value);
        asked.RemoveWhere(k => !k.Any(char.IsLetter)); Assert.True(asked.Count > 230, asked.Count.ToString()); Assert.Equal("", string.Join(" # ", asked.Except(Words.All.Keys)));
    }

    [Fact] public void The_font_can_draw_all_of_it()
    {
        var font = Characters(File.ReadAllBytes(Path.Combine(Root, "Assets/Resources/UI/RaccoonRush.ttf")));
        foreach (var (key, all) in Words.All) for (int i = 0; i < all.Length; i++) foreach (char c in Script.Visual(all[i], i == 1 || i == 4)) Assert.True(font.Contains(c), $"{Words.Codes[i]}: no '{c}' (U+{(int)c:X4}) for {key}");
        foreach (string own in Words.Own) Assert.All(Script.Visual(own, true), c => Assert.Contains(c, font));
        // Every character a name can have, also joined.
        for (int c = 32; c < 0xFFFF; c++) { string name = Profile.Clean("x" + (char)c); if (name.Length < 2 || c >= 0x100 && c < 0x250) continue; foreach (char d in Script.Visual(name + name[1] + name[1], false)) Assert.True(font.Contains(d), $"a name with U+{c:X4}"); }
    }

    /// <summary>The characters a TrueType font has (its format 4 table).</summary>
    static HashSet<char> Characters(byte[] f)
    {
        int U16(int at) => f[at] << 8 | f[at + 1]; int U32(int at) => U16(at) << 16 | U16(at + 2); var found = new HashSet<char>(); int cmap = Enumerable.Range(0, U16(4)).Select(i => 12 + 16 * i).Where(e => U32(e) == 0x636D6170).Select(e => U32(e + 8)).First();
        for (int t = 0; t < U16(cmap + 2); t++)
        {
            int at = cmap + U32(cmap + 8 + 8 * t); if (U16(at) != 4) continue; int n = U16(at + 6) / 2;
            for (int s = 0; s < n; s++) { int end = U16(at + 14 + 2 * s), start = U16(at + 16 + 2 * n + 2 * s); for (int c = start; c <= end && c != 0xFFFF; c++) found.Add((char)c); }
        }
        return found;
    }

    [Theory]
    [InlineData("PLAY 1/4", true, "PLAY 1/4")]
    [InlineData("שלום", true, "םולש")]
    [InlineData("שלום", false, "םולש")]
    [InlineData("עוד  1/4", true, "1/4  דוע")]
    [InlineData("+400 נצנצים", true, "םיצנצנ +400")]
    [InlineData("נתפסת!  -25", true, "-25  !תספתנ")]
    [InlineData("קוד (יומי)", true, "(ימוי) דוק")]
    [InlineData("לעדכן ב-TestFlight.", true, ".TestFlight-ב ןכדעל")]
    [InlineData("1.  \u2068Slick\u2069", true, "Slick  .1")]
    [InlineData("חטפת מ-\u2068Slick 2\u2069 3 פעמים", true, "םימעפ 3 Slick 2-מ תפטח")]
    [InlineData("\u2068דנה\u2069 tackled \u2068נועם\u2069 3 times", false, "הנד tackled םעונ 3 times")]
    [InlineData("a 50% b", true, "a 50% b")]
    [InlineData("עוד 50% הנחה", true, "החנה 50% דוע")]
    public void Right_to_left_text_is_put_in_order(string s, bool rtl, string drawn) => Assert.Equal(drawn, Script.Visual(s, rtl));

    [Fact] public void Arabic_letters_join()
    {
        Assert.Equal("\uFEE1\uFE8E\uFECC\uFEE7", Script.Visual("نعام", true));                       // noon starts, ain in the middle, alef ends, meem alone
        Assert.Equal("\uFEFB", Script.Visual("لا", true)); Assert.Equal("\uFEE1\uFEFC\uFEB3", Script.Visual("سلام", true));   // lam and alef become one
        Assert.Equal("\uFE80", Script.Visual("ء", true)); Assert.Equal(Script.Visual("كلب", true), Script.Visual("كَلْب", true));   // vowel marks are left out
        Assert.Equal("Slick \uFEEA\uFE91\uFE8E\uFEBB\uFE83", Script.Visual("أصابه \u2068Slick\u2069", true));
    }

    [Fact] public void Numbers_choose_the_right_form()
    {
        string Times(Tongue t, int n) => In(t, () => Words.N("once|twice|{0} times", n));
        Assert.Equal(new[] { "once", "twice", "3 times" }, new[] { 1, 2, 3 }.Select(n => Times(Tongue.English, n))); Assert.Equal(new[] { "פעם אחת", "פעמיים", "3 פעמים" }, new[] { 1, 2, 3 }.Select(n => Times(Tongue.Hebrew, n)));
        Assert.Equal(new[] { "1 раз", "2 раза", "5 раз", "11 раз", "12 раз", "21 раз", "22 раза" }, new[] { 1, 2, 5, 11, 12, 21, 22 }.Select(n => Times(Tongue.Russian, n))); Assert.Equal(new[] { "una vez", "2 veces" }, new[] { 1, 2 }.Select(n => Times(Tongue.Spanish, n)));
        Assert.Equal(new[] { "مرة واحدة", "مرتين", "7 مرات", "11 مرة", "105 مرات" }, new[] { 1, 2, 7, 11, 105 }.Select(n => Times(Tongue.Arabic, n))); Assert.Equal("+400 блестяшек", In(Tongue.Russian, () => Words.N("+{0} shinies", 400))); Assert.Equal("+5 shinies", In(Tongue.English, () => Words.N("+{0} shinies", 5)));
        foreach (var (key, all) in Words.All.Where(w => w.Value.Any(x => x.Contains('|')))) for (int n = 0; n < 130; n++) foreach (Tongue t in Enum.GetValues(typeof(Tongue))) Assert.False(string.IsNullOrEmpty(In(t, () => Words.N(key, n))));
    }

    [Fact] public void Statistics_speak_every_language()
    {
        var names = new[] { "You", "Luna", "דנה", "Slick" }; GameEvent E(EventKind k, int a, int b = -1, int v = 0) => new GameEvent(k, Vec2.Zero, a, b, v); var t = new Tally();
        foreach (var e in new[] { E(EventKind.Tackled, 1, 0), E(EventKind.Hit, 1, 0), E(EventKind.Splatted, 1, 0), E(EventKind.TrapSprung, 2, 2), E(EventKind.TrapSprung, 2, 2), E(EventKind.HumanWoke, 3), E(EventKind.Banked, 0, -1, 77) }) t.Hear(e);
        foreach (Tongue tongue in Enum.GetValues(typeof(Tongue))) { Words.Now = tongue; var a = t.Awards(names, 0); Assert.True(a.Count >= 4); Assert.All(a, x => { Assert.DoesNotContain("{", x.Text); Assert.DoesNotContain("|", x.Text); Words.T(x.Title); }); if (tongue == Tongue.Hebrew) Assert.Contains("חטפת מ-\u2068Luna\u2069 3 פעמים", a.Select(x => x.Text)); }
        Assert.Empty(Words.Missing);
    }

    [Fact] public void Names_can_be_written_in_every_language() { Assert.Equal("דנה", Profile.Clean(" דנה ")); Assert.Equal("Алёна", Profile.Clean("Алёна")); Assert.Equal("سارة", Profile.Clean("سارة")); Assert.Equal("Zoë", Profile.Clean("Zoë\u2068")); }
}
