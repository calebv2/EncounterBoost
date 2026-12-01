using Alta.Populations;
using HarmonyLib;

namespace EncounterBoost
{

[HarmonyPatch(typeof(GlobalPopulationDefinition), "StartUp")]
internal static class StartupPatch
{
	private static void Prefix(GlobalPopulationDefinition __instance)
	{
		Core.Apply(__instance);
	}
}
}
