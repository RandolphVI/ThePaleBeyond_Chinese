// mod_src/PaleBeyondChinese/TranslationManager.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace PaleBeyondChinese
{
    /// <summary>
    /// 纯字符串翻译匹配引擎（无 Unity 依赖，可单元测试）。
    /// 自带最小 JSON 解析，加载 { "_meta": {...}, "texts": { "en": "zh", ... } }。
    /// </summary>
    public static class TranslationManager
    {
        private const string NOPARSE_PREFIX = "<noparse></noparse>";

        private static readonly Dictionary<string, string> _dict = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> _dictLower = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> _cache = new Dictionary<string, string>(StringComparer.Ordinal);

        private static readonly Regex _rxLeadTags = new Regex(@"^(?:<[^/][^>]*>)+", RegexOptions.Compiled);
        private static readonly Regex _rxTrailTags = new Regex(@"(?:</[^>]*>)+$", RegexOptions.Compiled);
        private static readonly Regex _rxChoiceNum = new Regex(@"^\d+\.\s+", RegexOptions.Compiled);

        public static bool CollectionEnabled { get; private set; }
        public static int Count => _dict.Count;

        public static int Load(string jsonPath)
        {
            _dict.Clear();
            _dictLower.Clear();
            _cache.Clear();
            var raw = File.ReadAllText(jsonPath, Encoding.UTF8);
            ParseTexts(raw);
            foreach (var kv in _dict)
                _dictLower[kv.Key.ToLowerInvariant()] = kv.Value;
            CollectionEnabled = ParseMetaBool(raw, "collect_untranslated", false);
            return _dict.Count;
        }

        public static bool TryGet(string english, out string chinese)
        {
            if (string.IsNullOrEmpty(english)) { chinese = null; return false; }
            if (_dict.TryGetValue(english, out chinese)) return true;
            var trimmed = english.Trim();
            if (trimmed != english && _dict.TryGetValue(trimmed, out chinese)) return true;
            if (trimmed.Length >= 2 && trimmed[0] == '[' && trimmed[trimmed.Length - 1] == ']')
            {
                var inner = trimmed.Substring(1, trimmed.Length - 2);
                if (_dict.TryGetValue(inner, out chinese)) { chinese = "[" + chinese + "]"; return true; }
            }
            if (_dictLower.TryGetValue(trimmed.ToLowerInvariant(), out chinese)) return true;
            chinese = null; return false;
        }

        public static bool TryGetRichText(string text, out string result)
        {
            result = null;
            if (string.IsNullOrEmpty(text)) return false;
            var lead = _rxLeadTags.Match(text);
            var trail = _rxTrailTags.Match(text);
            int start = lead.Success ? lead.Length : 0;
            int end = trail.Success ? trail.Index : text.Length;
            if (!(lead.Success || trail.Success) || end <= start) return false;
            var inner = text.Substring(start, end - start);
            if (inner == text) return false;
            if (TryGet(inner, out var zh))
            {
                result = text.Substring(0, start) + zh + text.Substring(end);
                return true;
            }
            var num = _rxChoiceNum.Match(inner);
            if (num.Success && TryGet(inner.Substring(num.Length), out var zhRest))
            {
                result = text.Substring(0, start) + num.Value + zhRest + text.Substring(end);
                return true;
            }
            return false;
        }

        /// <summary>一站式：剥 noparse → TryGet → TryGetRichText，命中返回中文，否则原样。热路径带缓存。</summary>
        public static string TranslateOrSelf(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (_cache.TryGetValue(text, out var cached)) return cached;
            bool hadNoparse = text.StartsWith(NOPARSE_PREFIX);
            var lookup = hadNoparse ? text.Substring(NOPARSE_PREFIX.Length) : text;
            string result;
            if (TryGet(lookup, out var zh))
                result = hadNoparse ? NOPARSE_PREFIX + zh : zh;
            else if (TryGetRichText(lookup, out var rich))
                result = hadNoparse ? NOPARSE_PREFIX + rich : rich;
            else
                result = text;
            if (_cache.Count >= 20000) _cache.Clear();
            _cache[text] = result;
            return result;
        }

        // ── 最小 JSON 解析 ────────────────────────────────
        private static void ParseTexts(string json)
        {
            int idx = json.IndexOf("\"texts\"", StringComparison.Ordinal);
            if (idx < 0) return;
            int brace = json.IndexOf('{', idx + 7);
            if (brace < 0) return;
            int pos = brace + 1;
            while (pos < json.Length)
            {
                pos = SkipWs(json, pos);
                if (pos >= json.Length || json[pos] == '}') break;
                if (json[pos] == ',') { pos++; continue; }
                if (json[pos] != '"') { pos++; continue; }
                string key = ParseStr(json, ref pos);
                pos = SkipWs(json, pos);
                if (pos >= json.Length || json[pos] != ':') break;
                pos++; pos = SkipWs(json, pos);
                if (pos >= json.Length || json[pos] != '"') { pos++; continue; }
                string val = ParseStr(json, ref pos);
                if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val) && key != val)
                    _dict[key] = val;
            }
        }

        private static int SkipWs(string s, int p) { while (p < s.Length && char.IsWhiteSpace(s[p])) p++; return p; }

        private static string ParseStr(string s, ref int pos)
        {
            if (pos >= s.Length || s[pos] != '"') return "";
            pos++;
            var sb = new StringBuilder();
            while (pos < s.Length)
            {
                char c = s[pos];
                if (c == '\\' && pos + 1 < s.Length)
                {
                    pos++;
                    char e = s[pos];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (pos + 4 < s.Length)
                            {
                                var hex = s.Substring(pos + 1, 4);
                                if (ushort.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out ushort code))
                                { sb.Append((char)code); pos += 4; }
                            }
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else if (c == '"') { pos++; return sb.ToString(); }
                else sb.Append(c);
                pos++;
            }
            return sb.ToString();
        }

        private static bool ParseMetaBool(string json, string key, bool def)
        {
            int m = json.IndexOf("\"_meta\"", StringComparison.Ordinal);
            if (m < 0) return def;
            int k = json.IndexOf("\"" + key + "\"", m, StringComparison.Ordinal);
            if (k < 0) return def;
            int colon = json.IndexOf(':', k);
            if (colon < 0) return def;
            var after = json.Substring(colon + 1).TrimStart();
            if (after.StartsWith("true", StringComparison.OrdinalIgnoreCase)) return true;
            if (after.StartsWith("false", StringComparison.OrdinalIgnoreCase)) return false;
            return def;
        }
    }
}
