using System.Linq;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.Trading;
using HarmonyLib;
using SkillsExtended.Utils;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SkillsExtended.Skills.SilentOps.Patches;

public class GetBarterPricePatch : ModulePatch
{
    public static Item Selecteditem;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Assortment), nameof(Assortment.GetBarterPrice),
            [typeof(Il2CppReferenceArray<Item>)]);
    }

    [PatchPostfix]
    private static void Postfix(Assortment __instance, ref Il2CppSystem.Nullable<Trader.ItemPrice> __result,
        Il2CppReferenceArray<Item> items)
    {
        Selecteditem = __instance.SelectedItem;
        if (!SkillsExtendedPlugin.SkillData.SilentOps.Enabled || __result?.HasValue != true ||
            items == null || items.Length == 0 || !items.All(item => item.TryCast<Silencer>() != null)) return;

        var skills = GameUtils.GetSkillManager()?.SkillsExtendedManager;
        if (skills == null) return;
        var price = __result.Value;
        var amount = Mathf.CeilToInt(price.Amount * (1f - skills.SilentOpsSilencerCostRedBuff));
        __result = new Trader.ItemPrice(price.CurrencyId, amount);
    }
}

public class RequiredItemsCountPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertyGetter(typeof(Requisite), nameof(Requisite.RequiredItemsCount));
    }

    [PatchPostfix]
    private static void Postfix(ref int __result)
    {
        if (
            !SkillsExtendedPlugin.SkillData.SilentOps.Enabled
            || GetBarterPricePatch.Selecteditem?.TryCast<Silencer>() == null
        )
        {
            return;
        }

        var bonus =
            1f - GameUtils.GetSkillManager()!.SkillsExtendedManager.SilentOpsSilencerCostRedBuff;

        __result = (int)Mathf.Ceil(__result * bonus);
    }
}
