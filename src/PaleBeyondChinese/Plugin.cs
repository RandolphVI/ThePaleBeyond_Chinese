using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PaleBeyondChinese
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.mod.palebeyondchinese";
        public const string PluginName = "Pale Beyond Chinese";
        public const string PluginVersion = "1.0.2";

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

            // Load translations
            string pluginDir = Path.GetDirectoryName(Info.Location);
            try
            {
                TranslationEngine.Initialize(pluginDir);
                Log.LogInfo($"Loaded {TranslationEngine.InkTranslationCount} Ink, {TranslationEngine.UITranslationCount} UI translations");
            }
            catch (Exception ex)
            {
                Log.LogError($"Failed to load translations: {ex.Message}");
                return;
            }

            // Load CJK font
            try
            {
                FontManager.Initialize(pluginDir);
            }
            catch (Exception ex)
            {
                Log.LogWarning($"Font init failed: {ex.Message}");
            }

            // Apply Harmony patches for Ink text interception
            _harmony = new Harmony(PluginGUID);
            PatchSafely(typeof(InkTextPatch), "Story.currentText");
            PatchSafely(typeof(ChoiceTextPatch), "Choice.text");

            // Initialize the UI text scanner (active scanning approach)
            UITextScanner.Initialize();

            Log.LogInfo($"{PluginName} v{PluginVersion} loaded! Chinese: {IsChineseActive}");
        }

        private void PatchSafely(Type patchType, string desc)
        {
            try
            {
                _harmony.PatchAll(patchType);
                Log.LogInfo($"Patched: {desc}");
            }
            catch (Exception ex)
            {
                Log.LogError($"Failed to patch {desc}: {ex.Message}");
            }
        }

        private void Update()
        {
            // Inject fonts once after game has fully loaded
            if (!_fontInjected && Time.timeSinceLevelLoad > 2f)
            {
                _fontInjected = true;
                FontManager.InjectFallbackFonts();
            }

            // F9 toggle
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame)
            {
                IsChineseActive = !IsChineseActive;
                EnableChinese.Value = IsChineseActive;
                Log.LogInfo($"Language toggled: {(IsChineseActive ? "Chinese" : "English")}");
                UITextScanner.OnLanguageToggle();
            }

            // Periodic UI text scan
            UITextScanner.OnUpdate();
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }
    }
}
