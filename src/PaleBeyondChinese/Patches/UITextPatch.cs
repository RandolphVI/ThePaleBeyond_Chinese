using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace PaleBeyondChinese
{
    /// <summary>
    /// Active text scanner that replaces UI text by scanning all TMP_Text components.
    /// This approach works even when text is loaded from prefabs (bypasses setter).
    /// </summary>
    public static class UITextScanner
    {
        // Track original text for each component (to support language switching)
        private static Dictionary<int, string> _originalTexts = new Dictionary<int, string>();
        // Track components whose text gets overwritten by game code (need per-frame enforcement)
        private static Dictionary<int, (TMP_Text comp, string zhText)> _enforcedTexts
            = new Dictionary<int, (TMP_Text, string)>();
        private static bool _initialized;
        private static float _lastScanTime;
        private static float _scanInterval = 1.0f;

        public static void Initialize()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            _initialized = true;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Plugin.Log.LogInfo($"[UIScanner] Scene loaded: {scene.name}");
            // Scan after a short delay to let everything initialize
            ScanAndTranslateAll();
        }

        public static void OnUpdate()
        {
            if (!_initialized) return;

            // Per-frame: enforce translations on components that game keeps overwriting
            if (Plugin.IsChineseActive)
            {
                foreach (var kvp in _enforcedTexts)
                {
                    var (comp, zhText) = kvp.Value;
                    if (comp != null && comp.text != zhText)
                    {
                        comp.text = zhText;
                    }
                }
            }

            // Periodic full scan to catch new components
            if (Time.time - _lastScanTime > _scanInterval)
            {
                _lastScanTime = Time.time;
                ScanAndTranslateAll();
            }
        }

        private static bool _dumpedOnce;

        public static void ScanAndTranslateAll()
        {
            // Ensure fallback fonts are injected
            FontManager.InjectFallbackFonts();

            var allText = Resources.FindObjectsOfTypeAll<TMP_Text>();
            int translated = 0;

            // One-time dump of actual UI text (skip Ink commands)
            if (!_dumpedOnce && allText.Length > 5)
            {
                _dumpedOnce = true;
                Plugin.Log.LogInfo($"[UIScanner] Found {allText.Length} TMP_Text components total");
                int logged = 0;
                foreach (var t in allText)
                {
                    if (t == null) continue;
                    string txt = t.text;
                    if (string.IsNullOrEmpty(txt) || txt.Trim().Length < 2) continue;
                    // Skip Ink command strings
                    if (txt.StartsWith("#") || txt.StartsWith("£")) continue;
                    // Skip very long strings (credits etc)
                    if (txt.Length > 200) continue;
                    if (logged >= 60) break;
                    logged++;
                    string preview = txt.Replace("\n", "\\n").Replace("\r", "");
                    if (preview.Length > 80) preview = preview.Substring(0, 80) + "...";
                    string matchResult = TranslationEngine.TranslateUIText(txt) != txt ? "YES" : "NO";
                    string goName = t.gameObject != null ? t.gameObject.name : "?";
                    Plugin.Log.LogInfo($"[UIScanner] [{matchResult}] ({goName}) \"{preview}\"");
                }
            }

            foreach (var tmp in allText)
            {
                if (tmp == null) continue;

                int id = tmp.GetInstanceID();
                string currentText = tmp.text;

                if (string.IsNullOrEmpty(currentText) || currentText.Trim().Length == 0)
                    continue;

                // Store original text if we haven't seen this component before
                if (!_originalTexts.ContainsKey(id))
                {
                    _originalTexts[id] = currentText;
                }

                if (Plugin.IsChineseActive)
                {
                    // Get the original English text to translate from
                    string originalText = _originalTexts[id];
                    string translatedText = TranslationEngine.TranslateUIText(originalText);

                    if (translatedText != originalText)
                    {
                        if (tmp.text != translatedText)
                        {
                            string goName = tmp.gameObject != null ? tmp.gameObject.name : "?";
                            if (translated < 15)
                            {
                                string enPrev = originalText.Length > 30 ? originalText.Substring(0, 30) + "..." : originalText;
                                string zhPrev = translatedText.Length > 30 ? translatedText.Substring(0, 30) + "..." : translatedText;
                                Plugin.Log.LogInfo($"[UIScanner] OK ({goName}): \"{enPrev}\" -> \"{zhPrev}\"");
                            }
                            tmp.text = translatedText;
                            translated++;
                        }
                        // Add to enforcement list (game may overwrite)
                        if (!_enforcedTexts.ContainsKey(id))
                        {
                            _enforcedTexts[id] = (tmp, translatedText);
                        }
                    }
                }
                else
                {
                    // Restore original text
                    if (_originalTexts.TryGetValue(id, out string original))
                    {
                        if (tmp.text != original)
                        {
                            tmp.text = original;
                        }
                    }
                }
            }

            if (translated > 0)
            {
                Plugin.Log.LogInfo($"[UIScanner] Translated {translated} UI text components");
            }
        }

        public static void OnLanguageToggle()
        {
            _lastScanTime = 0; // Force immediate rescan
            ScanAndTranslateAll();
        }
    }
}
