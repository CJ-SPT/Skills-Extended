using System.Reflection;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using EFT.Quests;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.UI.Patches;

internal class BuffIconShowPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BuffIcon), nameof(BuffIcon.Show));
    }

    [PatchPostfix]
    public static void Postfix(BuffIcon __instance, SkillManager.Buff buff)
    {
        if (!__instance._icon || buff == null)
            return;

        if ((int)buff.Id >= 1031 && (int)buff.Id <= 1033)
        {
            __instance._icon.sprite = Signals.SignalsAssets.Icon();
            return;
        }
        if ((int)buff.Id >= 1028 && (int)buff.Id <= 1030)
        {
            __instance._icon.sprite = Hacking.HackingView.Icon(
                (int)buff.Id == 1028 ? "heart-pulse"
                : (int)buff.Id == 1029 ? "zap"
                : "database"
            );
            return;
        }

        var staticIcons = EFTHardSettings.Instance.StaticIcons;

        switch (buff.Id)
        {
            case ExtendedBuffId.FirstAidHealingSpeed:
                __instance._icon.sprite = staticIcons.HealEffectSprites.GetValueOrDefault(
                    EHealthFactorType.Energy
                );
                break;
            case ExtendedBuffId.FirstAidResourceCost:
                __instance._icon.sprite = staticIcons.HealEffectSprites.GetValueOrDefault(
                    EHealthFactorType.Health
                );
                break;
            case ExtendedBuffId.FirstAidMovementSpeedElite:
                __instance._icon.sprite = staticIcons.BuffIdSprites.GetValueOrDefault(
                    EBuffId.StressBerserk
                );
                break;
            case ExtendedBuffId.FieldMedicineSkillCap:
                __instance._icon.sprite = staticIcons.StimulatorBuffSprites.GetValueOrDefault(
                    EStimulatorBuffType.SkillRate
                );
                break;
            case ExtendedBuffId.FieldMedicineDurationBonus:
                __instance._icon.sprite = staticIcons.StimulatorBuffSprites.GetValueOrDefault(
                    EStimulatorBuffType.StaminaRate
                );
                break;
            case ExtendedBuffId.FieldMedicineChanceBonus:
                __instance._icon.sprite = staticIcons.ItemAttributeSprites.GetValueOrDefault(
                    EItemAttributeId.MoneySum
                );
                break;
            case ExtendedBuffId.UsecArSystemsErgo:
            case ExtendedBuffId.BearAkSystemsErgo:
                __instance._icon.sprite = staticIcons.BuffIdSprites.GetValueOrDefault(
                    EBuffId.WeaponErgonomicsBuff
                );
                break;
            case ExtendedBuffId.UsecArSystemsRecoil:
            case ExtendedBuffId.BearAkSystemsRecoil:
                __instance._icon.sprite = staticIcons.BuffIdSprites.GetValueOrDefault(
                    EBuffId.WeaponRecoilBuff
                );
                break;
            case ExtendedBuffId.LockpickingTimeIncrease:
                __instance._icon.sprite = staticIcons.BuffIdSprites.GetValueOrDefault(
                    EBuffId.CraftingContinueTimeReduce
                );
                break;
            case ExtendedBuffId.LockpickingForgivenessAngle:
                __instance._icon.sprite = staticIcons.BuffIdSprites.GetValueOrDefault(
                    EBuffId.HideoutExtraSlots
                );
                break;
            case ExtendedBuffId.LockpickingUseElite:
                __instance._icon.sprite = staticIcons.ItemAttributeSprites.GetValueOrDefault(
                    EItemAttributeId.KeyUses
                );
                break;
            case ExtendedBuffId.SilentOpsIncMeleeSpeed:
                __instance._icon.sprite = staticIcons.DamageEffectSprites.GetValueOrDefault(
                    EDamageEffectType.Contusion
                );
                break;
            case ExtendedBuffId.SilentOpsRedVolume:
                __instance._icon.sprite = staticIcons.BuffIdSprites.GetValueOrDefault(
                    EBuffId.CovertMovementSoundVolume
                );
                break;
            case ExtendedBuffId.SilentOpsSilencerCostRed:
                __instance._icon.sprite = staticIcons.ItemAttributeSprites.GetValueOrDefault(
                    EItemAttributeId.Loudness
                );
                break;
            case ExtendedBuffId.StrengthColliderSpeedBuff:
            case ExtendedBuffId.StrengthColliderSpeedBuffElite:
                __instance._icon.sprite = staticIcons.BuffIdSprites.GetValueOrDefault(
                    EBuffId.StrengthBuffSprintSpeedInc
                );
                break;
            case ExtendedBuffId.ShadowConnectionsScavCooldownTimeDec:
            case ExtendedBuffId.ShadowConnectionsScavCooldownTimeElite:
                __instance._icon.sprite = staticIcons.BuffIdSprites.GetValueOrDefault(
                    EBuffId.CharismaFenceRepPenaltyReduction
                );
                break;
            case ExtendedBuffId.ShadowConnectionsCultistCircleReturnTimeDec:
                __instance._icon.sprite = staticIcons.BuffIdSprites.GetValueOrDefault(
                    EBuffId.CovertMovementSpeed
                );
                break;
            case ExtendedBuffId.ScavGenerateAsCultistChance:
                __instance._icon.sprite = SkillIcons.Load("CultistBuffIcon.png");
                break;
            case ExtendedBuffId.UsecNegotiationsPeacekeeperTraderCostDec:
            case ExtendedBuffId.UsecNegotiationsAllTraderCostDec:
            case ExtendedBuffId.BearRawPowerPraporTraderCostDec:
            case ExtendedBuffId.BearRawPowerAllTraderCostDec:
                __instance._icon.sprite = staticIcons.BarterSign;
                break;
            case ExtendedBuffId.UsecNegotiationRewardMoneyInc:
                __instance._icon.sprite = staticIcons.CurrencyTypeSmallSprites.GetValueOrDefault(
                    ECurrencyType.RUB
                );
                break;
            case ExtendedBuffId.BearRawPowerQuestRewardExpInc:
                __instance._icon.sprite = staticIcons.QuestIconTypeSprites.GetValueOrDefault(
                    EQuestIconType.Levelling
                );
                break;
        }

        __instance.UpdateBuff();
    }
}
