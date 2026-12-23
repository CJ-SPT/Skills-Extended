using System.Linq;
using System.Runtime.CompilerServices;
using EFT;

namespace SkillsExtended;

// The IL2CPP SkillManager cannot be extended with new managed fields.
// Keep the extra state on the managed wrapper, and find skills by stable ID.
public static class ExtendedSkills
{
    private static readonly ConditionalWeakTable<SkillManager, SkillsExtendedManager> Managers = new();

    private static Config.SkillsConfig _config;

    public static void Attach(this SkillManager manager, Config.SkillsConfig config)
    {
        _config = config;
        Managers.AddOrUpdate(manager, new SkillsExtendedManager(manager, config));
    }

    private static SkillsExtendedManager Get(SkillManager manager)
    {
        if (Managers.TryGetValue(manager, out var state)) return state;
        if (_config == null || manager.Skills == null) return null;
        return Managers.GetValue(manager, m => new SkillsExtendedManager(m, _config, m.Skills.ToArray()));
    }

    extension(SkillManager manager)
    {
        public SkillsExtendedManager SkillsExtendedManager =>
            Get(manager);

        public Skill FirstAid => Find(manager, ESkillId.FirstAid);
        public Skill FieldMedicine => Find(manager, ESkillId.FieldMedicine);
        public Skill SilentOps => Find(manager, ESkillId.SilentOps);
        public Skill Shadowconnections => Find(manager, ESkillId.Shadowconnections);
    }

    private static Skill Find(SkillManager manager, ESkillId id) =>
        manager.Skills?.FirstOrDefault(skill => skill != null && skill.Id == id);
}

public partial class SkillsExtendedManager
{
    // IL2CPP may recreate a managed wrapper after collection. Rebind to the
    // existing native actions and buffs so progress still reaches this player.
    internal SkillsExtendedManager(SkillManager manager, Config.SkillsConfig data, Skill[] skills)
        : this(manager, data)
    {
        var buffs = skills.Where(skill => skill?.Buffs != null)
            .SelectMany(skill => skill.Buffs).Where(buff => buff != null && (int)buff.Id >= 1000)
            .ToLookup(buff => buff.Id);

        T Bind<T>(T fallback) where T : SkillManager.Buff =>
            buffs[fallback.Id].FirstOrDefault()?.TryCast<T>() ?? fallback;

        SkillManager.SkillAction Action(ESkillId id, int index, SkillManager.SkillAction fallback)
        {
            var actions = skills.FirstOrDefault(skill => skill != null && skill.Id == id)?.Actions;
            return actions != null && index < actions.Length ? actions[index] : fallback;
        }

        FirstAidItemSpeedBuff = Bind(FirstAidItemSpeedBuff);
        FirstAidResourceCostBuff = Bind(FirstAidResourceCostBuff);
        FirstAidMovementSpeedBuffElite = Bind(FirstAidMovementSpeedBuffElite);
        FieldMedicineSkillCap = Bind(FieldMedicineSkillCap);
        FieldMedicineDurationBonus = Bind(FieldMedicineDurationBonus);
        FieldMedicineChanceBonus = Bind(FieldMedicineChanceBonus);
        UsecArSystemsErgoBuff = Bind(UsecArSystemsErgoBuff);
        UsecArSystemsRecoilBuff = Bind(UsecArSystemsRecoilBuff);
        BearAkSystemsErgoBuff = Bind(BearAkSystemsErgoBuff);
        BearAkSystemsRecoilBuff = Bind(BearAkSystemsRecoilBuff);
        LockPickingTimeBuff = Bind(LockPickingTimeBuff);
        LockPickingForgiveness = Bind(LockPickingForgiveness);
        LockPickingUseBuffElite = Bind(LockPickingUseBuffElite);
        SilentOpsIncMeleeSpeedBuff = Bind(SilentOpsIncMeleeSpeedBuff);
        SilentOpsReduceVolumeBuff = Bind(SilentOpsReduceVolumeBuff);
        SilentOpsSilencerCostRedBuff = Bind(SilentOpsSilencerCostRedBuff);
        StrengthBushSpeedIncBuff = Bind(StrengthBushSpeedIncBuff);
        StrengthBushSpeedIncBuffElite = Bind(StrengthBushSpeedIncBuffElite);
        ScavCooldownTimeReductionBuff = Bind(ScavCooldownTimeReductionBuff);
        CultistCircleReturnTimeReductionBuff = Bind(CultistCircleReturnTimeReductionBuff);
        ScavCooldownTimeReductionEliteBuff = Bind(ScavCooldownTimeReductionEliteBuff);
        ScavGenerateAsCultistChance = Bind(ScavGenerateAsCultistChance);
        BearRawPowerPraporTraderCostDec = Bind(BearRawPowerPraporTraderCostDec);
        BearRawPowerQuestRewardExpInc = Bind(BearRawPowerQuestRewardExpInc);
        BearRawPowerAllTraderCostDec = Bind(BearRawPowerAllTraderCostDec);
        UsecNegotiationsPeacekeeperTraderCostDec = Bind(UsecNegotiationsPeacekeeperTraderCostDec);
        UsecNegotiationRewardMoneyInc = Bind(UsecNegotiationRewardMoneyInc);
        UsecNegotiationsAllTraderCostDec = Bind(UsecNegotiationsAllTraderCostDec);

        FirstAidAction = Action(ESkillId.FirstAid, 0, FirstAidAction);
        FieldMedicineAction = Action(ESkillId.FieldMedicine, 0, FieldMedicineAction);
        UsecRifleAction = Action(ESkillId.UsecArsystems, 0, UsecRifleAction);
        BearRifleAction = Action(ESkillId.BearAksystems, 0, BearRifleAction);
        LockPickAction = Action(ESkillId.Lockpicking, 0, LockPickAction);
        SilentOpsMeleeAction = Action(ESkillId.SilentOps, 0, SilentOpsMeleeAction);
        SilentOpsGunAction = Action(ESkillId.SilentOps, 1, SilentOpsGunAction);
        ShadowConnectionsKillAction = Action(ESkillId.Shadowconnections, 0, ShadowConnectionsKillAction);
        BearRawPowerKillAction = Action(ESkillId.BearRawpower, 0, BearRawPowerKillAction);
        UsecNegotiationsKillAction = Action(ESkillId.UsecNegotiations, 0, UsecNegotiationsKillAction);
    }
}
