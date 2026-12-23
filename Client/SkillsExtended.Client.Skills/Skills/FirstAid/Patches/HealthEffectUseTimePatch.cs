using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.HealthSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.FirstAid.Patches;

internal class HealthEffectUseTimePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.DoMedEffect));
    }

    [PatchPostfix]
    public static void PostFix(Item item, IHealthEffect __result)
    {
        // UseTimeFor is inlined in DoMedEffect. Adjust just this treatment,
        // including the body-part multiplier, without changing the shared template.
        var effect = __result?.TryCast<ActiveHealthController.MedEffect>();
        if (effect == null || effect.WorkStateTime <= 0) return;
        var delta = effect.WorkStateTime * SpeedBonus(item);
        if (delta <= 0) return;
        effect.WorkStateTime -= delta;
        effect.WholeTime -= delta;
    }

    internal static float SpeedBonus(Item item)
    {
        if (!SkillsExtendedPlugin.SkillData.FirstAid.Enabled) return 0;
        // On headless hosts the owner can differ from the local player.
        var manager = item?.Owner?.TryCast<InventoryController>()?.Profile?.SkillsInfo?.TryCast<SkillManager>();
        return manager?.SkillsExtendedManager?.FirstAidItemSpeedBuff?.Value ?? 0;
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
        animationSpeed *= 1f + HealthEffectUseTimePatch.SpeedBonus(__instance?.Item);
    }
}
