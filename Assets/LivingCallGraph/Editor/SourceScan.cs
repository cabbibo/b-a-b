using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace LivingCallGraph
{
    /// <summary>
    /// Rough C# source scan: finds method declarations and how many lines their bodies span.
    /// Not a parser - comments/strings are blanked, then braces are matched. Good enough for sizing nodes.
    /// Result key is "InnermostType.Method" (constructors use the type name as the method).
    /// </summary>
    public static class SourceScan
    {
        public struct Span { public int lines, line; }

        static readonly Regex TypeRx = new Regex(@"\b(?:class|struct|interface|record)\s+([A-Za-z_]\w*)", RegexOptions.Compiled);
        static readonly Regex MethodRx = new Regex(@"(?<=[\w>\]\)\?\*]\s+)([A-Za-z_]\w*)\s*(?:<[\w\s,<>\[\]\.\?]*>)?\s*\(", RegexOptions.Compiled);

        static readonly HashSet<string> NotDecl = new HashSet<string>
        {
            "return","new","else","await","yield","throw","ref","out","in","is","as","case","goto","using","lock","when",
            "not","and","or","operator","typeof","nameof","sizeof","default","if","for","foreach","while","switch","catch",
            "fixed","checked","unchecked","stackalloc","base","this","do","var","get","set","add","remove","where","from","select"
        };

        public static Dictionary<string, Span> Scan(string path)
        {
            var result = new Dictionary<string, Span>();
            string src;
            try { src = File.ReadAllText(path); } catch { return result; }
            string s = StripNonCode(src);
            int len = s.Length;

            // matching brackets in one pass
            var match = new int[len];
            var stack = new Stack<int>();
            for (int i = 0; i < len; i++)
            {
                match[i] = -1;
                char c = s[i];
                if (c == '{' || c == '(') stack.Push(i);
                else if ((c == '}' || c == ')') && stack.Count > 0) { int o = stack.Pop(); match[o] = i; match[i] = o; }
            }

            var lineStarts = new List<int> { 0 };
            for (int i = 0; i < len; i++) if (s[i] == '\n') lineStarts.Add(i + 1);
            int LineOf(int idx)
            {
                int lo = 0, hi = lineStarts.Count - 1;
                while (lo < hi) { int mid = (lo + hi + 1) >> 1; if (lineStarts[mid] <= idx) lo = mid; else hi = mid - 1; }
                return lo + 1;
            }

            // type bodies
            var types = new List<(string name, int open, int close)>();
            foreach (Match m in TypeRx.Matches(s))
            {
                int k = m.Index + m.Length;
                while (k < len && s[k] != '{' && s[k] != ';') k++;
                if (k < len && s[k] == '{' && match[k] > k) types.Add((m.Groups[1].Value, k, match[k]));
            }
            string OwnerType(int idx)
            {
                string best = null;
                int bestSize = int.MaxValue;
                foreach (var t in types)
                    if (idx > t.open && idx < t.close && t.close - t.open < bestSize) { best = t.name; bestSize = t.close - t.open; }
                return best;
            }

            int skipUntil = -1; // inside a method body already counted (local functions fold into their owner)
            foreach (Match m in MethodRx.Matches(s))
            {
                if (m.Index < skipUntil) continue;
                string name = m.Groups[1].Value;
                if (NotDecl.Contains(name) || NotDecl.Contains(PrevWord(s, m.Index))) continue;

                int open = m.Index + m.Length - 1;
                if (open >= len || s[open] != '(' || match[open] < 0) continue;
                int end = BodyEnd(s, match, match[open] + 1);
                if (end < 0) continue;

                string owner = OwnerType(m.Index);
                if (owner == null) continue;
                int first = LineOf(m.Index);
                int lines = LineOf(end) - first + 1;
                string key = owner + "." + name;
                if (result.TryGetValue(key, out var prev)) { prev.lines += lines; prev.line = System.Math.Min(prev.line, first); result[key] = prev; }
                else result[key] = new Span { lines = lines, line = first };
                skipUntil = end;
            }
            return result;
        }

        static string PrevWord(string s, int idx)
        {
            int k = idx - 1;
            while (k >= 0 && char.IsWhiteSpace(s[k])) k--;
            int e = k;
            while (k >= 0 && (char.IsLetterOrDigit(s[k]) || s[k] == '_')) k--;
            return e > k ? s.Substring(k + 1, e - k) : "";
        }

        // after a parameter list: '{' body, '=>' expression, ';' no body. Constraints / ctor initializers are skipped.
        static int BodyEnd(string s, int[] match, int k)
        {
            int limit = System.Math.Min(s.Length, k + 600);
            while (k < limit)
            {
                char c = s[k];
                if (char.IsWhiteSpace(c) || char.IsLetterOrDigit(c) || c == '_' || c == ':' || c == ',' || c == '<' || c == '>' && (k == 0 || s[k - 1] != '=')) { k++; continue; }
                if (c == '(') { if (match[k] < 0) return -1; k = match[k] + 1; continue; }
                if (c == '{') return match[k];
                if (c == '=' && k + 1 < s.Length && s[k + 1] == '>')
                {
                    for (k += 2; k < s.Length; k++)
                    {
                        if ((s[k] == '{' || s[k] == '(') && match[k] > k) k = match[k];
                        else if (s[k] == ';') return k;
                        else if (s[k] == '}') return -1;
                    }
                    return -1;
                }
                return -1; // ';' (abstract/interface) or not a declaration at all
            }
            return -1;
        }

        static bool AtLineStart(string s, int i)
        {
            for (int k = i - 1; k >= 0 && s[k] != '\n'; k--) if (!char.IsWhiteSpace(s[k])) return false;
            return true;
        }

        // blanks comments, strings, chars and #directives (keeps newlines) so braces can be matched
        static string StripNonCode(string src)
        {
            var o = src.ToCharArray();
            int n = src.Length;
            void Blank(int a, int b) { for (int x = a; x < b && x < n; x++) if (o[x] != '\n') o[x] = ' '; }
            int i = 0;
            while (i < n)
            {
                char c = src[i];
                char d = i + 1 < n ? src[i + 1] : '\0';
                if ((c == '/' && d == '/') || (c == '#' && AtLineStart(src, i)))
                {
                    int e = src.IndexOf('\n', i); if (e < 0) e = n;
                    Blank(i, e); i = e;
                }
                else if (c == '/' && d == '*')
                {
                    int e = src.IndexOf("*/", i + 2); e = e < 0 ? n : e + 2;
                    Blank(i, e); i = e;
                }
                else if (c == '"' && d == '"' && i + 2 < n && src[i + 2] == '"')
                {
                    int e = src.IndexOf("\"\"\"", i + 3); e = e < 0 ? n : e + 3;
                    Blank(i, e); i = e;
                }
                else if (c == '"' || ((c == '@' || c == '$') && (d == '"' || (d == '@' || d == '$') && i + 2 < n && src[i + 2] == '"')))
                {
                    int start = i;
                    bool verbatim = false;
                    while (src[i] != '"') { if (src[i] == '@') verbatim = true; i++; }
                    i++;
                    while (i < n)
                    {
                        if (verbatim) { if (src[i] == '"') { if (i + 1 < n && src[i + 1] == '"') { i += 2; continue; } i++; break; } }
                        else
                        {
                            if (src[i] == '\\') { i += 2; continue; }
                            if (src[i] == '"') { i++; break; }
                            if (src[i] == '\n') break;
                        }
                        i++;
                    }
                    Blank(start, i);
                }
                else if (c == '\'')
                {
                    int start = i++;
                    while (i < n && src[i] != '\'' && src[i] != '\n') i += src[i] == '\\' ? 2 : 1;
                    i++;
                    Blank(start, i);
                }
                else i++;
            }
            return new string(o);
        }
    }
}
