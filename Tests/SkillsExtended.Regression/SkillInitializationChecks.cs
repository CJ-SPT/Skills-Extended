using EFT;
using SkillsExtended;
using SkillsExtended.Skills.Core.Patches;

internal static class SkillInitializationChecks
{
    public static void Run(Action<bool, string> check)
    {
        var config = SkillsExtendedPlugin.SkillData;
        var manager = new SkillManager();
        SkillManager.Buff[] nativeBuffs = [new()];
        SkillManager.SkillAction[] nativeActions = [new()];
        var buffs = nativeBuffs;
        var actions = nativeActions;
        try
        {
            SkillsExtendedPlugin.SkillData = null;
            SkillClassCtorPatch.Prefix(manager, ESkillId.FieldMedicine, ref buffs, ref actions);
            check(buffs == nativeBuffs && actions == nativeActions && manager.SkillsExtendedManager == null,
                "An early profile keeps native arrays and does not cache a null configuration");
        }
        finally
        {
            SkillsExtendedPlugin.SkillData = config;
        }

        SkillClassCtorPatch.Prefix(manager, ESkillId.FieldMedicine, ref buffs, ref actions);
        var state = manager.SkillsExtendedManager;
        check(buffs.SequenceEqual(new SkillManager.Buff[] {
                state.FieldMedicineSkillCap, state.FieldMedicineDurationBonus, state.FieldMedicineChanceBonus
            }) && actions.Single() == state.FieldMedicineAction,
            "A manager created before configuration receives the configured Field Medicine buffs");
        SkillClassCtorPatch.Prefix(manager, ESkillId.FirstAid, ref buffs, ref actions);
        check(manager.SkillsExtendedManager == state && actions.Single() == state.FirstAidAction,
            "Later skills share the same manager and actions");
    }
}
