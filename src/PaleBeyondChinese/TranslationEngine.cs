using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PaleBeyondChinese
{
    /// <summary>
    /// Core translation engine. Handles EN->ZH-CN text lookup with exact match
    /// and template-based matching for interpolated Ink text.
    /// </summary>
    public static class TranslationEngine
    {
        // Main translation dictionaries
        private static Dictionary<string, string> _inkTranslations = new Dictionary<string, string>();
        private static Dictionary<string, string> _uiTranslations = new Dictionary<string, string>();
        private static Dictionary<string, string> _templateTranslations = new Dictionary<string, string>();

        // Compiled regex patterns for template matching
        private static List<(Regex pattern, string template, string translation)> _templatePatterns
            = new List<(Regex, string, string)>();

        // Cache for resolved translations (to avoid repeated regex matching)
        private static Dictionary<string, string> _resolvedCache = new Dictionary<string, string>();
        private static int _cacheMaxSize = 10000;

        // Unmatched text log (for debugging)
        private static HashSet<string> _unmatchedLog = new HashSet<string>();
        private static string _logPath;

        public static int InkTranslationCount => _inkTranslations.Count;
        public static int UITranslationCount => _uiTranslations.Count;

        public static void Initialize(string pluginDir)
        {
            string translationsDir = Path.Combine(pluginDir, "translations");
            _logPath = Path.Combine(pluginDir, "unmatched.log");

            // Load Ink translations
            string inkPath = Path.Combine(translationsDir, "ink_strings_zhcn.json");
            if (File.Exists(inkPath))
            {
                string json = File.ReadAllText(inkPath, Encoding.UTF8);
                _inkTranslations = ParseJsonDictionary(json);
                Plugin.Log.LogInfo($"Loaded {_inkTranslations.Count} Ink translations");
            }
            else
            {
                Plugin.Log.LogWarning($"Ink translations not found: {inkPath}");
            }

            // Load UI translations
            string uiPath = Path.Combine(translationsDir, "ui_strings_zhcn.json");
            if (File.Exists(uiPath))
            {
                string json = File.ReadAllText(uiPath, Encoding.UTF8);
                _uiTranslations = ParseJsonDictionary(json);
                Plugin.Log.LogInfo($"Loaded {_uiTranslations.Count} UI translations");
            }

            // Load template translations
            string templatePath = Path.Combine(translationsDir, "ink_templates_zhcn.json");
            if (File.Exists(templatePath))
            {
                string json = File.ReadAllText(templatePath, Encoding.UTF8);
                _templateTranslations = ParseJsonDictionary(json);
                BuildTemplatePatterns();
                Plugin.Log.LogInfo($"Loaded {_templateTranslations.Count} template translations");
            }
        }

        private static void BuildTemplatePatterns()
        {
            foreach (var kvp in _templateTranslations)
            {
                try
                {
                    // Template key uses {VAR_NAME} as placeholders
                    // Convert to regex pattern with named capture groups
                    string pattern = Regex.Escape(kvp.Key);
                    pattern = Regex.Replace(pattern, @"\\\{[^}]+\\\}", "(.+?)");
                    pattern = "^" + pattern + "$";

                    var regex = new Regex(pattern, RegexOptions.Compiled | RegexOptions.Singleline);
                    _templatePatterns.Add((regex, kvp.Key, kvp.Value));
                }
                catch (Exception)
                {
                    // Skip invalid patterns
                }
            }
        }

        /// <summary>
        /// Translate Ink story output text (from Story.currentText).
        /// The output may contain multiple lines including Inkstruction commands.
        /// </summary>
        public static string TranslateInkOutput(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            // Split into lines - Ink currentText may contain multiple lines
            string[] lines = text.Split('\n');
            StringBuilder result = new StringBuilder();

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                string trimmed = line.Trim();

                if (string.IsNullOrEmpty(trimmed))
                {
                    result.Append(line);
                }
                else if (IsInkstruction(trimmed))
                {
                    // Don't translate Inkstruction commands
                    result.Append(line);
                }
                else
                {
                    // Try to translate the line
                    string translated = TranslateText(trimmed);
                    result.Append(translated);
                }

                if (i < lines.Length - 1)
                    result.Append('\n');
            }

            return result.ToString();
        }

        /// <summary>
        /// Translate a single text string.
        /// </summary>
        public static string TranslateText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            string trimmed = text.Trim();
            if (string.IsNullOrEmpty(trimmed)) return text;

            // Check resolved cache first
            if (_resolvedCache.TryGetValue(trimmed, out string cached))
                return cached;

            // 1. Exact match in Ink translations
            if (_inkTranslations.TryGetValue(trimmed, out string translation))
            {
                CacheResult(trimmed, translation);
                return translation;
            }

            // 2. Try template matching for interpolated text
            string templateResult = TryTemplateMatch(trimmed);
            if (templateResult != null)
            {
                CacheResult(trimmed, templateResult);
                return templateResult;
            }

            // 3. Fallback: return original text
            LogUnmatched(trimmed);
            return text;
        }

        /// <summary>
        /// Translate choice text (from Choice.text).
        /// </summary>
        public static string TranslateChoiceText(string text)
        {
            return TranslateText(text);
        }

        /// <summary>
        /// Try to translate UI text. Supports exact match, trimmed match,
        /// and case-insensitive match for dynamically generated UI text.
        /// </summary>
        public static string TranslateUIText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            string trimmed = text.Trim();

            // Exact match
            if (_uiTranslations.TryGetValue(trimmed, out string translation))
                return translation;

            // Case-insensitive match (for "CONTINUE" matching "Continue" etc)
            foreach (var kvp in _uiTranslations)
            {
                if (string.Equals(kvp.Key, trimmed, System.StringComparison.OrdinalIgnoreCase))
                    return kvp.Value;
            }

            // Also check Ink translations (some UI text might come from Ink)
            if (_inkTranslations.TryGetValue(trimmed, out translation))
                return translation;

            return text;
        }

        private static string TryTemplateMatch(string text)
        {
            foreach (var (pattern, template, translation) in _templatePatterns)
            {
                Match match = pattern.Match(text);
                if (match.Success)
                {
                    // Replace placeholders in translation with captured values
                    string result = translation;
                    for (int i = 1; i < match.Groups.Count; i++)
                    {
                        // Replace {i} placeholder or the i-th {VAR_NAME} in order
                        string placeholder = $"{{{i - 1}}}";
                        result = result.Replace(placeholder, match.Groups[i].Value);

                        // Also try replacing {VAR_NAME} patterns
                        var varMatch = Regex.Match(template, @"\{([^}]+)\}");
                        int varIdx = 0;
                        while (varMatch.Success)
                        {
                            if (varIdx == i - 1)
                            {
                                result = result.Replace($"{{{varMatch.Groups[1].Value}}}", match.Groups[i].Value);
                                break;
                            }
                            varIdx++;
                            varMatch = varMatch.NextMatch();
                        }
                    }
                    return result;
                }
            }
            return null;
        }

        private static bool IsInkstruction(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;

            // Inkstructions are CamelCase with underscores, no spaces typically
            // Examples: SwitchEmoteSet_Nutlee_Default, ChangeCamera_Default
            if (text.Contains("_") && !text.Contains(" ") && text.Length > 3 && char.IsUpper(text[0]))
                return true;

            // Single CamelCase word commands like ShowCard, HideMap
            if (!text.Contains(" ") && !text.Contains("_") && text.Length > 4 && char.IsUpper(text[0]))
            {
                // Check it has at least one internal capital (CamelCase)
                for (int i = 1; i < text.Length; i++)
                {
                    if (char.IsUpper(text[i]) && char.IsLower(text[i - 1]))
                        return true;
                }
            }

            return false;
        }

        private static void CacheResult(string key, string value)
        {
            if (_resolvedCache.Count >= _cacheMaxSize)
                _resolvedCache.Clear();
            _resolvedCache[key] = value;
        }

        private static void LogUnmatched(string text)
        {
            if (_unmatchedLog.Count < 5000 && !_unmatchedLog.Contains(text))
            {
                _unmatchedLog.Add(text);
                try
                {
                    File.AppendAllText(_logPath, text + "\n", Encoding.UTF8);
                }
                catch { }
            }
        }

        /// <summary>
        /// Simple JSON dictionary parser (avoids requiring Newtonsoft.Json).
        /// Parses {"key": "value", ...} format.
        /// </summary>
        private static Dictionary<string, string> ParseJsonDictionary(string json)
        {
            var dict = new Dictionary<string, string>();

            // Use Unity's JsonUtility? No, it doesn't handle dictionaries.
            // Manual parsing for simple {"key": "value"} format.
            int i = 0;
            while (i < json.Length && json[i] != '{') i++;
            i++; // skip {

            while (i < json.Length)
            {
                // Skip whitespace
                while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
                if (i >= json.Length || json[i] == '}') break;

                // Read key
                string key = ReadJsonString(json, ref i);
                if (key == null) break;

                // Skip : and whitespace
                while (i < json.Length && (json[i] == ':' || char.IsWhiteSpace(json[i]))) i++;

                // Read value
                string value = ReadJsonString(json, ref i);
                if (value == null) break;

                dict[key] = value;

                // Skip comma
                while (i < json.Length && (json[i] == ',' || char.IsWhiteSpace(json[i]))) i++;
            }

            return dict;
        }

        private static string ReadJsonString(string json, ref int i)
        {
            // Skip to opening quote
            while (i < json.Length && json[i] != '"') i++;
            if (i >= json.Length) return null;
            i++; // skip "

            var sb = new StringBuilder();
            while (i < json.Length && json[i] != '"')
            {
                if (json[i] == '\\' && i + 1 < json.Length)
                {
                    i++;
                    switch (json[i])
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 < json.Length)
                            {
                                string hex = json.Substring(i + 1, 4);
                                if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int code))
                                    sb.Append((char)code);
                                i += 4;
                            }
                            break;
                        default: sb.Append(json[i]); break;
                    }
                }
                else
                {
                    sb.Append(json[i]);
                }
                i++;
            }
            if (i < json.Length) i++; // skip closing "
            return sb.ToString();
        }
    }
}
