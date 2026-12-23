using System;
using System.Reflection;
using EFT;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SkillsExtended.Skills.FieldMedicine.Patches;

// ActivateBuff inlines EvaluateValue in the 5.0 player. Apply only the part of
// a positive skill boost that the native maximum discarded on activation.
internal class StimulatorApplyBuffPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ActiveHealthController.Stimulator),
            nameof(ActiveHealthController.Stimulator.ActivateBuff));

    [PatchPrefix]
    private static void Prefix(ActiveHealthController.Stimulator __instance,
        ActiveHealthController.Stimulator.Buff buff, bool activate, out (Skill Skill, int Level, int Cap) __state)
    {
        __state = default;
        if (!activate || SkillsExtendedPlugin.SkillData?.FieldMedicine.Enabled != true ||
            buff?.Settings is not { IsBuff: true, Value: > 0 } settings ||
            !Enum.TryParse<ESkillId>(settings.SkillName, true, out var id)) return;
        var manager = __instance.HealthController?._skills;
        var extended = manager?.SkillsExtendedManager;
        if (extended == null || !manager.TryGetSkill(id, out var skill)) return;
        var cap = Mathf.CeilToInt(60 * (1 + extended.FieldMedicineSkillCap));
        if (cap > 60) __state = (skill, skill.Level + skill.Buff, cap);
    }

    [PatchPostfix]
    private static void Postfix(ActiveHealthController.Stimulator.Buff buff, (Skill Skill, int Level, int Cap) __state)
    {
        var (skill, before, cap) = __state;
        if (skill == null || !buff.Active || before >= cap || skill.Level + skill.Buff != 60) return;
        var settings = buff.Settings;
        var requested = settings.AbsoluteValue ? settings.Value : before * (1f + settings.Value);
        var extra = Mathf.CeilToInt(Mathf.Min(requested, cap)) - 60;
        if (extra <= 0) return;
        // Removal uses ValueObj. Keep the boxed delta in sync with the temporary
        // skill increase and don't change unknown buff representations.
        var value = buff.ValueObj;
        if (value == null) return;
        if (value.GetIl2CppType() == Il2CppType.Of<int>())
            buff.ValueObj = value.Unbox<int>() + extra;
        else if (value.GetIl2CppType() == Il2CppType.Of<float>())
            buff.ValueObj = value.Unbox<float>() + extra;
        else return;
        skill.Buff += extra;
    }
}
