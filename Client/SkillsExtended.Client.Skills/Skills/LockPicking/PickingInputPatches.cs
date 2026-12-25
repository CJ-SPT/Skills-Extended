using System.Reflection;
using EFT;
using EFT.InputSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.LockPicking;

public class PickingAxesPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(GamePlayerOwner), "TranslateAxes");

    [PatchPrefix]
    public static bool Prefix(GamePlayerOwner __instance, Il2CppStructArray<float> __0)
    {
        var view = LockPickingGame.Current;
        if (!view || !view.InRaid || !__instance.Player.IsYourPlayer)
            return true;
        // The puzzle reads raw keys. Translated movement can include a rebound
        // shortcut or a trailing axis after releasing A in toggle mode.
        __0.AsSpan().Clear();
        return false;
    }
}

public class PickingCommandsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(GamePlayerOwner), "TranslateCommand");

    [PatchPrefix]
    public static bool Prefix(
        GamePlayerOwner __instance,
        ECommand __0,
        ref InputNode.ETranslateResult __result
    )
    {
        var view = LockPickingGame.Current;
        if (!view || !view.InRaid || !__instance.Player.IsYourPlayer)
            return true;
        // Shift is both fine control and sprint. Only Escape dismisses the
        // window by command. PickingRuntime still interrupts displacement and hits.
        if (__0 == ECommand.Escape)
            view.Abort();
        __result = InputNode.ETranslateResult.BlockAll;
        return false;
    }
}
