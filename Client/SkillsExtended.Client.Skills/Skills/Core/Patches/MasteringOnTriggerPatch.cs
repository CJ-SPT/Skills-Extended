using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.Core.Patches;

public class MasteringOnTriggerPatch : ModulePatch
{
    // Skill.OnTrigger is inlined separately and handled by SkillClassOnTriggerPatch.
    // Only weapon mastery uses this base implementation.
#pragma warning disable SPT0002
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(BaseSkill), nameof(BaseSkill.OnTrigger));

#pragma warning restore SPT0002

    [PatchPrefix]
    public static void Prefix(BaseSkill __instance, ref float val)
    {
        // Skill.OnTrigger also calls this base method; only mastery is scaled here.
        if (__instance.TryCast<Mastering>() != null)
            val *= SkillsExtendedPlugin.SkillData?.LevelingSpeed?.WeaponMasteryMultiplier ?? 1;
    }
}
