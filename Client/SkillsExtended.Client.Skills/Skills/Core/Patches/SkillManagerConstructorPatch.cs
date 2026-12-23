using System;
using System.Linq;
using System.Reflection;
using EFT;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.Core.Patches;

internal class SkillManagerConstructorPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => typeof(SkillManager).GetConstructor(Type.EmptyTypes);

    [PatchPrefix]
    public static void Prefix(SkillManager __instance)
    {
        if (SkillsExtendedPlugin.SkillData is { } config)
            __instance.Attach(config);
    }

    [PatchPostfix]
    public static void Postfix(SkillManager __instance)
    {
        var config = SkillsExtendedPlugin.SkillData;
        if (config == null) return;
        var manager = __instance;
        if (manager.Skills == null || manager.DisplayList == null) return;
        var skills = manager.Skills.ToArray();
        var display = manager.DisplayList.ToArray();

        Skill Ensure(ESkillId id, ESkillClass group, bool enabled, Skill native = null)
        {
            var skill = skills.FirstOrDefault(item => item != null && item.Id == id)
                ?? native
                ?? new Skill(manager, id, group, Array.Empty<SkillManager.SkillAction>(), Array.Empty<SkillManager.Buff>());
            skill.Locked = !enabled;
            return skill;
        }

        manager.UsecArsystems = Ensure(ESkillId.UsecArsystems, ESkillClass.Combat, config.NatoWeapons.Enabled, manager.UsecArsystems);
        manager.BearAksystems = Ensure(ESkillId.BearAksystems, ESkillClass.Combat, config.EasternWeapons.Enabled, manager.BearAksystems);
        manager.UsecNegotiations = Ensure(ESkillId.UsecNegotiations, ESkillClass.Special, config.UsecNegotiations.Enabled, manager.UsecNegotiations);
        manager.BearRawpower = Ensure(ESkillId.BearRawpower, ESkillClass.Special, config.BearRawPower.Enabled, manager.BearRawpower);
        manager.Lockpicking = Ensure(ESkillId.Lockpicking, ESkillClass.Practical, config.LockPicking.Enabled, manager.Lockpicking);
        manager.ProneMovement = Ensure(ESkillId.ProneMovement, ESkillClass.Physical, config.ProneMovement.Enabled, manager.ProneMovement);
        Skill[] added =
        [
            manager.UsecArsystems, manager.BearAksystems, manager.Lockpicking, manager.ProneMovement,
            Ensure(ESkillId.SilentOps, ESkillClass.Practical, config.SilentOps.Enabled),
            manager.UsecNegotiations, manager.BearRawpower,
            Ensure(ESkillId.FirstAid, ESkillClass.Practical, config.FirstAid.Enabled),
            Ensure(ESkillId.FieldMedicine, ESkillClass.Practical, config.FieldMedicine.Enabled),
            Ensure(ESkillId.Shadowconnections, ESkillClass.Special, config.ShadowConnections.Enabled),
        ];
        skills = SkillLists.AddMissing(skills, added);
        display = SkillLists.Insert(display, 12, added);
        Hacking.HackingSkill.Attach(manager, ref skills, ref display);
        Signals.SignalsSkill.Attach(manager, ref skills, ref display);
        manager.Skills = skills;
        manager.DisplayList = display;
    }
}
