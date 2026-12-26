using System;
using System.Linq;
using EFT;
using Il2CppSystem.Reflection;
using SkillsExtended.Hacking;
using SkillsExtended.Signals;
using NativeObject = Il2CppSystem.Object;

namespace SkillsExtended;

// EFT reflects enum fields to read localization and serialization attributes.
// Custom IDs have no native fields, so leave System.Enum's metadata intact.
internal static class SkillIdentifiers
{
    internal static void Register()
    {
        Extend<ESkillId>([(HackingIds.Skill, "Hacking"), (SignalsIds.Skill, "SignalsIntelligence")]);
        Extend<EBuffId>(BuffIdentifiers.Names.Select(entry => ((ulong)entry.Key, entry.Value)).ToArray());
    }

    // A managed Newtonsoft.Json loaded by another plugin can shadow the interop
    // assembly of the same name. Resolve the game's types in IL2CPP directly.
    private static Il2CppSystem.Type NativeJsonType(string ns, string name) =>
        Il2CppType.TypeFromPointer(IL2CPP.GetIl2CppClass("Newtonsoft.Json.dll", ns, name), $"{ns}.{name}");

#if DEBUG
    internal static void CheckSkillConverter()
    {
        // Exercise the actual native descriptor, without reading or saving a player profile.
        try
        {
            var json = NativeJsonType("Newtonsoft.Json", "JsonConvert");
            var deserialize = json.GetMethod("DeserializeObject",
                new Il2CppSystem.Type[] { Il2CppType.Of<string>(), Il2CppType.Of<Il2CppSystem.Type>() });
            var serialize = json.GetMethod("SerializeObject", new Il2CppSystem.Type[] { Il2CppType.Of<NativeObject>() });
            var descriptor = Il2CppType.Of<SkillsDescriptor.SkillInfoDescriptor>();
            SkillsDescriptor.SkillInfoDescriptor Read(NativeObject text) =>
                deserialize.Invoke(null, new NativeObject[] { text, descriptor }).Cast<SkillsDescriptor.SkillInfoDescriptor>();

            foreach (var id in new[] { ESkillId.Strength, (ESkillId)HackingIds.Skill, (ESkillId)SignalsIds.Skill })
            {
                var name = EnumHelper<ESkillId>.SerializeValue(id);
                var input = $"{{\"Id\":\"{name}\",\"Progress\":123}}";
                var skill = Read(input);
                var wire = serialize.Invoke(null, new NativeObject[] { skill });
                var restored = Read(wire);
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

        var entries = additions.OrderBy(entry => entry.Id).ToArray();
        var extraValues = entries.Select(entry => (T)Enum.ToObject(typeof(T), entry.Id)).ToArray();
        var extraNames = entries.Select(entry => entry.Name).ToArray();
        if (extraValues.Any(value => EnumHelper<T>._valueNameMap.ContainsKey(value))
            || extraNames.Any(name => EnumHelper<T>._nameValueMap.ContainsKey(name)))
            throw new InvalidOperationException($"Skills Extended registration conflicts with {typeof(T).Name}.");

        ExtendJsonCache(Il2CppType.Of<T>(), entries.Select(entry => entry.Id).ToArray(), extraNames);

        for (var i = 0; i < entries.Length; i++)
        {
            EnumHelper<T>._nameValueMap.Add(extraNames[i], extraValues[i]);
            EnumHelper<T>._valueNameMap.Add(extraValues[i], extraNames[i]);
        }

        for (var i = 0; i < entries.Length; i++)
        {
            var name = extraNames[i];
            if (!EnumHelper<T>.TryDeserializeValue(name, out var value)
                || !value.Equals(extraValues[i]) || EnumHelper<T>.SerializeValue(value) != name)
                throw new InvalidOperationException($"Skills Extended could not register {typeof(T).Name}.{name}.");
        }
        SkillsExtendedPlugin.Log.LogInfo($"Verified {entries.Length} custom {typeof(T).Name} names for profile lookup.");
    }

    private static void ExtendJsonCache(Il2CppSystem.Type enumType, ulong[] ids, string[] names)
    {
        var utils = NativeJsonType("Newtonsoft.Json.Utilities", "EnumUtils");
        var lookup = utils.GetMethod("GetEnumValuesAndNames", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(utils.FullName, "GetEnumValuesAndNames");
        var info = lookup.Invoke(null, new NativeObject[] { enumType });
        var type = info.GetIl2CppType();
        FieldInfo Field(string name) =>
            type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(type.FullName, name);

        // Newtonsoft searches three parallel arrays in numeric order. Validate
        // and prepare all three replacements before changing the shared cache.
        var valuesField = Field("Values");
        var namesField = Field("Names");
        var resolvedField = Field("ResolvedNames");
        var values = valuesField.GetValue(info).Cast<Il2CppStructArray<ulong>>();
        var original = namesField.GetValue(info).Cast<Il2CppStringArray>();
        var resolved = resolvedField.GetValue(info).Cast<Il2CppStringArray>();
        if (values.Length != original.Length || values.Length != resolved.Length || values.Any(value => value >= ids[0]))
            throw new InvalidOperationException($"Skills Extended registration conflicts with {enumType.Name}.");

        var newValues = new Il2CppStructArray<ulong>(values.Concat(ids).ToArray());
        var newNames = new Il2CppStringArray(original.Concat(names).ToArray());
        var newResolved = new Il2CppStringArray(resolved.Concat(names).ToArray());
        valuesField.SetValue(info, newValues.Cast<NativeObject>());
        namesField.SetValue(info, newNames.Cast<NativeObject>());
        resolvedField.SetValue(info, newResolved.Cast<NativeObject>());
    }
}
