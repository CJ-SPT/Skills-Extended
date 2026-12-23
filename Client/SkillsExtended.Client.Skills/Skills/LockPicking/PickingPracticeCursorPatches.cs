using System.Reflection;
using System.Collections.Generic;
using EFT;
using SkillsExtended.Skills.Hacking;
using EFT.InputSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.LockPicking;

internal static class PickingPracticeCursor
{
    internal static bool Active => LockPickingGame.Current && !LockPickingGame.Current.InRaid;
    private static readonly Dictionary<InputManager, ECursorResult> NativeDecisions = new();

    internal static void Override(InputManager manager, ref ECursorResult result)
    {
        if (!LockPickingGame.Current && !ElectronicsCursor.WantsPointer)
        {
            NativeDecisions.Remove(manager);
            return;
        }
        NativeDecisions[manager] = result;
        result = LockPickingGame.Current ? ECursorResult.LockCursor : ECursorResult.ShowCursor;
    }

    internal static void Release()
    {
        // InputManager.Update uses the previous dispatch's cached decision. Restore
        // the menu's last result before restoring the pointer, avoiding one extra
        // lock/unlock frame when returning from the puzzle to setup.
        foreach (var pair in NativeDecisions)
            if (pair.Key) pair.Key._shouldLockCursor = pair.Value;
        NativeDecisions.Clear();
    }
}

// PlayerOwner.ShouldLockCursor shares a native body with unrelated getters.
internal sealed class PickingPracticeDispatchPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(InputManager), "Update");

    [PatchPrefix]
    public static void Prefix(InputManager __instance)
    {
        var result = __instance._shouldLockCursor;
        PickingPracticeCursor.Override(__instance, ref result);
        __instance._shouldLockCursor = result;
    }
}

// Also cover the opening frame's cached decision and force-show events. Correct
// the request before EFT shows/unlocks/warps the pointer, rather than fighting it
// in LateUpdate after relative mouse input has already been sampled.
internal sealed class PickingPracticeVisibilityPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ClientApplicationInitOperation), "CursorVisibilityChangedHandler");

    [PatchPrefix]
    public static void Prefix(ref bool __0)
    {
        if (LockPickingGame.Current) __0 = false;
        else if (ElectronicsCursor.WantsPointer) __0 = true;
    }
}
