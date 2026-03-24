using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace PaleBeyondChinese
{
    public static class FontManager
    {
        private static TMP_FontAsset _chineseFontAsset;
        private static bool _initialized;
        private static bool _injected;

        public static void Initialize(string pluginDir)
        {
            // Strategy: Use Font.GetPathsToOSFonts() to find actual font file paths,
            // then load one that supports CJK characters.

            string[] osFontPaths = Font.GetPathsToOSFonts();
            Plugin.Log.LogInfo($"OS font paths available: {osFontPaths.Length}");

            // Prioritize known CJK fonts
            string[] preferredNames = { "msyh", "simhei", "simsun", "noto", "sourcehansans" };
            string chosenPath = null;

            foreach (var pref in preferredNames)
            {
                chosenPath = osFontPaths.FirstOrDefault(p =>
                    Path.GetFileName(p).ToLower().Contains(pref));
                if (chosenPath != null) break;
            }

            // Also try bundled font file
            if (chosenPath == null)
            {
                string fontsDir = Path.Combine(pluginDir, "fonts");
                string[] bundled = { "msyh.ttc", "msyh.ttf", "NotoSansSC-Regular.otf" };
                foreach (var name in bundled)
                {
                    string path = Path.Combine(fontsDir, name);
                    if (File.Exists(path))
                    {
                        chosenPath = path;
                        break;
                    }
                }
            }

            if (chosenPath == null)
            {
                Plugin.Log.LogError("No CJK font path found!");
                return;
            }

            Plugin.Log.LogInfo($"Using font path: {chosenPath}");

            try
            {
                // Load font from file path
                Font font = new Font(chosenPath);

                if (font == null)
                {
                    Plugin.Log.LogError("Font constructor returned null");
                    return;
                }

                Plugin.Log.LogInfo($"Font loaded: {font.name}, dynamic={font.dynamic}");

                // Try creating TMP font asset with multiple approaches
                _chineseFontAsset = TryCreateFontAsset(font, 32, 4, 1024, 1024);

                if (_chineseFontAsset == null)
                {
                    Plugin.Log.LogWarning("First attempt failed, trying with smaller atlas...");
                    _chineseFontAsset = TryCreateFontAsset(font, 24, 2, 512, 512);
                }

                if (_chineseFontAsset == null)
                {
                    Plugin.Log.LogWarning("Second attempt failed, trying basic CreateFontAsset...");
                    _chineseFontAsset = TMP_FontAsset.CreateFontAsset(font);
                }

                if (_chineseFontAsset != null)
                {
                    _chineseFontAsset.name = "ChineseFallback-SDF";
                    _chineseFontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    _initialized = true;

                    // Test: try adding some Chinese characters
                    try
                    {
                        bool addResult = _chineseFontAsset.TryAddCharacters("新游戏设置退出");
                        Plugin.Log.LogInfo($"TMP font created OK! TryAddCharacters={addResult}, glyphs={_chineseFontAsset.glyphTable.Count}");
                    }
                    catch (System.Exception ex)
                    {
                        Plugin.Log.LogWarning($"TryAddCharacters failed: {ex.Message}");
                    }
                }
                else
                {
                    Plugin.Log.LogError("All CreateFontAsset attempts failed");
                }
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogError($"Font initialization error: {ex}");
            }
        }

        private static TMP_FontAsset TryCreateFontAsset(Font font, int size, int padding, int atlasW, int atlasH)
        {
            try
            {
                return TMP_FontAsset.CreateFontAsset(font, size, padding,
                    GlyphRenderMode.SDFAA, atlasW, atlasH);
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogWarning($"CreateFontAsset({size},{padding},{atlasW}x{atlasH}) failed: {ex.Message}");
                return null;
            }
        }

        private static int _lastInjectedCount;

        public static void InjectFallbackFonts()
        {
            if (!_initialized || _chineseFontAsset == null) return;

            var allFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            int injected = 0;

            foreach (var font in allFonts)
            {
                if (font == _chineseFontAsset) continue;
                if (font.fallbackFontAssetTable == null)
                    font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!font.fallbackFontAssetTable.Contains(_chineseFontAsset))
                {
                    font.fallbackFontAssetTable.Add(_chineseFontAsset);
                    injected++;
                }
            }

            if (injected > 0 && injected != _lastInjectedCount)
            {
                _lastInjectedCount += injected;
                Plugin.Log.LogInfo($"Injected CJK fallback into {injected} new TMP fonts (total: {_lastInjectedCount})");
            }
        }

        public static TMP_FontAsset GetChineseFontAsset() => _chineseFontAsset;
        public static bool IsInitialized => _initialized;
    }
}
