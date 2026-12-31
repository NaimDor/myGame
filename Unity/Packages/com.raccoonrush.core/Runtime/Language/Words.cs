using System;
using System.Collections.Generic;
using System.Globalization;

namespace RaccoonRush.Core
{
    /// <summary>The order is that of Words.Codes. The number is saved nowhere, the code is.</summary>
    public enum Tongue { English, Hebrew, Russian, Spanish, Arabic }

    /// <summary>
    /// Everything the game says, in the player's language. The English sentence is the key; the others are in Resources/Words.txt.
    /// {0} is who did it, {1} whom, {2} how much. Sentences about "you" are separate keys, because most languages change the verb.
    /// </summary>
    public static class Words
    {
        public static readonly string[] Codes = { "en", "he", "ru", "es", "ar" };
        /// <summary>Every language in its own words, so that anyone can find theirs.</summary>
        public static readonly string[] Own = { "English", "עברית", "Русский", "Español", "العربية" };

        public static Tongue Now = Tongue.English;
        public static bool Rtl => Now == Tongue.Hebrew || Now == Tongue.Arabic;
        /// <summary>Asked for but not in the file. The test run prints them.</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>();
        static Dictionary<string, string[]> _all = new Dictionary<string, string[]>();
        public static IReadOnlyDictionary<string, string[]> All => _all;

        /// <summary>Blocks with an empty line between them: the English text, then one line per language such as "he: ...". Lines with # are notes.</summary>
        public static void Read(string file)
        {
            var all = new Dictionary<string, string[]>(); string key = null;
            foreach (string raw in file.Replace("\r", "").Split('\n'))
            {
                if (raw.StartsWith("#")) continue; if (raw.Trim() == "") { key = null; continue; }
                if (key == null) { key = raw; if (all.ContainsKey(key)) throw new FormatException("Twice: " + key); all[key] = new string[Codes.Length]; all[key][0] = key; continue; }
                int at = raw.IndexOf(": ", StringComparison.Ordinal), n = at < 0 ? -1 : Array.IndexOf(Codes, raw.Substring(0, at)); if (n < 1) throw new FormatException("Not a language: " + raw); all[key][n] = raw.Substring(at + 2);
            }
            _all = all;
        }

        static string Find(string key) { if (Now == Tongue.English) return key; if (_all.TryGetValue(key, out var t) && t[(int)Now] != null) return t[(int)Now]; Missing.Add(key); return key; }

        public static string T(string key, params object[] with) { string s = Find(key); return with.Length == 0 ? s : Fill(s, with); }

        /// <summary>With a number that decides the form. The forms stand behind each other with | between them. {0} is the number.</summary>
        public static string N(string key, int n) { string[] forms = Find(key).Split('|'); return Fill(forms[Form(Now, n, forms.Length)], new object[] { n }); }

        public static int Form(Tongue t, int n, int forms)
        {
            if (forms == 1) return 0; int ten = n % 10, hundred = n % 100;
            if (t == Tongue.Russian) return ten == 1 && hundred != 11 ? 0 : ten >= 2 && ten <= 4 && (hundred < 12 || hundred > 14) ? 1 : 2;
            if (t == Tongue.Arabic && forms == 4) return n == 1 ? 0 : n == 2 ? 1 : hundred >= 3 && hundred <= 10 ? 2 : 3;
            return n == 1 ? 0 : forms == 2 || n != 2 ? forms - 1 : 1;
        }

        /// <summary>For something that has its own direction, such as a name, inside a longer text.</summary>
        public static string Apart(string name) => Rtl || Script.HasRtl(name) ? Script.Open + name + Script.Close : name;

        /// <summary>Text that is already in the player's language and part of the sentence, unlike a name.</summary>
        public sealed class Ready { readonly string _s; public Ready(string s) { _s = s; } public override string ToString() => _s; }

        static string Fill(string s, object[] with) { var a = new object[with.Length]; for (int i = 0; i < a.Length; i++) a[i] = with[i] is string x ? Apart(x) : with[i]; return string.Format(CultureInfo.InvariantCulture, s, a); }

        /// <summary>The sentence that fits who is meant: you did it, it happened to you, or two others.</summary>
        public static string About(int me, int who, int whom, string[] names, int much, string you, string toYou, string others) => T(who == me ? you : whom == me ? toYou : others, names[who], whom < 0 ? "" : names[whom], much);
    }
}
