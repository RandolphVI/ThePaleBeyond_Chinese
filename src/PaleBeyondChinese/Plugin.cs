using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using PaleBeyondChinese.Hooks;

namespace PaleBeyondChinese
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.mod.palebeyondchinese";
        public const string PluginName = "Pale Beyond Chinese";
        public const string PluginVersion = "1.2";

        public static Plugin Instance { get; private set; }
        public static ManualLogSource Log { get; private set; }
        public static ConfigEntry<bool> EnableChinese;
        public static bool IsChineseActive;

        private Harmony _harmony;
        private bool _fontInjected;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            EnableChinese = Config.Bind("General", "EnableChinese", true,
                "Enable Simplified Chinese translation / 启用简体中文翻译");
            IsChineseActive = EnableChinese.Value;

            string pluginDir = Path.GetDirectoryName(Info.Location);

            // 加载单一 SoT 字典
            try
            {
                string jsonPath = Path.Combine(pluginDir, "translations.json");
                int count = TranslationManager.Load(jsonPath);
                Log.LogInfo($"Loaded {count} translations from translations.json");
            }
            catch (Exception ex)
            {
                Log.LogError($"Failed to load translations.json: {ex.Message}");
                return;
            }

            // 字体（不变）
            try { FontManager.Initialize(pluginDir); }
            catch (Exception ex) { Log.LogWarning($"Font init failed: {ex.Message}"); }

            // 只在 TMP 显示层挂 hook（绝不碰 Ink 层）
            _harmony = new Harmony(PluginGUID);
            try { _harmony.PatchAll(typeof(TMPHooks.TMP_SetText_Patch)); Log.LogInfo("Patched TMP_Text.text setter"); }
            catch (Exception ex) { Log.LogError($"TMP_SetText_Patch failed: {ex.Message}"); }

            try { _harmony.PatchAll(typeof(TMPHooks.TMP_SetTextMethod_Patch)); Log.LogInfo("Patched SetText(string)"); }
            catch (Exception ex) { Log.LogError($"TMP_SetTextMethod_Patch failed: {ex.Message}"); }

            // 静态 UI 兜底扫描
            UITextScanner.Initialize();

            Log.LogInfo($"{PluginName} v{PluginVersion} loaded! Chinese: {IsChineseActive}");
        }

        private void Update()
        {
            if (!_fontInjected && Time.timeSinceLevelLoad > 2f)
            {
                _fontInjected = true;
                FontManager.InjectFallbackFonts();
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame)
            {
                IsChineseActive = !IsChineseActive;
                EnableChinese.Value = IsChineseActive;
                Log.LogInfo($"Language toggled: {(IsChineseActive ? "Chinese" : "English")}");
                UITextScanner.OnLanguageToggle();
            }

            UITextScanner.OnUpdate();
        }

        private void OnDestroy() => _harmony?.UnpatchSelf();
    }
}
