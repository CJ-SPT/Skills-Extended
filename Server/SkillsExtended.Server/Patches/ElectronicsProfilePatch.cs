using System.Reflection;
using HarmonyLib;
using SkillsExtended.Hacking;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Enums;

namespace SkillsExtended.Patches;

public static class HackingProfile
{
    // Starting profiles can omit the opposite faction's skills. The editor
    // needs every ID registered by the client, even before the first raid.
    private static readonly SkillTypes[] ExtendedSkills =
    [
        SkillTypes.UsecArsystems, SkillTypes.BearAksystems, SkillTypes.Lockpicking,
        SkillTypes.ProneMovement, SkillTypes.SilentOps, SkillTypes.UsecNegotiations,
        SkillTypes.BearRawpower, SkillTypes.FirstAid, SkillTypes.FieldMedicine,
        SkillTypes.Shadowconnections, (SkillTypes)HackingIds.Skill, (SkillTypes)Signals.SignalsIds.Skill,
    ];

    public static void Ensure(PmcData? profile)
    {
        if (profile?.Skills?.Common == null)
        {
            return;
        }

        lock (profile.Skills)
        {
            var existing = profile.Skills.Common.Select(skill => skill.Id).ToHashSet();
            List<CommonSkill>? updated = null;
            foreach (var id in ExtendedSkills)
            {
                if (existing.Contains(id))
                    continue;
                updated ??= profile.Skills.Common.ToList();
                updated.Add(new CommonSkill { Id = id, Progress = 0 });
            }
            if (updated != null)
                profile.Skills.Common = updated;
        }
    }
}

[Injectable]
public class ElectronicsPmcProfilePatch : AbstractPatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ProfileHelper), nameof(ProfileHelper.GetPmcProfile));

    [PatchPostfix]
    public static void Postfix(PmcData? __result) => HackingProfile.Ensure(__result);
}

[Injectable]
public class ElectronicsFullProfilePatch : AbstractPatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ProfileHelper), nameof(ProfileHelper.GetFullProfile));

    [PatchPostfix]
    public static void Postfix(SptProfile? __result) =>
        HackingProfile.Ensure(__result?.CharacterData?.PmcData);
}
