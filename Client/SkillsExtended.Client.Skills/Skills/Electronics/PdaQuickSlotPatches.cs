using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SkillsExtended.Hacking;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.Hacking;

// Use Items Anywhere permits miscellaneous items in additional inventory slots.
// The PDA has no hands controller. Keep it available for door and receiver actions.
internal sealed class PdaBindingPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(InventoryController), nameof(InventoryController.IsAtBindablePlace));

    [PatchPostfix]
    [HarmonyAfter(["com.cj.useFromAnywhere"])]
    internal static void Postfix(Item __0, ref bool __result)
    {
        if (__result && __0?.TemplateId == HackingIds.Pda)
            __result = false;
    }
}

internal sealed class PdaQuickSlotPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(Player), nameof(Player.SetQuickSlotItem));

    [PatchPrefix]
    internal static bool Prefix(Player __instance, EBoundItem __0, Callback<IHandsController> __1)
    {
        // Profiles can already contain a PDA binding. Reject it before the
        // hands transition and complete the request so the input owner can reset.
        var item = __instance.InventoryController?.FastAccess?.GetBoundItem(__0);
        if (item?.TemplateId != HackingIds.Pda)
            return true;

        __1?.Invoke(new Result<IHandsController>(null, LocalizedText.Get("SkillsExtended.Pda.InventoryOnly")));
        return false;
    }
}
