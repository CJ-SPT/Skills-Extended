using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace SkillsExtended.Skills.FirstAid.Patches;

internal class HealthEffectUseTimePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(
            typeof(HealthEffectsComponent),
            nameof(HealthEffectsComponent.UseTime)
        );
    }

    [PatchPostfix]
    public static void PostFix(ref float __result, HealthEffectsComponent __instance)
    {
        // A 25% faster animation takes 80% of the original time. Use the
        // same multiplier for both clocks so long surgeries stay in sync.
        __result /= SpeedMultiplier(__instance?.Item);
    }

    internal static float SpeedMultiplier(Item item)
    {
        // Dedicated hosts have no local player. Use the inventory owner's skills.
        if (SkillsExtendedPlugin.SkillData?.FirstAid?.Enabled != true
            || item?.Owner is not InventoryController inventory
            || inventory.Profile?.SkillsInfo is not SkillManager skills)
            return 1f;

        var bonus = skills.SkillsExtendedManager?.FirstAidItemSpeedBuff?.Value ?? 0f;
        return float.IsFinite(bonus) && bonus > 0f ? 1f + bonus : 1f;
    }
}

internal class SpawnPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(Player.MedsController),
            nameof(Player.MedsController.Spawn)
        );
    }

    [PatchPrefix]
    public static void PreFix(Player.MedsController __instance, ref float animationSpeed)
    {
        animationSpeed *= HealthEffectUseTimePatch.SpeedMultiplier(__instance?.Item);
    }
}
