using System.Reflection;
using EFT;
using EFT.UI;
using HarmonyLib;
using SkillsExtended.Hacking;
using SkillsExtended.Signals;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.UI.Patches;

public class SkillIconShowPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(SkillIcon), nameof(SkillIcon.Show));

    [PatchPostfix]
    private static void Postfix(SkillIcon __instance, Skill skill)
    {
        var image = __instance._icon;
        if (!image || skill == null)
            return;

        var fileName = skill.Id switch
        {
            (ESkillId)SignalsIds.Skill => "SignalsSkillIcon.png",
            (ESkillId)HackingIds.Skill => "HackingSkillIcon.png",
            _ when image.sprite => null,
            ESkillId.BearRawpower => "Skill_BearRawPower.png",
            ESkillId.BearAksystems => "Skill_EasternRifle.png",
            ESkillId.UsecArsystems => "Skill_NatoRifle.png",
            ESkillId.FieldMedicine => "Skill_FieldMedicine.png",
            ESkillId.FirstAid => "Skill_FirstAid.png",
            ESkillId.Lockpicking => "Skill_Lockpicking.png",
            ESkillId.ProneMovement => "Skill_ProneMovement.png",
            ESkillId.Shadowconnections => "Skill_ShadowConnections.png",
            ESkillId.SilentOps => "Skill_SilentOps.png",
            ESkillId.UsecNegotiations => "Skill_UsecNegotiations.png",
            _ => null,
        };

        if (fileName == null)
            return;
        var icon = SkillIcons.Load(fileName);
        if (icon)
            image.sprite = icon;
    }
}
