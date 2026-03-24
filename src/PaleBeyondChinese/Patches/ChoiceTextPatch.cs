using HarmonyLib;
using Ink.Runtime;

namespace PaleBeyondChinese
{
    /// <summary>
    /// Harmony patch for Ink.Runtime.Choice.text getter.
    /// Translates player choice text.
    /// </summary>
    [HarmonyPatch(typeof(Choice))]
    [HarmonyPatch("text", MethodType.Getter)]
    public static class ChoiceTextPatch
    {
        static void Postfix(ref string __result)
        {
            if (!Plugin.IsChineseActive) return;
            if (string.IsNullOrEmpty(__result)) return;

            try
            {
                __result = TranslationEngine.TranslateChoiceText(__result);
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogWarning($"ChoiceTextPatch error: {ex.Message}");
            }
        }
    }
}
