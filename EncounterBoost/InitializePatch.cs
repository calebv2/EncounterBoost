using Alta.Populations;
using HarmonyLib;

namespace EncounterBoost
{

[HarmonyPatch(typeof(GlobalPopulationDefinition), "Initialize")]
internal static class InitializePatch
{
	private static void Prefix(GlobalPopulationDefinition __instance)
	{
		Core.Apply(__instance);
	}
}
}
