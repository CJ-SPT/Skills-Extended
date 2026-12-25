using System.Reflection;
using EFT;
using HarmonyLib;
using SkillsExtended.Skills.LockPicking;
using SPT.Reflection.Patching;

namespace SkillsExtended.Skills.FirstAid.Patches;

internal class CanWalkPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(typeof(MovementContext), nameof(MovementContext.CanWalk));
    }

    [PatchPostfix]
    public static void PostFix(MovementContext __instance, Player ____player, ref bool __result)
    {
        if (SkillsExtendedInfo.IsFikaHeadless || !____player || !____player.IsYourPlayer)
            return;

        if (LockPickingGame.Current && LockPickingGame.Current.InRaid)
        {
            __result = false;
            return;
        }

        if (SkillsExtendedPlugin.SkillData?.FirstAid?.Enabled != true
            || ____player.Profile?.Skills?.SkillsExtendedManager?.FirstAidMovementSpeedBuffElite?.Value != true)
            return;

        __result = __instance.ObstacleCollisionFacade.CanMove();
    }
}
