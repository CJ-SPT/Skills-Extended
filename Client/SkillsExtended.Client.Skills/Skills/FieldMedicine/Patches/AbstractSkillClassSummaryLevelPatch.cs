using System.Reflection;
using EFT;
using HarmonyLib;
using SkillsExtended.Utils;
using SPTushonka.Reflection.Patching;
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
        if (!SkillsExtendedPlugin.SkillData.FieldMedicine.Enabled)
        {
            return true;
        }

        var skillManager = __instance.TryCast<Skill>()?.SkillManager;
        if (skillManager?.SkillsExtendedManager == null)
        {
            return true;
        }

        var newSkillCap = 60 * (1 + skillManager.SkillsExtendedManager.FieldMedicineSkillCap);

        var level = __instance.Level;
        var buff = __instance.Buff;
        __result = Mathf.CeilToInt(Mathf.Min(buff > 0 ? newSkillCap : 51, level + buff));

        return false;
    }
}
