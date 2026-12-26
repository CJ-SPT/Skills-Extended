using Mono.Cecil;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Json;

internal static class ClientSerialization
{
    public static void Verify()
    {
        if (!Enum.TryParse<SkillTypes>("Hacking", out var injected) || (int)injected != 200)
        {
            throw new Exception(
                "Server enum extension missing. Run Run-SerializationChecks.ps1 to prepare the isolated server fixture."
            );
        }
        var root = Environment.GetEnvironmentVariable("SKILLS_EFT_ROOT") ?? Path.GetFullPath("../..");
        // Issue 35: another plugin can load managed Newtonsoft.Json before the
        // IL2CPP proxy. A direct reference then fails during JIT compilation.
        using var client = AssemblyDefinition.ReadAssembly(
            Path.Combine(AppContext.BaseDirectory, "SkillsExtended.Client.Skills.dll"));
        if (client.MainModule.AssemblyReferences.Any(reference => reference.Name == "Newtonsoft.Json"))
            throw new Exception("The client must resolve the game's JSON types through IL2CPP.");

        using var jsonInterop = AssemblyDefinition.ReadAssembly(
            Path.Combine(root, "BepInEx/interop/Newtonsoft.Json.dll"));
        var lookup = jsonInterop.MainModule.GetType("Newtonsoft.Json.Utilities.EnumUtils").Methods
            .Single(method => method.Name == "GetEnumValuesAndNames" && method.IsStatic);
        var info = jsonInterop.MainModule.GetType("Newtonsoft.Json.Utilities.EnumInfo");
        if (lookup.Parameters.Single().ParameterType.FullName != "Il2CppSystem.Type"
            || lookup.ReturnType.FullName != info.FullName
            || new[] { "Values", "Names", "ResolvedNames" }.Any(name => !info.Properties.Any(p => p.Name == name)))
            throw new Exception("The game's Newtonsoft enum cache changed.");

        using var original = AssemblyDefinition.ReadAssembly(
            Path.Combine(root, "BepInEx/interop/Assembly-CSharp.dll"));
        var localBase = original.MainModule.GetType("EFT.BaseLocalGame`1");
        var lootBoundary = localBase.Methods.Single(m => m.Name == "SpawnLoot");
        if (
            lootBoundary.ReturnType.FullName != "Il2CppSystem.Threading.Tasks.Task"
            || lootBoundary.Parameters.Count != 1
        )
            throw new Exception("Signals loot initialization boundary changed.");
        var nativeWorld = original.MainModule.GetType("EFT.World");
        var nativeCacheInteract = original
            .MainModule.GetType("EFT.Interactive.LootableContainer")
            .Methods.Single(m =>
                m.Name == "Interact"
                && m.Parameters.Count == 1
                && m.Parameters[0].ParameterType.FullName == "EFT.Interactive.InteractionResult"
            );
        if (
            !nativeCacheInteract.HasBody
            || nativeCacheInteract.ReturnType.FullName != "System.Void"
        )
            throw new Exception("Signals cache lock patch target changed.");
        foreach (
            var name in new[]
            {
                "_interactiveObjectsDictionary",
                "_interactables",
                "_interactableObjectsForNetSync",
            }
        )
            if (!nativeWorld.Properties.Any(f => f.Name == name))
                throw new Exception("Signals native interaction registry changed: " + name);
        var fikaPath = Path.Combine(root, "BepInEx/plugins/Fika/Fika.Core.dll");
        if (!File.Exists(fikaPath)) fikaPath = "artifacts/references/Fika.Core.dll";
        if (File.Exists(fikaPath))
        {
            using var fika = AssemblyDefinition.ReadAssembly(fikaPath);
            if (
                fika.MainModule.GetType("Fika.Core.Main.GameMode.CoopGame").BaseType.FullName
                != original.MainModule.GetType("EFT.LocalGame").BaseType.FullName
            )
                throw new Exception("Fika and solo loot initialization boundaries differ.");
        }
        var headlessRoot = Environment.GetEnvironmentVariable("SKILLS_EFT_HEADLESS_ROOT")
            ?? Path.GetFullPath(Path.Combine(root, "../" + Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar)) + " - Headless"));
        var headlessPath = Path.Combine(headlessRoot, "BepInEx/plugins/Fika/Fika.Headless.dll");
        if (File.Exists(headlessPath))
        {
            using var headless = AssemblyDefinition.ReadAssembly(headlessPath);
            var headlessGame = headless.MainModule.GetType("Fika.Headless.Classes.GameMode.HeadlessGame");
            var loadLoot = headlessGame?.Methods.SingleOrDefault(m => m.Name == "LoadLoot"
                && m.Parameters.Count == 1
                && m.Parameters[0].ParameterType.FullName == lootBoundary.Parameters[0].ParameterType.FullName);
            if (headlessGame?.BaseType.FullName != "EFT.AbstractGame"
                || loadLoot?.ReturnType.FullName != "System.Threading.Tasks.Task"
                || headlessGame.Properties.SingleOrDefault(p => p.Name == "GameWorld")?.PropertyType.FullName != "EFT.GameWorld")
                throw new Exception("Fika headless loot initialization boundary changed.");
            Console.WriteLine("Installed Fika headless loot boundary and world property passed.");
        }
        // Interop methods require a running Unity player. Verify their metadata here,
        // then pass the corresponding profile JSON through SPT's real serializer.
        var ids = original.MainModule.GetType("EFT.ESkillId");
        if (ids.Fields.Single(f => f.Name == "value__").FieldType.FullName != "System.Byte"
            || ids.Fields.Any(f => f.HasConstant && Convert.ToInt32(f.Constant) is 200 or 201))
            throw new Exception("Reserved skill IDs collide with EFT.");
        var stock = ids.Fields.Where(f => f.HasConstant).Take(52)
            .Select(f => new { Id = f.Name, Progress = 123f, PointsEarnedDuringSession = 7f });
        var descriptors = stock.Append(new { Id = "Hacking", Progress = 321f, PointsEarnedDuringSession = 7f });
        var requestWire = JsonSerializer.Serialize(
            new { results = new { profile = new { Skills = new { Common = descriptors } } } });
        var json = new JsonUtil([new SptJsonConverterRegistrator()]);
        foreach (var stockId in Enum.GetValues<SkillTypes>())
        {
            var stockSkill = new SPTarkov.Server.Core.Models.Eft.Common.Tables.CommonSkill
            {
                Id = stockId,
            };
            using var stockJson = System.Text.Json.JsonDocument.Parse(json.Serialize(stockSkill));
            if (
                stockJson.RootElement.GetProperty("Id").GetString() != stockId.ToString()
                || json.Deserialize<SPTarkov.Server.Core.Models.Eft.Common.Tables.CommonSkill>(
                    json.Serialize(stockSkill)
                ).Id != stockId
            )
            {
                throw new Exception("Server stock skill serialization changed: " + stockId);
            }
        }
        foreach (var oldWire in new[] { "200", "\"200\"", "\"Hacking\"" })
        {
            var oldSkill =
                json.Deserialize<SPTarkov.Server.Core.Models.Eft.Common.Tables.CommonSkill>(
                    "{\"Id\":"
                        + oldWire
                        + ",\"Progress\":321,\"PointsEarnedDuringSession\":7,\"LastAccess\":1234}"
                );
            foreach (var indented in new[] { false, true })
            {
                var savedWire = json.Serialize(oldSkill, indented);
                using var savedJson = System.Text.Json.JsonDocument.Parse(savedWire);
                var savedId = savedJson.RootElement.GetProperty("Id");
                var loaded =
                    json.Deserialize<SPTarkov.Server.Core.Models.Eft.Common.Tables.CommonSkill>(
                        savedWire
                    );
                if (
                    savedId.ValueKind != System.Text.Json.JsonValueKind.String
                    || savedId.GetString() != "Hacking"
                    || (int)loaded.Id != 200
                    || loaded.Progress != 321
                    || loaded.PointsEarnedDuringSession != 7
                    || loaded.LastAccess != 1234
                )
                {
                    throw new Exception(
                        "Existing Hacking skill failed string serialization/progress preservation: "
                            + savedWire
                    );
                }
            }
        }
        var request = (EndLocalRaidRequestData)
            json.Deserialize(requestWire, typeof(EndLocalRaidRequestData));
        var skills = request.Results.Profile.Skills.Common.ToArray();
        if (
            skills.Length != 53
            || (int)skills[52].Id != 200
            || skills[52].Progress != 321
            || skills[52].PointsEarnedDuringSession != 7
            || skills.Take(52).Any(s => s.Progress != 123)
        )
        {
            throw new Exception("Raid-end request lost skill progress.");
        }

        var savedRequest = json.Deserialize<EndLocalRaidRequestData>(json.Serialize(request));
        var savedSkills = savedRequest.Results.Profile.Skills.Common;
        using (var savedJson = System.Text.Json.JsonDocument.Parse(json.Serialize(savedSkills)))
        {
            var hackingId = savedJson.RootElement[52].GetProperty("Id");
            if (
                hackingId.ValueKind != System.Text.Json.JsonValueKind.String
                || hackingId.GetString() != "Hacking"
            )
            {
                throw new Exception(
                    "Server must write Hacking as a string ID for profile tools: " + hackingId
                );
            }
        }
        foreach (var (id, name) in new[] { (200, "Hacking"), (201, "SignalsIntelligence") })
        {
            foreach (var input in new[] { id.ToString(), JsonSerializer.Serialize(name) })
            {
                var wire = """{"results":{"profile":{"Skills":{"Common":[{"Id":ID,"Progress":417}]}}}}"""
                    .Replace("ID", input);
                var raid = json.Deserialize<EndLocalRaidRequestData>(wire);
                var stored = json.Deserialize<EndLocalRaidRequestData>(json.Serialize(raid))
                    .Results.Profile.Skills.Common.Single();
                if ((int)stored.Id != id || stored.Progress != 417 ||
                    JsonDocument.Parse(json.Serialize(stored)).RootElement.GetProperty("Id").GetString() != name)
                    throw new Exception(name + " raid-save/profile roundtrip failed.");
            }
        }
        Console.WriteLine("SPT 5.0 skill profiles preserve names, numeric IDs and raid progress. Client interop signatures verified.");
    }
}
