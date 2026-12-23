using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Reflection;
using UnityEngine.Scripting;

namespace SkillsExtended.Helpers;

internal static class AutomaticCollection
{
    private static readonly AutomaticCollectionPolicy Policy = new();
    private static bool _applying;
    private static bool _raidActive, _editorActive;

    internal static void BeforeNativeMode(ref bool enabled)
    {
        if (!_applying)
            enabled = Policy.Filter(enabled ? GarbageCollector.Mode.Enabled : GarbageCollector.Mode.Disabled)
                == GarbageCollector.Mode.Enabled;
    }

    internal static void SetRaidActive(bool active)
    {
        if (_raidActive == active) return;
        _raidActive = active;
        Apply();
    }

    internal static void SetEditorActive(bool active)
    {
        if (_editorActive == active) return;
        _editorActive = active;
        Apply();
    }

    private static void Apply()
    {
        var mode = Policy.Transition(_raidActive, _editorActive, GarbageCollector.GCMode);
        if (!mode.HasValue) return;
        _applying = true;
        try
        {
            GarbageCollector.GCMode = mode.Value;
        }
        finally { _applying = false; }
    }
}

internal sealed class AutomaticCollectionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.PropertySetter(typeof(InGameMemoryManagement), nameof(InGameMemoryManagement.GCEnabled));

    [PatchPrefix]
    private static void Prefix(ref bool __0) => AutomaticCollection.BeforeNativeMode(ref __0);
}
