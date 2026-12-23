using System;
using System.Linq;
using System.Reflection;
using EFT;
using Newtonsoft.Json.Utilities;
using SkillsExtended.Hacking;
using SkillsExtended.Signals;

namespace SkillsExtended;

// EFT reflects enum fields to read localization and serialization attributes.
// Custom IDs have no native fields, so leave System.Enum's metadata intact.
internal static class SkillIdentifiers
{
    internal static void Register()
    {
        Extend<ESkillId>([(HackingIds.Skill, "Hacking"), (SignalsIds.Skill, "SignalsIntelligence")]);
        var buffs = typeof(ExtendedBuffId).GetFields(BindingFlags.Static | BindingFlags.Public)
            .Select(field => (Convert.ToUInt64(field.GetRawConstantValue()), field.Name));
        Extend<EBuffId>([.. buffs,
            (HackingIds.CoherenceBuff, "HackingCoherence"),
            (HackingIds.StrengthBuff, "HackingStrength"),
            (HackingIds.SlotsBuff, "HackingUtilitySlots"),
            (SignalsIds.Accuracy, "SignalsBearingAccuracy"),
            (SignalsIds.Tuning, "SignalsTuningTolerance"),
            (SignalsIds.Memory, "SignalsReadingMemory")]);
    }

#if DEBUG
    internal static void CheckSkillConverter()
    {
        // Exercise the actual native descriptor, without reading or saving a player profile.
        try
        {
            foreach (var id in new[] { ESkillId.Strength, (ESkillId)HackingIds.Skill, (ESkillId)SignalsIds.Skill })
            {
                var name = EnumHelper<ESkillId>.SerializeValue(id);
                var descriptor = Il2CppType.Of<SkillsDescriptor.SkillInfoDescriptor>();
                var input = $"{{\"Id\":\"{name}\",\"Progress\":123}}";
                var skill = Newtonsoft.Json.JsonConvert.DeserializeObject(input, descriptor)
                    .Cast<SkillsDescriptor.SkillInfoDescriptor>();
                var wire = Newtonsoft.Json.JsonConvert.SerializeObject(skill);
                var restored = Newtonsoft.Json.JsonConvert.DeserializeObject(wire, descriptor)
                    .Cast<SkillsDescriptor.SkillInfoDescriptor>();
                if (skill.Id != id || restored.Id != id || restored.Progress != 123)
                    throw new InvalidOperationException($"Skill descriptor changed for {name}: {wire}");
            }
            SkillsExtendedPlugin.Log.LogInfo("Verified native EFT profile serialization for Strength, Hacking and Signals Intelligence.");
        }
        catch (Exception error)
        {
            SkillsExtendedPlugin.Log.LogError($"Skill descriptor check failed: {error}");
        }
    }
#endif

    private static void Extend<T>((ulong Id, string Name)[] additions) where T : unmanaged, Enum
    {
        // The EFT JSON converter reflects each entry of EnumHelper.Names.
        // Keep Names, Values and Count strictly limited to the native fields.
        _ = EnumHelper<T>.NameToValueMap;
        _ = EnumHelper<T>.ValueToNameMap;
        var json = EnumUtils.GetEnumValuesAndNames(Il2CppType.Of<T>());

        var entries = additions.OrderBy(entry => entry.Id).ToArray();
        var extraValues = entries.Select(entry => (T)Enum.ToObject(typeof(T), entry.Id)).ToArray();
        var extraNames = entries.Select(entry => entry.Name).ToArray();
        if (extraValues.Any(value => EnumHelper<T>._valueNameMap.ContainsKey(value))
            || extraNames.Any(name => EnumHelper<T>._nameValueMap.ContainsKey(name))
            || json.Values.Any(value => value >= entries[0].Id))
            throw new InvalidOperationException($"Skills Extended registration conflicts with {typeof(T).Name}.");

        for (var i = 0; i < entries.Length; i++)
        {
            EnumHelper<T>._nameValueMap.Add(extraNames[i], extraValues[i]);
            EnumHelper<T>._valueNameMap.Add(extraValues[i], extraNames[i]);
        }

        // The game's Newtonsoft converter uses a separate, numerically sorted cache.
        json.Values = json.Values.Concat(entries.Select(entry => entry.Id)).ToArray();
        json.Names = json.Names.Concat(extraNames).ToArray();
        json.ResolvedNames = json.ResolvedNames.Concat(extraNames).ToArray();

        for (var i = 0; i < entries.Length; i++)
        {
            var name = extraNames[i];
            if (!EnumHelper<T>.TryDeserializeValue(name, out var value)
                || !value.Equals(extraValues[i]) || EnumHelper<T>.SerializeValue(value) != name)
                throw new InvalidOperationException($"Skills Extended could not register {typeof(T).Name}.{name}.");
        }
        SkillsExtendedPlugin.Log.LogInfo($"Verified {entries.Length} custom {typeof(T).Name} names for profile lookup.");
    }
}
