using HarmonyLib;
using Ink.Runtime;

namespace PaleBeyondChinese
{
    /// <summary>
    /// Harmony patch for Ink.Runtime.Story.currentText getter.
    /// </summary>
    [HarmonyPatch(typeof(Story), "currentText", MethodType.Getter)]
    public static class InkTextPatch
    {
        private static int _logCount;

        static void Postfix(ref string __result)
        {
            if (string.IsNullOrEmpty(__result)) return;

            // Debug: log first 20 Ink text outputs
            if (_logCount < 20)
            {
                _logCount++;
                string preview = __result.Replace("\n", "\\n");
                if (preview.Length > 80) preview = preview.Substring(0, 80);
                Plugin.Log.LogInfo($"[InkText] GET: \"{preview}\"");
            }

            if (!Plugin.IsChineseActive) return;

            try
            {
                string original = __result;
                __result = TranslationEngine.TranslateInkOutput(__result);
                if (__result != original && _logCount <= 25)
                {
                    Plugin.Log.LogInfo($"[InkText] Translated OK");
                }
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogWarning($"InkTextPatch error: {ex.Message}");
            }
        }
    }
}
