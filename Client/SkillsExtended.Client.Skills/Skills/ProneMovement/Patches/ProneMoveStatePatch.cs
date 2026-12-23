using System.Reflection;
using EFT;
using HarmonyLib;
using SkillsExtended.Config.Skills;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SkillsExtended.Skills.ProneMovement.Patches;

public class ProneMoveStatePatch : ModulePatch
{
    private static ProneMovementData ProneData => SkillsExtendedPlugin.SkillData.ProneMovement;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.SetCharacterMovementSpeed));
    }

    [PatchPrefix]
    [HarmonyAfter(["RealismMod"])]
    private static void Prefix(MovementContext __instance, ref float characterMovementSpeed)
    {
        if (!ProneData.Enabled || characterMovementSpeed <= 0f ||
            __instance.CurrentState?.TryCast<ProneMovePlayerState>() == null)
            return;
        var player = __instance._player;
        if (player == null || !player.IsYourPlayer) return;
        characterMovementSpeed *= 1f + player.Skills.ProneMovementSpeed;
        if (!player.Skills.ProneMovement.IsEliteLevel)
            player.ExecuteSkill(() => player.Skills.ProneAction.Complete(ProneData.XpPerAction));
    }
}

public class ProneMoveVolumePatch : ModulePatch
{
    private static ProneMovementData proneData => SkillsExtendedPlugin.SkillData.ProneMovement;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(
            typeof(MovementContext),
            nameof(MovementContext.CovertMovementVolume)
        );
    }

    [PatchPostfix]
    private static void Postfix(MovementContext __instance, ref float __result)
    {
        if (!proneData.Enabled)
            return;
        if (__instance.CurrentState?.TryCast<ProneMovePlayerState>() == null)
            return;

        var player = __instance._player;

        if (!player.IsYourPlayer)
            return;

        var buff = player.Skills.ProneMovementVolume;
        var bonus = 1f - buff;

#if DEBUG
        Logger.LogDebug($"Original Prone volume: {__result}");
        Logger.LogDebug($"Updated Prone volume: {__result * bonus}");
#endif
        __result *= Mathf.Clamp01(bonus);
    }
}
