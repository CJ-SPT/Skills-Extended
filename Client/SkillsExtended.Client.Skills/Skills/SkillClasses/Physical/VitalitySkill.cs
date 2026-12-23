using EFT;
using EFT.HealthSystem;
using SkillsExtended.Extensions;

namespace SkillsExtended.Skills.SkillClasses.Physical;

public static class VitalitySkill
{
    internal static SkillManager.SkillAction[] GetActions(SkillManager skillManager)
    {
        return
        [
            skillManager.DamageTakenAction.Factor(skillManager.Settings.Vitality.DamageTakenAction),
            skillManager
                .HealthNegativeEffect.Where(effect => effect.TryCast<IBleeding>() != null)
                .Factor(skillManager.Settings.Vitality.HealthNegativeEffect),
        ];
    }

    internal static SkillManager.Buff[] GetBuffs(SkillManager skillManager)
    {
        var data = SkillsExtendedPlugin.SkillData.Vitality;

        return
        [
            skillManager.VitalityBuffBleedChanceRed.PerLevel(
                data.BuffBleedChanceRedPerLevel.NormalizeToPercentage()
            ),
            skillManager.VitalityBuffSurviobilityInc.PerLevel(
                data.BuffSurviobilityIncPerLevel.NormalizeToPercentage()
            ),
            skillManager.VitalityBuffRegeneration,
            skillManager.VitalityBuffBleedStop,
        ];
    }
}
