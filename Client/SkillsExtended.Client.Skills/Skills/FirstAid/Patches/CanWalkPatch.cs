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
        if (!__instance._player.IsYourPlayer)
            return;

        if (LockPickingGame.Current && LockPickingGame.Current.InRaid)
        {
            __result = false;
            return;
        }

        var skillMgrExt = __instance._player.Skills.SkillsExtendedManager;
        var skillData = SkillsExtendedPlugin.SkillData.FirstAid;

        if (!skillData.Enabled)
            return;
        if (!skillMgrExt.FirstAidMovementSpeedBuffElite)
            return;

        __result = __instance.ObstacleCollisionFacade.CanMove();
    }
}
