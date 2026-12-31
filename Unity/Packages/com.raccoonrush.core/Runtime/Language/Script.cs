using System.Collections.Generic;
using System.Text;

namespace RaccoonRush.Core
{
    /// <summary>
    /// Puts text in the order it is drawn. Unity's simple text drawing goes from left to right and doesn't join letters, so Hebrew and Arabic
    /// are turned around here (a short form of the Unicode bidirectional algorithm for single lines) and Arabic letters get their joined shapes.
    /// </summary>
    public static class Script
    {
        /// <summary>Marks around a name or anything else that has its own direction, so that it can't mix up the sentence around it.</summary>
        public const char Open = '\u2068', Close = '\u2069';

        public static bool IsRtl(char c) => c >= '\u0590' && c <= '\u08FF' || c >= '\uFB1D' && c <= '\uFEFC';
        public static bool HasRtl(string s) { foreach (char c in s) if (IsRtl(c)) return true; return false; }

        /// <summary>The characters from left to right as they should be drawn. rtl is the direction of the sentence.</summary>
        public static string Visual(string s, bool rtl)
        {
            bool turn = false; foreach (char c in s) if (IsRtl(c) || c == Open || c == Close) { turn = true; break; }
            return turn ? Order(Join(s), rtl) : s;
        }

        enum Way { Left, Right, Number, Neutral }

        static string Order(string s, bool rtl)
        {
            // Every item is one character, or a marked part that has already been put in order.
            var item = new List<string>(); var way = new List<Way>();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i]; if (c == Close) continue;
                if (c == Open)
                {
                    int deep = 1, end = i + 1; while (end < s.Length) { if (s[end] == Open) deep++; else if (s[end] == Close && --deep == 0) break; end++; }
                    string part = s.Substring(i + 1, end - i - 1); item.Add(Order(part, StartsRtl(part, rtl))); way.Add(Way.Neutral); i = end; continue;
                }
                item.Add(c.ToString()); way.Add(IsRtl(c) ? Way.Right : c >= '0' && c <= '9' ? Way.Number : char.IsLetter(c) ? Way.Left : Way.Neutral);
            }
            int n = item.Count;
            // Signs that belong to a number: +5, 3/10, 1:30, 50%.
            for (int i = 0; i < n; i++)
            {
                if (way[i] != Way.Neutral || item[i].Length != 1) continue; char c = item[i][0]; bool before = i > 0 && way[i - 1] == Way.Number, after = i + 1 < n && way[i + 1] == Way.Number;
                if (after && (before ? "/:.,-+".IndexOf(c) >= 0 : "+-×".IndexOf(c) >= 0 && (i == 0 || item[i - 1] == " " || item[i - 1] == "(")) || before && c == '%') way[i] = Way.Number;
            }
            var level = new int[n]; Way strong = rtl ? Way.Right : Way.Left, start = strong;
            for (int i = 0; i < n; i++) { if (way[i] == Way.Number) { if (strong == Way.Left) way[i] = Way.Left; } else if (way[i] != Way.Neutral) strong = way[i]; }
            for (int i = 0; i < n; i++)
            {
                if (way[i] != Way.Neutral) continue; int end = i; while (end < n && way[end] == Way.Neutral) end++;
                Way a = i == 0 ? start : way[i - 1], b = end == n ? start : way[end]; if (a == Way.Number) a = Way.Right; if (b == Way.Number) b = Way.Right;
                for (Way to = a == b ? a : start; i < end; i++) way[i] = to; i--;
            }
            int top = 0; for (int i = 0; i < n; i++) { level[i] = way[i] == Way.Right ? 1 : way[i] == Way.Number || rtl ? 2 : 0; if (level[i] > top) top = level[i]; if (level[i] == 1 && item[i].Length == 1) item[i] = Mirror(item[i][0]).ToString(); }
            for (int l = top; l > 0; l--) for (int i = 0; i < n; i++) if (level[i] >= l) { int end = i; while (end < n && level[end] >= l) end++; item.Reverse(i, end - i); System.Array.Reverse(level, i, end - i); i = end; }
            return string.Concat(item);
        }

        static bool StartsRtl(string s, bool otherwise) { foreach (char c in s) if (IsRtl(c)) return true; else if (char.IsLetter(c)) return false; return otherwise && s.IndexOf(Open) >= 0; }

        static char Mirror(char c) { int i = "()[]<>«»".IndexOf(c); return i < 0 ? c : "()[]<>«»"[i ^ 1]; }

        // ---- Arabic ----

        // For the letters U+0621 to U+064A: the first of their joined shapes, which follow each other as alone, end, start, middle. Letters with two shapes don't join to the next one.
        const string Shapes = "\uFE80\uFE81\uFE83\uFE85\uFE87\uFE89\uFE8D\uFE8F\uFE93\uFE95\uFE99\uFE9D\uFEA1\uFEA5\uFEA9\uFEAB\uFEAD\uFEAF\uFEB1\uFEB5\uFEB9\uFEBD\uFEC1\uFEC5\uFEC9\uFECD\0\0\0\0\0\0\uFED1\uFED5\uFED9\uFEDD\uFEE1\uFEE5\uFEE9\uFEED\uFEEF\uFEF1";
        const string JoinsBefore = "\u0622\u0623\u0624\u0625\u0627\u0629\u062F\u0630\u0631\u0632\u0648\u0649", Alefs = "\u0622\u0623\u0625\u0627";
        const char Lam = '\u0644', Stretch = '\u0640';

        static bool Letter(char c) => c >= '\u0621' && c <= '\u064A' && (c == Stretch || Shapes[c - '\u0621'] != 0);
        static bool ToNext(char c) => Letter(c) && c != '\u0621' && JoinsBefore.IndexOf(c) < 0;
        static bool ToLast(char c) => Letter(c) && c != '\u0621';
        static bool Vowel(char c) => c >= '\u064B' && c <= '\u0652';

        static string Join(string s)
        {
            bool any = false; foreach (char c in s) if (c >= '\u0621' && c <= '\u0652') { any = true; break; } if (!any) return s;
            var plain = new StringBuilder(); foreach (char c in s) if (!Vowel(c)) plain.Append(c); s = plain.ToString(); var made = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i]; if (!Letter(c) || c == Stretch) { made.Append(c); continue; }
                bool last = i > 0 && ToNext(s[i - 1]) && ToLast(c); int alef = c == Lam && i + 1 < s.Length ? Alefs.IndexOf(s[i + 1]) : -1;
                if (alef >= 0) { made.Append((char)('\uFEF5' + alef * 2 + (last ? 1 : 0))); i++; continue; }   // these two are always written as one
                bool next = i + 1 < s.Length && ToNext(c) && ToLast(s[i + 1]); made.Append((char)(Shapes[c - '\u0621'] + (last ? 1 : 0) + (next ? 2 : 0)));
            }
            return made.ToString();
        }
    }
}
