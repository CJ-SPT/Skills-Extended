using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace SkillsExtended.Skills.FieldMedicine.Patches;

public class AbstractSkillClassSummaryLevelPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(typeof(BaseSkill), nameof(BaseSkill.SummaryLevel));
    }

    [PatchPrefix]
    public static bool Prefix(BaseSkill __instance, ref int __result)
    {
        if (SkillsExtendedPlugin.SkillData?.FieldMedicine?.Enabled != true
            || __instance is not Skill skill
            || skill.SkillManager?.SkillsExtendedManager is not { } manager)
        {
            return true;
        }

        var newSkillCap = 60 * (1 + manager.FieldMedicineSkillCap);

        var level = __instance.Level;
        var buff = __instance.Buff;
        __result = Mathf.CeilToInt(Mathf.Min(buff > 0 ? newSkillCap : 51, level + buff));

        return false;
    }
}
