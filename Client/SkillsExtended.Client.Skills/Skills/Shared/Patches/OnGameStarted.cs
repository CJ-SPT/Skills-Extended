using System.Reflection;
using EFT;
using EFT.Interactive;
using HarmonyLib;
using SkillsExtended.Skills.LockPicking;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.Shared.Patches;

internal class OnGameStartedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));
    }

    [PatchPostfix]
    private static void Postfix(GameWorld __instance)
    {
        if (SkillsExtendedInfo.IsFikaHeadless || __instance.TryCast<HideoutGameWorld>() != null)
            return;

        if (!__instance.GetComponent<RaidXp>())
            __instance.gameObject.AddComponent<RaidXp>();

        FixDoors();

#if DEBUG
        SkillsExtendedPlugin.Log.LogDebug($"Player map id: {__instance.LocationId}");
        LogMissingDoors(__instance);
#endif
    }

    private static void FixDoors()
    {
        var doors =
            LocationScene.GetAllObjectsAndWhenISayAllIActuallyMeanIt<WorldInteractiveObject>();

        foreach (var door in doors)
        {
            // Fix Military checkpoint key because BSG cant assign a key to doors
            if (door.Id != "door_custom_multiScene_00000")
            {
                continue;
            }

            door.KeyId = "5913915886f774123603c392";
            break;
        }
    }

    private static void LogMissingDoors(GameWorld gameWorld)
    {
        foreach (
            var interactableObj in LocationScene.GetAllObjectsAndWhenISayAllIActuallyMeanIt<WorldInteractiveObject>()
        )
        {
            if (interactableObj.KeyId is null || interactableObj.KeyId == string.Empty)
            {
                continue;
            }

            var doorLevel = LockPickingHelpers.GetLevelForDoor(
                gameWorld.LocationId,
                interactableObj.KeyId
            );

            if (doorLevel != -1)
            {
                continue;
            }

            var logMessage = SkillsExtendedPlugin.Keys.KeyLocale.TryGetValue(
                interactableObj.KeyId,
                out var name
            )
                ? $"Door ID: {interactableObj.Id} KeyID: {interactableObj.KeyId} Key Name: {name}"
                : $"Door ID: {interactableObj.Id} KeyID: {interactableObj.KeyId}";

            SkillsExtendedPlugin.Log.LogError(logMessage);
        }
    }
}
