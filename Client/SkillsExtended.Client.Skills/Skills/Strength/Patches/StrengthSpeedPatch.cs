using System.Reflection;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.Strength.Patches;

internal class StrengthSpeedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(MovementContext), nameof(MovementContext.UpdateStrengthCurveCache));

    [PatchPostfix]
    public static void Postfix(MovementContext __instance)
    {
        var player = __instance._player;
        if (SkillsExtendedInfo.IsFikaHeadless || SkillsExtendedPlugin.SkillData?.Strength?.Enabled != true
            || !player || !player.IsYourPlayer
            || player.Profile?.Skills?.StrengthBuffSprintSpeedInc is not { } buff
            || !Singleton<GlobalConfiguration>.Instantiated)
            return;

        // EFT derives these two speeds from Strength level independently of the
        // displayed buff. Start at the level-zero endpoints to replace that growth.
        var config = Singleton<GlobalConfiguration>.Instance;
        var bonus = buff.Value;
        __instance.MaxSpeed = config.WalkSpeed.x * (1f + bonus);

        // SprintAcceleration adds 1 to this component after applying weight.
        // Keep EFT's separate sprint perk, inertia and speed limits intact.
        var sprint = config.SprintSpeed.x;
        __instance.SprintingSpeed = sprint + (1f + sprint) * bonus;
    }
}
