// mod_src/PaleBeyondChinese/Hooks/TMPHooks.cs
using HarmonyLib;
using TMPro;
using System.Collections.Generic;

namespace PaleBeyondChinese.Hooks
{
    /// <summary>
    /// 全局 TMP_Text 文本拦截（显示汇聚点）。文本到此时 Ink 指令早已被游戏解析消费，
    /// 翻译永不影响逻辑——这是 v1.2 修复卡死/立绘消失的核心。
    /// </summary>
    public static class TMPHooks
    {
        /// <summary>
        /// 共享原文注册表：实例 ID → 翻译前的英文原文。
        /// 由 UITextScanner 在 F9 恢复时读取，确保恢复目标是真正的英文。
        /// </summary>
        internal static readonly Dictionary<int, string> OriginalEnglish = new Dictionary<int, string>();

        internal static void TryTranslate(TMP_Text instance, ref string value)
        {
            if (!Plugin.IsChineseActive) return;
            if (string.IsNullOrEmpty(value)) return;
            string original = value;
            try
            {
                value = TranslationManager.TranslateOrSelf(value);
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogWarning($"TMPHooks error: {ex.Message}");
            }
            try
            {
                if (instance != null && value != original)
                    OriginalEnglish[instance.GetInstanceID()] = original;
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogWarning($"TMPHooks registry error: {ex.Message}");
            }
        }

        // text 属性 setter（打字机 maxVisibleCharacters 式 → 此处拿到整句）
        [HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.text), MethodType.Setter)]
        public static class TMP_SetText_Patch
        {
            public static void Prefix(TMP_Text __instance, ref string value) => TryTranslate(__instance, ref value);
        }

        // SetText(string) 重载
        [HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.SetText), new[] { typeof(string) })]
        public static class TMP_SetTextMethod_Patch
        {
            public static void Prefix(TMP_Text __instance, ref string sourceText) => TryTranslate(__instance, ref sourceText);
        }
    }
}
