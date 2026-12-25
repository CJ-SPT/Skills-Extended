using System.Reflection;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace SkillsExtended.Skills.Strength.Patches;

// Both 4.1 getters interpolate speed using Strength level independently of
// the displayed buff. Use their level-zero endpoints to replace that growth.
internal class StrengthWalkSpeedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.PropertyGetter(typeof(MovementContext), nameof(MovementContext.MaxSpeed));

    internal static bool TryGetBonus(Player player, out float bonus)
    {
        bonus = 0f;
        if (SkillsExtendedInfo.IsFikaHeadless || SkillsExtendedPlugin.SkillData?.Strength?.Enabled != true
            || !player || !player.IsYourPlayer || !Singleton<GlobalConfiguration>.Instantiated
            || player.Profile?.Skills?.StrengthBuffSprintSpeedInc is not { } buff)
            return false;

        bonus = buff.Value;
        return true;
    }

    [PatchPrefix]
    public static bool Prefix(Player ____player, ref float __result)
    {
        if (!TryGetBonus(____player, out var bonus)) return true;
        __result = Singleton<GlobalConfiguration>.Instance.WalkSpeed.x * (1f + bonus);
        return false;
    }
}

internal class StrengthSprintSpeedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.PropertyGetter(typeof(MovementContext), nameof(MovementContext.SprintingSpeed));

    [PatchPrefix]
    public static bool Prefix(Player ____player, ref float __result)
    {
        if (!StrengthWalkSpeedPatch.TryGetBonus(____player, out var bonus)) return true;
        // SprintAcceleration adds one after applying weight to this component.
        var sprint = Singleton<GlobalConfiguration>.Instance.SprintSpeed.x;
        __result = sprint + (1f + sprint) * bonus;
        return false;
    }
}
