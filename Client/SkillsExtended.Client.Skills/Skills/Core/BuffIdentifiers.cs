using System.Collections.Generic;
using System.Reflection;
using EFT;
using SkillsExtended.Hacking;
using SkillsExtended.Signals;

namespace SkillsExtended;

// Profile serialization and UI localization use the same names. IL2CPP's
// native EBuffId.ToString() still returns a number for these custom values.
internal static class BuffIdentifiers
{
    internal static readonly IReadOnlyDictionary<EBuffId, string> Names = BuildNames();

    private static Dictionary<EBuffId, string> BuildNames()
    {
        var names = new Dictionary<EBuffId, string>
        {
            { (EBuffId)HackingIds.CoherenceBuff, "HackingCoherence" },
            { (EBuffId)HackingIds.StrengthBuff, "HackingStrength" },
            { (EBuffId)HackingIds.SlotsBuff, "HackingUtilitySlots" },
            { (EBuffId)SignalsIds.Accuracy, "SignalsBearingAccuracy" },
            { (EBuffId)SignalsIds.Tuning, "SignalsTuningTolerance" },
            { (EBuffId)SignalsIds.Memory, "SignalsReadingMemory" },
        };
        foreach (var field in typeof(ExtendedBuffId).GetFields(BindingFlags.Static | BindingFlags.Public))
            names.Add((EBuffId)field.GetValue(null), field.Name);
        return names;
    }
}
