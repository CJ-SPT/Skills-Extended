using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using SkillsExtended.Hacking;
using SkillsExtended.Skills.Hacking;

internal static class PdaQuickSlotChecks
{
    public static void Run(Action<bool, string> check)
    {
        var pda = new Item { TemplateId = HackingIds.Pda };
        var other = new Item { TemplateId = "medkit" };
        foreach (var original in new[] { true, false })
        {
            var canBind = original;
            PdaBindingPatch.Postfix(pda, ref canBind);
            check(!canBind, "The PDA stays unbindable even when other mods permit it");
            canBind = original;
            PdaBindingPatch.Postfix(other, ref canBind);
            check(canBind == original, "Other items keep their original binding rules");
        }

        var player = new Player();
        var panel = player.InventoryController.FastAccess;
        panel.BoundItems[EBoundItem.Item4] = pda;
        panel.BoundItems[EBoundItem.Item5] = other;
        var replies = new List<Result<IHandsController>>();
        check(!PdaQuickSlotPatch.Prefix(player, EBoundItem.Item4, replies.Add)
            && replies.Count == 1 && replies[0].Value == null && !string.IsNullOrEmpty(replies[0].Error),
            "An old PDA binding fails once before starting a hands transition");
        check(!PdaQuickSlotPatch.Prefix(player, EBoundItem.Item4, null),
            "A missing completion callback cannot bypass the PDA guard");
        check(PdaQuickSlotPatch.Prefix(player, EBoundItem.Item5, replies.Add)
            && PdaQuickSlotPatch.Prefix(player, EBoundItem.Item6, replies.Add) && replies.Count == 1,
            "Ordinary and empty slots keep native handling");
    }
}

namespace Comfort.Common
{
    public delegate void Callback<T>(Result<T> result);
    public readonly record struct Result<T>(T Value, string Error);
}
