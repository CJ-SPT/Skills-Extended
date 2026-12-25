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
        var speed = SpeedMultiplier(item);
        if (speed == 1f) return;
        // A 25% faster animation takes 80% of the original time. Subtracting
        // 25% instead ends long treatments before the animation can finish.
        var workTime = effect.WorkStateTime / speed;
        effect.WholeTime -= effect.WorkStateTime - workTime;
        effect.WorkStateTime = workTime;
    }

    internal static float SpeedMultiplier(Item item)
    {
        if (!SkillsExtendedPlugin.SkillData.FirstAid.Enabled) return 1f;
        // On headless hosts the owner can differ from the local player.
        var manager = item?.Owner?.TryCast<InventoryController>()?.Profile?.SkillsInfo?.TryCast<SkillManager>();
        var bonus = manager?.SkillsExtendedManager?.FirstAidItemSpeedBuff?.Value ?? 0;
        return float.IsFinite(bonus) && bonus > 0 ? 1f + bonus : 1f;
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
