using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

/// <summary>Every sound the game asks for exists, every file is used, and each one starts at once and doesn't distort.</summary>
public class SoundTests
{
    static readonly string Root = Find(), Folder = Path.Combine(Root, "Unity/Assets/Resources/Sound");
    static string Find() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "Unity"))) d = d.Parent; return d.FullName; }
    static string Base(string f) => Path.GetFileNameWithoutExtension(f).TrimEnd("0123456789".ToCharArray());

    [Fact] public void Code_and_files_agree()
    {
        string code = string.Concat(new[] { "Sound.cs", "MatchSound.cs", "GameApp.cs", "Interface.cs" }.Select(f => File.ReadAllText(Path.Combine(Root, "Unity/Assets/Game", f))));
        var have = Directory.GetFiles(Folder).Where(f => f.EndsWith(".wav") || f.EndsWith(".ogg")).Select(Base).ToHashSet(); var asked = new HashSet<string>();
        foreach (Match call in Regex.Matches(code, "(?:Sound\\.(?:At|Play|Sting)|Endless)\\(([^;]*?);")) foreach (Match s in Regex.Matches(call.Groups[1].Value, "\"([a-z_]+)\"")) asked.Add(s.Groups[1].Value);
        foreach (Match s in Regex.Matches(code, "return \"(step_[a-z]+)\"")) asked.Add(s.Groups[1].Value); foreach (Match s in Regex.Matches(code, "Voice\\(\"([a-z]+)\"")) asked.Add("voice_" + s.Groups[1].Value); asked.Remove("voice_");
        Assert.Empty(asked.Except(have)); Assert.Empty(have.Except(asked));
    }

    [Fact] public void Effects_are_clean()
    {
        foreach (string f in Directory.GetFiles(Folder, "*.wav"))
        {
            byte[] b = File.ReadAllBytes(f); Assert.Equal(1, BitConverter.ToInt16(b, 22)); Assert.Equal(44100, BitConverter.ToInt32(b, 24)); var x = new short[(b.Length - 44) / 2]; Buffer.BlockCopy(b, 44, x, 0, x.Length * 2); int top = x.Max(v => Math.Abs((int)v)), first = Array.FindIndex(x, v => Math.Abs((int)v) > top / 40);
            Assert.True(top > 1500 && top < 32000, f + " peak " + top); Assert.True(first < 44100 * 0.03, f + " starts late"); Assert.True(Math.Abs((int)x[^1]) < top / 12, f + " ends with a click"); Assert.InRange(x.Length / 44100f, 0.05f, 4f);
        }
    }

    // The two match loops play on top of each other, so they must be equally long to the sample.
    [Fact] public void Match_loops_fit() { long Length(string n) { byte[] b = File.ReadAllBytes(Path.Combine(Folder, n)); for (int i = b.Length - 27; ; i--) if (b[i] == 'O' && b[i + 1] == 'g' && b[i + 2] == 'g' && b[i + 3] == 'S') return BitConverter.ToInt64(b, i + 6); } Assert.Equal(44100 * 60, Length("music_sneak.ogg")); Assert.Equal(Length("music_sneak.ogg"), Length("music_chase.ogg")); }
}
