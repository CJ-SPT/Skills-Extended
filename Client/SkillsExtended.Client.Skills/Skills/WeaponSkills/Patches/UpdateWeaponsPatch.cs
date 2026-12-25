using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.Screens;
using HarmonyLib;
using SkillsExtended.Models;
using SkillsExtended.Utils;
using SPTushonka.Reflection.Patching;

namespace SkillsExtended.Skills.WeaponSkills.Patches;

internal class UpdateWeaponsPatch : ModulePatch
{
    private static readonly Dictionary<string, OrigWeaponValues> UsecOriginalWeaponValues = [];
    private static readonly Dictionary<string, OrigWeaponValues> EasternOriginalWeaponValues = [];
    private static int _screenVersion;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(MenuTaskBar), nameof(MenuTaskBar.OnScreenChanged));
    }

    [PatchPrefix]
    public static void Prefix(EEftScreenType eftScreenType)
    {
        var version = ++_screenVersion;
        if (SkillsExtendedPlugin.SkillData.NatoWeapons.Enabled)
            StaticManager.BeginCoroutine(UpdateWeapons(version, nato: true).ToIl2Cpp());
        if (SkillsExtendedPlugin.SkillData.EasternWeapons.Enabled)
            StaticManager.BeginCoroutine(UpdateWeapons(version, nato: false).ToIl2Cpp());
    }

    private static IEnumerator UpdateWeapons(int version, bool nato)
    {
        if (version != _screenVersion)
            yield break;

        var manager = GameUtils.GetSkillManager();
        if (manager?.SkillsExtendedManager is not { } extended)
            yield break;

        var side = GameUtils.IsScav() ? EPlayerSide.Savage : EPlayerSide.Usec;
        var inventory = GameUtils.GetProfile(side)?.Inventory;
        if (inventory?.AllRealPlayerItems is not { } items)
            yield break;

        var config = SkillsExtendedPlugin.SkillData;
        var family = nato ? config.NatoWeapons : config.EasternWeapons;
        var originals = nato ? UsecOriginalWeaponValues : EasternOriginalWeaponValues;
        var ergo = nato ? extended.UsecArSystemsErgoBuff : extended.BearAkSystemsErgoBuff;
        var recoil = nato ? extended.UsecArSystemsRecoilBuff : extended.BearAkSystemsRecoilBuff;

        // Trades and stash moves can mutate the live inventory between frames.
        // Finish enumerating it before the first yield and keep deduplication local.
        var weapons = items
            .Where(item => item != null && family.Weapons.Contains(item.TemplateId))
            .ToArray();
        var seen = new HashSet<string>();
        foreach (var item in weapons)
        {
            if (version != _screenVersion || manager != GameUtils.GetSkillManager()
                || inventory != GameUtils.GetProfile(side)?.Inventory)
                yield break;

            if (item.TryCast<Weapon>() is not { } weapon
                || weapon.Template is not { } template || !seen.Add(item.Id))
                continue;

            if (!originals.TryGetValue(item.TemplateId, out var original))
            {
                original = new OrigWeaponValues
                {
                    ergo = template.Ergonomics,
                    weaponUp = template.RecoilForceUp,
                    weaponBack = template.RecoilForceBack,
                };
                originals.Add(item.TemplateId, original);
#if DEBUG
                SkillsExtendedPlugin.Log.LogDebug(
                    $"original {weapon.LocalizedName()} ergo: {template.Ergonomics}, up {template.RecoilForceUp}, back {template.RecoilForceBack}"
                );
#endif
            }

            template.Ergonomics = original.ergo * (1 + ergo);
            template.RecoilForceUp = original.weaponUp * (1 - recoil);
            template.RecoilForceBack = original.weaponBack * (1 - recoil);

#if DEBUG
            SkillsExtendedPlugin.Log.LogDebug(
                $"New {weapon.LocalizedName()} ergo: {template.Ergonomics}, up {template.RecoilForceUp}, back {template.RecoilForceBack}"
            );
#endif
            yield return null;
        }
    }
}
