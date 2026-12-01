using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Alta.Populations;
using HarmonyLib;
using MelonLoader;
using MelonLoader.Preferences;
using MelonLoader.Utils;
using UnityEngine;

namespace EncounterBoost
{

public sealed class Core : MelonMod
{
	private sealed class Original
	{
		public int Cap;

		public AnimationCurve Curve;
	}

	internal static MelonPreferences_Entry<bool> Enabled;

	internal static MelonPreferences_Entry<float> Flowers;

	internal static MelonPreferences_Entry<float> Ghosts;

	internal static readonly FieldInfo Cap = AccessTools.Field(typeof(GlobalPopulationDefinition), "maxSpawned");

	internal static readonly FieldInfo Growth = AccessTools.Field(typeof(GlobalPopulationDefinition), "perTickGrowthCurve");

	private static readonly FieldInfo Spawned = AccessTools.Field(typeof(GlobalPopulationDefinition), "spawned");

	private static readonly FieldInfo Timer = AccessTools.Field(typeof(GlobalPopulationDefinition), "timer");

	private static readonly Dictionary<GlobalPopulationDefinition, Original> originals = new Dictionary<GlobalPopulationDefinition, Original>();

	public override void OnInitializeMelon()
	{
		string path = Path.Combine(MelonEnvironment.UserDataDirectory, "EncounterBoost.cfg");
		ConfigurePreferences(path);
		if (Cap == null || Growth == null)
		{
			throw new MissingFieldException("ATT global population layout changed");
		}
		((MelonBase)this).LoggerInstance.Msg("ENCOUNTERBOOST_READY v0.1.2 server-only; flowers=" + Limit(Flowers.Value) + "x ghosts=" + Limit(Ghosts.Value) + "x config=" + path + ". Legacy MelonPreferences.cfg entries are ignored; restart after editing preferences. Phantom night and habitat rules retained.");
	}

	internal static void ConfigurePreferences(string path)
	{
		MelonPreferences_Category category = MelonPreferences.CreateCategory("EncounterBoost");
		category.SetFilePath(path, true, false);
		Enabled = category.CreateEntry<bool>("Enabled", true);
		Flowers = category.CreateEntry<float>("HeartFlowerMultiplier", 10f);
		Ghosts = category.CreateEntry<float>("GhostMultiplier", 9f);
		category.SaveToFile(false);
	}

	private static float Limit(float value)
	{
		if (!float.IsNaN(value) && !float.IsInfinity(value))
		{
			return Math.Max(1f, Math.Min(10f, value));
		}
		return 1f;
	}

	internal static void Apply(GlobalPopulationDefinition population)
	{
		if (!NetworkSceneManager.IsServer || Enabled == null || !Enabled.Value || population == null || originals.ContainsKey(population))
		{
			return;
		}
		float num;
		if (population.Hash == 61844 && population.name == "Heart Receptacle Global Population")
		{
			num = Limit(Flowers.Value);
		}
		else
		{
			if (population.Hash != 50544 || !(population.name == "Phantom Global Population"))
			{
				return;
			}
			num = Limit(Ghosts.Value);
		}
		int num2 = (int)Cap.GetValue(population);
		AnimationCurve animationCurve = (AnimationCurve)Growth.GetValue(population);
		if (num2 <= 0 || animationCurve == null)
		{
			MelonLogger.Error("ENCOUNTERBOOST_SKIPPED invalid native population " + population.name);
			return;
		}
		Keyframe[] keys = animationCurve.keys;
		for (int i = 0; i < keys.Length; i++)
		{
			keys[i].value *= num;
			keys[i].inTangent *= num;
			keys[i].outTangent *= num;
		}
		AnimationCurve value = new AnimationCurve(keys)
		{
			preWrapMode = animationCurve.preWrapMode,
			postWrapMode = animationCurve.postWrapMode
		};
		int num3 = Math.Max(num2, (int)Math.Ceiling((double)num2 * (double)num));
		originals.Add(population, new Original
		{
			Cap = num2,
			Curve = animationCurve
		});
		Cap.SetValue(population, num3);
		Growth.SetValue(population, value);
		MelonLogger.Msg("ENCOUNTERBOOST_APPLIED " + population.name + " hash=" + population.Hash + " multiplier=" + num + " cap=" + num2 + "->" + num3 + "; native timers and habitat rules retained");
	}

	internal static int PhantomCount(GlobalPopulationDefinition population)
	{
		if (Spawned == null || !originals.ContainsKey(population) || population.Hash != 50544)
		{
			return -1;
		}
		HashSet<SpawnedElement> elements = Spawned.GetValue(population) as HashSet<SpawnedElement>;
		return elements == null ? -1 : elements.Count;
	}

	internal static void ReportPhantomCheck(GlobalPopulationDefinition population, int before)
	{
		if (before < 0)
		{
			return;
		}
		HashSet<SpawnedElement> elements = Spawned.GetValue(population) as HashSet<SpawnedElement>;
		if (elements == null)
		{
			return;
		}
		int live = 0;
		foreach (SpawnedElement element in elements)
		{
			if (element.Entity != null)
			{
				live++;
			}
		}
		object timer = Timer == null ? null : Timer.GetValue(population);
		MelonLogger.Msg("ENCOUNTERBOOST_PHANTOM_CHECK night=" + GameTimeManager.IsNight
			+ " timer=" + (timer == null ? "unknown" : timer.GetType().Name)
			+ " before=" + before + " reserved=" + elements.Count
			+ " live=" + live + " awaiting_chunk_load=" + (elements.Count - live)
			+ " cap=" + Cap.GetValue(population)
			+ "; counts cover all eligible world chunks, not only nearby players");
	}

	public override void OnDeinitializeMelon()
	{
		foreach (KeyValuePair<GlobalPopulationDefinition, Original> original in originals)
		{
			if (original.Key != null)
			{
				Cap.SetValue(original.Key, original.Value.Cap);
				Growth.SetValue(original.Key, original.Value.Curve);
			}
		}
		originals.Clear();
	}
}
}
