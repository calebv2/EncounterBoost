using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using MelonLoader;

class Verify
{
    private static int passed;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        passed++;
        Console.WriteLine("PASS " + message);
    }

    static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, requested) =>
        {
            string filename = new AssemblyName(requested.Name).Name + ".dll";
            foreach (string folder in new[] { "MelonLoader/net35", "A Township Tale_Data/Managed", "Mods" })
            {
                string path = Path.Combine(args[1], folder, filename);
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        string root = Path.Combine(Path.GetTempPath(), "encounterboost-verify-" + Guid.NewGuid().ToString("N"));
        string userData = Path.Combine(root, "UserData");
        Directory.CreateDirectory(userData);
        try
        {
            Run(args[0], root, userData);
            Console.WriteLine(passed + " checks passed; no live server changes");
            return 0;
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static void Run(string assemblyPath, string root, string userData)
    {
        typeof(LoaderConfig.CoreConfig).GetProperty("BaseDirectory").SetValue(LoaderConfig.Current.Loader, root, null);
        var assembly = Assembly.LoadFrom(assemblyPath);
        var core = assembly.GetType("EncounterBoost.Core", true);
        var limit = core.GetMethod("Limit", BindingFlags.NonPublic | BindingFlags.Static);
        float[] inputs = { 0f, 1.5f, 3f, 9f, 10f, 11f, float.NaN, float.PositiveInfinity };
        float[] expected = { 1f, 1.5f, 3f, 9f, 10f, 10f, 1f, 1f };
        for (int i = 0; i < inputs.Length; i++)
            Check((float)limit.Invoke(null, new object[] { inputs[i] }) == expected[i], "multiplier " + inputs[i] + " -> " + expected[i]);

        string legacy = Path.Combine(userData, "MelonPreferences.cfg");
        string dedicated = Path.Combine(userData, "EncounterBoost.cfg");
        string oldSettings = "[EncounterBoost]\nEnabled = true\nHeartFlowerMultiplier = 2.0\nGhostMultiplier = 1.5\n";
        File.WriteAllText(legacy, oldSettings);
        File.WriteAllText(dedicated, "[EncounterBoost]\nEnabled = true\nHeartFlowerMultiplier = 10.0\nGhostMultiplier = 9.0\n");
        var defaultFileField = typeof(MelonPreferences).GetField("DefaultFile", BindingFlags.NonPublic | BindingFlags.Static);
        var defaultFile = defaultFileField.GetValue(null);
        var fileType = defaultFile.GetType();
        fileType.GetMethod("Load", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(defaultFile, null);
        DestroyWatcher(defaultFile);
        var configure = core.GetMethod("ConfigurePreferences", BindingFlags.NonPublic | BindingFlags.Static);
        configure.Invoke(null, new object[] { dedicated });
        var category = MelonPreferences.GetCategory("EncounterBoost");
        category.DestroyFileWatcher();
        Check(category.GetEntry<float>("HeartFlowerMultiplier").Value == 10f, "dedicated flower value beats stale legacy value");
        Check(category.GetEntry<float>("GhostMultiplier").Value == 9f, "dedicated phantom value beats stale legacy value");
        string saved = File.ReadAllText(dedicated);

        // Reproduce the old running process saving its in-memory shared document.
        fileType.GetMethod("Save", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(defaultFile, null);
        Check(File.ReadAllText(dedicated) == saved, "stale shared preferences save cannot overwrite dedicated file");
        Check(File.ReadAllText(legacy).Contains("1.5"), "stale shared file still contains the old phantom setting");

        MelonPreferences.Categories.Remove(category);
        configure.Invoke(null, new object[] { dedicated });
        category = MelonPreferences.GetCategory("EncounterBoost");
        category.DestroyFileWatcher();
        Check(category.GetEntry<float>("GhostMultiplier").Value == 9f, "next initialization retains 9x after stale shared save");
        Check(category.GetEntry<float>("HeartFlowerMultiplier").Value == 10f, "next initialization retains 10x flowers");

        // Future edits of the authoritative file must still be honored.
        File.WriteAllText(dedicated, "[EncounterBoost]\nEnabled = false\nHeartFlowerMultiplier = 4.0\nGhostMultiplier = 6.0\n");
        MelonPreferences.Categories.Remove(category);
        configure.Invoke(null, new object[] { dedicated });
        category = MelonPreferences.GetCategory("EncounterBoost");
        category.DestroyFileWatcher();
        Check(!category.GetEntry<bool>("Enabled").Value, "explicit disabled setting is honored");
        Check(category.GetEntry<float>("GhostMultiplier").Value == 6f, "explicit phantom setting is honored");
        Check(category.GetEntry<float>("HeartFlowerMultiplier").Value == 4f, "explicit flower setting is honored");

        MelonPreferences.Categories.Remove(category);
        string missing = Path.Combine(userData, "new-EncounterBoost.cfg");
        configure.Invoke(null, new object[] { missing });
        category = MelonPreferences.GetCategory("EncounterBoost");
        category.DestroyFileWatcher();
        Check(category.GetEntry<float>("GhostMultiplier").Value == 9f, "missing dedicated config starts at 9x phantoms");
        Check(category.GetEntry<float>("HeartFlowerMultiplier").Value == 10f, "missing dedicated config starts at 10x flowers");

        var harmony = new HarmonyLib.Harmony("encounterboost.offline.verification");
        try
        {
            harmony.PatchAll(assembly);
            // All three patch targets are resolved from the installed game.
            int hooks = 0;
            foreach (var method in harmony.GetPatchedMethods())
                if (method.DeclaringType.FullName == "Alta.Populations.GlobalPopulationDefinition") hooks++;
            Check(hooks == 3, "startup and phantom diagnostic hooks attach to the actual game");
        }
        finally
        {
            harmony.UnpatchSelf();
        }
    }

    private static void DestroyWatcher(object file)
    {
        object watcher = file.GetType().GetField("FileWatcher", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(file);
        watcher.GetType().GetMethod("Destroy", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(watcher, null);
    }
}
