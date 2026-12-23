using EFT;
using EFT.HealthSystem;
using SkillsExtended.Extensions;

namespace SkillsExtended.Skills.SkillClasses.Physical;

public static class ImmunitySkill
{
    internal static SkillManager.SkillAction[] GetActions(SkillManager skillManager)
    {
        return
        [
            skillManager
                .HealthNegativeEffect.Where(effect => effect.TryCast<IIntoxication>() != null)
                .Factor(skillManager.Settings.Immunity.HealthNegativeEffect),
            skillManager.StimulatorNegativeBuff.Factor(
                skillManager.Settings.Immunity.StimulatorNegativeBuff
            ),
        ];
    }

    internal static SkillManager.Buff[] GetBuffs(SkillManager skillManager)
    {
        var data = SkillsExtendedPlugin.SkillData.Immunity;

        return
        [
            skillManager.ImmunityMiscEffects.PerLevel(
                data.MiscEffectsPerLevel.NormalizeToPercentage()
            ),
            skillManager.ImmunityPoisonBuff.PerLevel(
                data.PoisonBuffPerLevel.NormalizeToPercentage()
            ),
            skillManager.ImmunityPainKiller.PerLevel(
                data.PainKillerPerLevel.NormalizeToPercentage()
            ),
            skillManager
                .ImmunityAvoidPoisonChance.Default(0f)
                .Elite(data.AvoidPoisonChanceElite.NormalizeToPercentage()),
            skillManager
                .ImmunityAvoidMiscEffectsChance.Default(0f)
                .Elite(data.AvoidMiscEffectsChanceElite.NormalizeToPercentage()),
        ];
    }
}
