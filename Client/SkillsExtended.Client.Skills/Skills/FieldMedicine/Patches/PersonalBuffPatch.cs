using System.Reflection;
using EFT;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.FieldMedicine.Patches;

internal class PersonalBuffPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(EffectsSettings.StimulatorSettings),
            nameof(EffectsSettings.StimulatorSettings.GetPersonalBuffSettings)
        );
    }

    [PatchPostfix]
    public static void PostFix(
        SkillManager skills,
        EffectsSettings.StimulatorSettings.StimulatorBuffSettings __result
    )
    {
        if (SkillsExtendedPlugin.SkillData?.FieldMedicine?.Enabled != true || __result?.IsBuff != true)
        {
            return;
        }

        // The game already returns a personal copy of the shared injector settings.
        skills?.SkillsExtendedManager?.AdjustStimulatorBuff(__result);
    }
}
