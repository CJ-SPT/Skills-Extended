using System.Reflection;
using EFT;
using HarmonyLib;
using SkillsExtended.Skills.LockPicking;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.FirstAid.Patches;

internal class CanWalkPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(typeof(MovementContext), nameof(MovementContext.CanWalk));
    }

    [PatchPostfix]
    public static void PostFix(MovementContext __instance, ref bool __result)
    {
        var player = __instance._player;
        if (SkillsExtendedInfo.IsFikaHeadless || !player || !player.IsYourPlayer)
            return;

        if (LockPickingGame.Current && LockPickingGame.Current.InRaid)
        {
            __result = false;
            return;
        }

        if (SkillsExtendedPlugin.SkillData?.FirstAid?.Enabled != true
            || player.Profile?.Skills?.SkillsExtendedManager?.FirstAidMovementSpeedBuffElite?.Value != true)
            return;

        __result = __instance.ObstacleCollisionFacade.CanMove();
    }
}
