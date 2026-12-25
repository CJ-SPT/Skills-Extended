using System.Collections;
using EFT;
using EFT.InventoryLogic;
using SkillsExtended;
using SkillsExtended.Config;
using SkillsExtended.Skills.WeaponSkills.Patches;
using SkillsExtended.Utils;

internal static class WeaponUpdateChecks
{
    public static void Run(Action<bool, string> check)
    {
        var previousConfig = SkillsExtendedPlugin.SkillData;
        var previousProfile = GameUtils.Profile;
        var previousSkills = GameUtils.SkillManager;
        try
        {
            var config = SkillsExtendedPlugin.SkillData = new SkillsConfig
            {
                NatoWeapons = new() { Enabled = true, Weapons = ["nato"] },
                EasternWeapons = new() { Enabled = true, Weapons = ["eastern"] },
            };
            var profile = GameUtils.Profile = new Profile();
            var skills = GameUtils.SkillManager = profile.Skills;
            var extended = skills.SkillsExtendedManager = new(skills, config);
            extended.UsecArSystemsErgoBuff.Value = 0.25f;
            extended.UsecArSystemsRecoilBuff.Value = 0.5f;
            extended.BearAkSystemsErgoBuff.Value = 0.5f;
            extended.BearAkSystemsRecoilBuff.Value = 0.25f;

            var inventory = profile.Inventory.AllRealPlayerItems;
            Weapon Add(string family, string id)
            {
                var weapon = new Weapon { Id = id, TemplateId = family };
                inventory.Add(weapon);
                return weapon;
            }
            var nato = Add("nato", "1");
            var eastern = Add("eastern", "2");
            var secondNato = Add("nato", "3");
            var secondEastern = Add("eastern", "4");
            inventory.Add(secondNato);

            var updates = OpenScreen();
            check(updates.Length == 2 && updates.All(job => job.MoveNext()), "Both families start");
            inventory.Remove(nato);
            var added = Add("nato", "5");
            check(updates.All(job => job.MoveNext()) && updates.All(job => !job.MoveNext()),
                "Stash mutation during suspension leaves both snapshots valid and deduplicated");
            check(secondNato.Template.Ergonomics == 50 && secondNato.Template.RecoilForceUp == 40
                && secondEastern.Template.Ergonomics == 60 && secondEastern.Template.RecoilForceBack == 90
                && added.Template.Ergonomics == 40, "Per-family bonuses apply only to the snapshot");

            var old = OpenScreen();
            check(old.All(job => job.MoveNext()), "Next screen starts updating");
            var current = OpenScreen();
            check(old.All(job => !job.MoveNext()), "Suspended updates stop on a new screen");
            foreach (var job in current)
                while (job.MoveNext()) { }
            check(added.Template.Ergonomics == 50 && eastern.Template.Ergonomics == 60,
                "New screen sees additions without compounding bonuses");

            var detached = OpenScreen();
            check(detached.All(job => job.MoveNext()), "Inventory refresh starts");
            profile.Inventory = null;
            check(detached.All(job => !job.MoveNext()) && OpenScreen().All(job => !job.MoveNext()),
                "Missing inventory ends active and newly requested updates safely");
        }
        finally
        {
            StaticManager.Updates.Clear();
            SkillsExtendedPlugin.SkillData = previousConfig;
            GameUtils.Profile = previousProfile;
            GameUtils.SkillManager = previousSkills;
        }
    }

    private static IEnumerator[] OpenScreen()
    {
        StaticManager.Updates.Clear();
        UpdateWeaponsPatch.Prefix(default);
        return StaticManager.Updates.ToArray();
    }
}

internal static class StaticManager
{
    public static readonly List<IEnumerator> Updates = [];
    public static IEnumerator ToIl2Cpp(this IEnumerator update) => update;
    public static void BeginCoroutine(IEnumerator update) => Updates.Add(update);
}

namespace EFT.UI
{
    internal class MenuTaskBar { public void OnScreenChanged(Screens.EEftScreenType screen) { } }
}

namespace EFT.UI.Screens
{
    internal enum EEftScreenType { Inventory }
}

namespace EFT.InventoryLogic
{
    public class Inventory { public List<Item> AllRealPlayerItems = []; }
    public class Weapon : Item
    {
        public WeaponTemplate Template = new();
        public string LocalizedName() => TemplateId;
    }
    public class WeaponTemplate
    {
        public float Ergonomics = 40, RecoilForceUp = 80, RecoilForceBack = 120;
    }
}
