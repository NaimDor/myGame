using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace RaccoonRush.Core
{
    /// <summary>
    /// Play data waiting to be sent. Nothing leaves it before the server has confirmed it, and it can be saved and loaded, so being offline or closing the game loses nothing.
    /// Each entry has its session and a number in it, so sending one twice does no harm.
    /// </summary>
    public sealed class Outbox
    {
        /// <summary>The oldest go first when a phone stays offline for long.</summary>
        public const int Most = 1500, Batch = 100;
        readonly List<string> _all = new List<string>(); int _sending; readonly string _session, _build; int _number;
        public int Waiting => _all.Count;
        public bool Sending => _sending > 0;

        public Outbox(Guid session, string build, string saved = "")
        { _session = session.ToString(); _build = build; _all.AddRange((saved ?? "").Split('\n').Where(l => l.Length > 2 && l[0] == '{' && l[l.Length - 1] == '}')); }

        /// <summary>time is in seconds since 1970 by the phone's clock.</summary>
        public void Add(string name, double time, Dictionary<string, object> data)
        {
            _all.Add(Json(new Dictionary<string, object> { ["s"] = _session, ["n"] = ++_number, ["t"] = Math.Round(time, 2), ["e"] = name, ["v"] = _build, ["d"] = data }));
            while (_all.Count > Most) { _all.RemoveAt(_sending); }   // never what is on its way
        }

        /// <summary>The next request, or null when there is nothing to send or one is still on its way.</summary>
        public string Take(Guid player, double time, bool test)
        {
            if (_sending > 0 || _all.Count == 0) return null; _sending = Math.Min(Batch, _all.Count);
            return "{\"p_player\":\"" + player + "\",\"p_now\":" + Json(Math.Round(time, 2)) + ",\"p_test\":" + Json(test) + ",\"p_events\":[" + string.Join(",", _all.Take(_sending)) + "]}";
        }

        /// <summary>How the request went. If the server didn't get it, it stays and goes again later.</summary>
        public void Done(bool arrived) { if (arrived) _all.RemoveRange(0, _sending); _sending = 0; }

        public void Clear() { _all.Clear(); _sending = 0; }
        public string Save() => string.Join("\n", _all);

        /// <summary>Text, numbers, yes or no, lists and dictionaries as JSON on one line.</summary>
        public static string Json(object o)
        {
            switch (o)
            {
                case null: return "null";
                case bool b: return b ? "true" : "false";
                case string s: return Quote(s);
                case float f: return float.IsNaN(f) || float.IsInfinity(f) ? "null" : Math.Round(f, 3).ToString(CultureInfo.InvariantCulture);
                case double d: return double.IsNaN(d) || double.IsInfinity(d) ? "null" : d.ToString("0.###", CultureInfo.InvariantCulture);
                case IDictionary<string, object> map: return "{" + string.Join(",", map.Select(k => Quote(k.Key) + ":" + Json(k.Value))) + "}";
                case IEnumerable list: return "[" + string.Join(",", list.Cast<object>().Select(Json)) + "]";
                case Enum e: return Quote(e.ToString());
                case IFormattable n: return n.ToString(null, CultureInfo.InvariantCulture);
                default: return Quote(o.ToString());
            }
        }

        static string Quote(string s)
        {
            var b = new StringBuilder("\""); foreach (char c in s) { if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < ' ' || c > '~') b.Append(c == 0 || char.IsSurrogate(c) ? "?" : "\\u" + ((int)c).ToString("x4")); else b.Append(c); }
            return b.Append('"').ToString();
        }
    }
}
