using System;
using Alta.Populations;
using HarmonyLib;
using MelonLoader;

namespace EncounterBoost
{
    [HarmonyPatch(typeof(GlobalPopulationDefinition), "CheckSpawned")]
    internal static class PhantomCheckPatch
    {
        private static void Prefix(GlobalPopulationDefinition __instance, out int __state)
        {
            __state = -1;
            try
            {
                __state = Core.PhantomCount(__instance);
            }
            catch (Exception exception)
            {
                MelonLogger.Warning("ENCOUNTERBOOST_DIAGNOSTIC_FAILED " + exception.Message);
            }
        }

        private static void Postfix(GlobalPopulationDefinition __instance, int __state)
        {
            try
            {
                Core.ReportPhantomCheck(__instance, __state);
            }
            catch (Exception exception)
            {
                MelonLogger.Warning("ENCOUNTERBOOST_DIAGNOSTIC_FAILED " + exception.Message);
            }
        }
    }
}
