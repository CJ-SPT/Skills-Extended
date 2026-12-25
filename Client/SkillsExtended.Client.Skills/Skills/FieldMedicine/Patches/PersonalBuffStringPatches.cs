using System.Reflection;
using HarmonyLib;
using SkillsExtended.Utils;
using SPTushonka.Reflection.Patching;
using BuffSettings = EFT.HealthSystem.EffectsSettings.StimulatorSettings.StimulatorBuffSettings;

namespace SkillsExtended.Skills.FieldMedicine.Patches;

internal class PersonalBuffStringPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(BuffSettings), nameof(BuffSettings.GetStringValue));

    [PatchPrefix]
    public static void Prefix(ref BuffSettings __instance)
    {
        if (SkillsExtendedPlugin.SkillData?.FieldMedicine?.Enabled != true || __instance?.IsBuff != true
            || GameUtils.GetSkillManager()?.SkillsExtendedManager is not { } manager
            || __instance.Clone()?.TryCast<BuffSettings>() is not { } personal)
            return;

        // Give the native formatter the adjusted copy for this call only.
        // Item attributes reuse the global settings across players and views.
        manager.AdjustStimulatorBuff(personal);
        __instance = personal;
    }
}

internal class PersonalBuffFullStringPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(BuffSettings), nameof(BuffSettings.GetFullStringValue));

    [PatchPrefix]
    public static void Prefix(ref BuffSettings __instance) =>
        PersonalBuffStringPatch.Prefix(ref __instance);
}
