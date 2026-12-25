using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SkillsExtended.Skills.Strength.Patches;

public class MovementContextSetSpeedLimitPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(MovementContext), nameof(MovementContext.RefreshObstacleRestrictions));

    [PatchPrefix]
    public static bool Prefix(MovementContext __instance)
    {
        // Obstacle callbacks can run before a body has a profile or during teardown.
        var player = __instance?._player;
        if (SkillsExtendedInfo.IsFikaHeadless || SkillsExtendedPlugin.SkillData?.Strength?.Enabled != true
            || !player || !player.IsYourPlayer
            || player.Profile?.Skills?.SkillsExtendedManager is not { } skills
            || __instance._enteredObstacles is not { } obstacles)
        {
            return true;
        }

        var conditions = EPhysicalCondition.None;
        var hasSwampSpeedLimit = false;
        foreach (var obstacle in obstacles)
        {
            if (!obstacle)
                continue;
            conditions |= obstacle.ConditionsMask;
            hasSwampSpeedLimit |= obstacle._hasSwampSpeedLimit;
        }

        if (skills.StrengthBushSpeedIncBuffElite.Value)
        {
            conditions &= ~(EPhysicalCondition.SprintDisabled | EPhysicalCondition.JumpDisabled);
        }

        __instance.SetPhysicalCondition(EPhysicalCondition.ProneDisabled,
            (conditions & EPhysicalCondition.ProneDisabled) != 0);
        __instance.SetPhysicalCondition(EPhysicalCondition.ProneMovementDisabled,
            (conditions & EPhysicalCondition.ProneMovementDisabled) != 0);
        __instance.SetPhysicalCondition(EPhysicalCondition.SprintDisabled,
            (conditions & EPhysicalCondition.SprintDisabled) != 0);
        __instance.SetPhysicalCondition(EPhysicalCondition.JumpDisabled,
            (conditions & EPhysicalCondition.JumpDisabled) != 0);

        if (__instance.PhysicalConditionIs(EPhysicalCondition.SprintDisabled))
        {
            __instance.EnableSprint(false);
        }

        if (hasSwampSpeedLimit && !skills.StrengthBushSpeedIncBuffElite.Value)
        {
            __instance.AddStateSpeedLimit(
                Mathf.Clamp01(0.2f * (1f + skills.StrengthBushSpeedIncBuff)),
                Player.ESpeedLimit.Swamp);
        }
        else
        {
            __instance.RemoveStateSpeedLimit(Player.ESpeedLimit.Swamp);
        }

        return false;
    }
}
