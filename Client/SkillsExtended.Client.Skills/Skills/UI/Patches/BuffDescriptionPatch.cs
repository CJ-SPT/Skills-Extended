using System.Reflection;
using EFT;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.UI.Patches;

internal class BuffDescriptionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(BuffIcon), nameof(BuffIcon.GetBuffDescription));

    [PatchPrefix]
    public static bool Prefix(SkillManager.Buff buff, ref string __result)
    {
        if (buff == null || !BuffIdentifiers.Names.TryGetValue(buff.Id, out var key))
            return true;

        // Resolve on each refresh so level changes and locale switches are visible.
        __result = buff.TryCast<SkillManager.FloatBuff>() is { } numeric
            ? LocalizedText.Get(key, numeric.Value)
            : LocalizedText.Get(key);
        return false;
    }
}
