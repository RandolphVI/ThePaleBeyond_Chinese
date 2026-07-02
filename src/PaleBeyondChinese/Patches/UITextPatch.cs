using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using PaleBeyondChinese.Hooks;

namespace PaleBeyondChinese
{
    /// <summary>
    /// 静态 UI 兜底扫描：周期扫描所有 TMP_Text，翻译经 setter hook 漏掉的
    /// （如 prefab 反序列化直写字段）。动态文本（对话/选项）由 TMPHooks 在源头处理，
    /// 本扫描不再做每帧强制回写（避免与逐行对话打架）。
    /// </summary>
    public static class UITextScanner
    {
        private static readonly Dictionary<int, string> _originalTexts = new Dictionary<int, string>();
        private static bool _initialized;
        private static float _lastScanTime;
        private const float ScanInterval = 1.0f;

        public static void Initialize()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            _initialized = true;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Plugin.Log.LogInfo($"[UIScanner] Scene loaded: {scene.name}");
            // 清理两份注册表，消除跨场景实例 ID 复用带来的陈旧原文
            _originalTexts.Clear();
            TMPHooks.OriginalEnglish.Clear();
            // 新场景可能有新字体资源，在此注入一次
            FontManager.InjectFallbackFonts();
            ScanAndTranslateAll();
        }

        public static void OnUpdate()
        {
            if (!_initialized) return;
            if (Time.time - _lastScanTime > ScanInterval)
            {
                _lastScanTime = Time.time;
                ScanAndTranslateAll();
            }
        }

        /// <summary>返回文本是否含有 CJK 统一汉字（U+4E00–U+9FFF）。</summary>
        private static bool ContainsCJK(string text)
        {
            foreach (char c in text)
                if (c >= '一' && c <= '鿿') return true;
            return false;
        }

        public static void ScanAndTranslateAll()
        {
            // 字体注入已移至 OnSceneLoaded，此处不再每秒重复调用

            var allText = Resources.FindObjectsOfTypeAll<TMP_Text>();
            foreach (var tmp in allText)
            {
                if (tmp == null) continue;
                int id = tmp.GetInstanceID();
                string current = tmp.text;
                if (string.IsNullOrEmpty(current) || current.Trim().Length == 0) continue;

                // 确定"英文原文"的单一来源：
                //   1. TMPHooks 注册表（setter hook 翻译前已捕获）最可信
                //   2. 本扫描之前已存的 _originalTexts
                //   3. 当前文本不含 CJK 时，首次记录为原文
                //   4. 当前文本已含 CJK 且无任何来源 → 跳过（不可靠）
                string original;
                if (TMPHooks.OriginalEnglish.TryGetValue(id, out string hookedOriginal))
                {
                    original = hookedOriginal;
                }
                else if (_originalTexts.TryGetValue(id, out string storedOriginal))
                {
                    original = storedOriginal;
                }
                else if (!ContainsCJK(current))
                {
                    _originalTexts[id] = current;
                    original = current;
                }
                else
                {
                    // 当前已是中文且无已知英文原文，无法安全处理，跳过
                    continue;
                }

                if (Plugin.IsChineseActive)
                {
                    string translated = TranslationManager.TranslateOrSelf(original);
                    if (translated != original && tmp.text != translated)
                        tmp.text = translated;
                }
                else
                {
                    if (tmp.text != original)
                        tmp.text = original;
                }
            }
        }

        public static void OnLanguageToggle()
        {
            _lastScanTime = 0;
            ScanAndTranslateAll();
        }
    }
}
