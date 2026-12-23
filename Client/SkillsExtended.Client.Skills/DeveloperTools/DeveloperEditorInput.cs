using System;
using System.Reflection;
using System.Threading.Tasks;
using EFT;
using EFT.InputSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.DeveloperTools;

public sealed class DeveloperEditorAxesPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GamePlayerOwner), "TranslateAxes");
    [PatchPrefix]
    private static bool Prefix(GamePlayerOwner __instance, Il2CppStructArray<float> __0)
    {
        if (SkillsDeveloperEditor.Current?.IsOpen != true || __instance.Player?.IsYourPlayer != true) return true;
        __0.AsSpan().Clear(); return false;
    }
}
public sealed class DeveloperEditorCommandsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GamePlayerOwner), "TranslateCommand");
    [PatchPrefix]
    private static bool Prefix(GamePlayerOwner __instance, ref InputNode.ETranslateResult __result)
    {
        if (SkillsDeveloperEditor.Current?.IsOpen != true || __instance.Player?.IsYourPlayer != true) return true;
        __result = InputNode.ETranslateResult.BlockAll; return false;
    }
}
public sealed class DeveloperEditorConsoleCommands
{
    [SPTushonka.Reflection.Commands.ConsoleCommand("skills_editor", description: "Open the shared developer editor (enable Developer tools first)")]
    public static void Open() => SkillsDeveloperEditor.ToggleCurrent();
}

public sealed class DeveloperEditorInitPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GameWorld), nameof(GameWorld.InitLevel));
    [PatchPostfix]
    private static void Postfix(GameWorld __instance, ref Il2CppSystem.Threading.Tasks.Task __result) => __result = Complete(__result.AsManaged(), __instance).ToIl2Cpp();
    private static async Task Complete(Task pending, GameWorld world)
    {
        await pending;
        if (!world.GetComponent<SkillsDeveloperEditor>()) world.gameObject.AddComponent<SkillsDeveloperEditor>();
    }
}
