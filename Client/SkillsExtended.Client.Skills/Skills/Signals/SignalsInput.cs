using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.InputSystem;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.Signals;

public class SignalsInventoryActionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(
            typeof(ItemUiContext),
            nameof(ItemUiContext.GetItemContextInteractions),
            new[] { typeof(ItemContext) }
        );

    [PatchPostfix]
    private static void Postfix(ItemContext __0, ContextInteractions<EItemInfoButton> __result)
    {
        var itemContext = __0;
        if (
            !(
                SignalsRuntime.Instance?.Manifest?.Config?.Enabled
                ?? SkillsExtendedPlugin.SkillData?.SignalsIntelligence.Enabled
                ?? false
            )
        )
            return;
        if (
            itemContext?.Item?.TemplateId != SkillsExtended.Hacking.HackingIds.Pda
            || !SignalsRuntime.Instance
        )
            return;
        __result.AddDynamicInteraction(
            "skills-signals",
            LocalizedText.Get("SkillsExtended.SignalsInput.OpenReceiver"),
            (Action)(() => SignalsRuntime.Instance?.Open()),
            null, null,
            null
        );
    }
}

public class SignalsAxesPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(GamePlayerOwner), "TranslateAxes");

    [PatchPrefix]
    private static bool Prefix(GamePlayerOwner __instance, Il2CppStructArray<float> __0)
    {
        var view = SignalsView.Current;
        if (!view || !view.InRaid || !__instance.Player.IsYourPlayer)
            return true;
        var moving = __0.Length >= 2 && (Math.Abs(__0[0]) > .01f || Math.Abs(__0[1]) > .01f);
        __0.AsSpan().Clear();
        if (moving)
            view.Close();
        return false;
    }
}

public class SignalsCommandsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(GamePlayerOwner), "TranslateCommand");

    [PatchPrefix]
    private static bool Prefix(
        GamePlayerOwner __instance,
        ECommand __0,
        ref InputNode.ETranslateResult __result
    )
    {
        var view = SignalsView.Current;
        if (!view || !view.InRaid || !__instance.Player.IsYourPlayer)
            return true;
        if (
            __0 == ECommand.Escape
            || __0 == ECommand.Jump
            || __0 == ECommand.ToggleSprinting
            || __0 == ECommand.ToggleDuck
            || __0 == ECommand.ToggleProne
        )
            view.Close();
        __result = InputNode.ETranslateResult.BlockAll;
        return false;
    }
}
