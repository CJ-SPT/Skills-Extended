using System.Reflection;
using EFT;
using HarmonyLib;
using SkillsExtended.Utils;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.Core.Patches;

public class SkillClassOnTriggerPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Skill), nameof(Skill.OnTrigger));
    }

    // BonusController is called in SkillClass.OnTrigger and must not be null,
    // otherwise it will trigger System.NullReferenceException.

    [PatchPrefix]
    public static void PatchPrefix(Skill __instance, ref float val)
    {
        val *= SkillsExtendedPlugin.SkillData?.LevelingSpeed?.ForSkill((int)__instance.Id) ?? 1;
        if (__instance.SkillManager.BonusController is not null)
        {
            return;
        }

        __instance.SkillManager.BonusController = GameUtils.IsScav()
            ? GameUtils.GetProfile(EPlayerSide.Savage)?.BonusController
            // Usec and bear retrieve the same profile
            : GameUtils.GetProfile(EPlayerSide.Usec)?.BonusController;
    }
}
