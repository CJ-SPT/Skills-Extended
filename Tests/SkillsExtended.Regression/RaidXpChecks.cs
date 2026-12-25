using System.Reflection;
using EFT;
using EFT.HealthSystem;
using SkillsExtended.Config;
using SkillsExtended.Skills.Shared;

namespace SkillsExtended;

internal static class RaidXpChecks
{
    public static void Run(Action<bool, string> check)
    {
        var previous = SkillsExtendedPlugin.SkillData;
        var config = new SkillsConfig
        {
            NatoWeapons = new()
            {
                Enabled = true, Weapons = ["nato"], XpPerAction = 8,
                SkillShareEnabled = true, SkillShareXpRatio = 0.25f,
            },
            EasternWeapons = new()
            {
                Enabled = true, Weapons = ["eastern"], XpPerAction = 4,
                SkillShareEnabled = true, SkillShareXpRatio = 0.25f,
            },
            FieldMedicine = new() { Enabled = true, XpPerAction = 3 },
            FirstAid = new() { Enabled = true, XpPerAction = 2 },
        };
        var world = new GameWorld();
        var raid = new RaidXp() { World = world };
        void Call(string method) =>
            typeof(RaidXp).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(raid, null);

        try
        {
            SkillsExtendedPlugin.SkillData = config;
            Call("Awake");
            var first = world.MainPlayer = new Player();
            var skills = first.Skills;
            var xp = skills.SkillsExtendedManager = new(skills, config);
            Call("Update");
            Call("Update");
            skills.RaiseMastering();
            first.HandsController = new();
            skills.RaiseMastering();
            check(xp.UsecRifleAction.Total == 0 && xp.BearRifleAction.Total == 0,
                "No XP or exception with missing hands or item");

            first.HandsController.Item = new() { TemplateId = "nato" };
            skills.RaiseMastering();
            check(xp.UsecRifleAction.Total == 8 && xp.BearRifleAction.Total == 2,
                "Repeated updates keep one mastery subscription with shared XP");

            // Redeploy replaces the body while reusing the same profile. Events
            // can fire on the shared manager before the next Unity update.
            first.HandsController = null;
            first.Destroyed = true;
            skills.RaiseMastering();
            var replacement = world.MainPlayer = new Player
            {
                Profile = first.Profile,
                HandsController = new() { Item = new() { TemplateId = "eastern" } },
            };
            skills.RaiseMastering();
            check(xp.UsecRifleAction.Total == 9 && xp.BearRifleAction.Total == 6,
                "Hits use the new body's weapon immediately");
            first.ActiveHealthController.StartEffect(new ActiveHealthController.Stimulator());
            Call("Update");
            check(!first.ActiveHealthController.HasSubscribers, "Old health controller released");
            replacement.ActiveHealthController.StartEffect(new ActiveHealthController.PainKiller());
            replacement.ActiveHealthController.StartEffect(new ActiveHealthController.Stimulator());
            replacement.ActiveHealthController.StartEffect(new ActiveHealthController.MedEffect());
            check(xp.FieldMedicineAction.Total == 6 && xp.FirstAidAction.Total == 2,
                "Only the replacement body awards medical XP");

            config.FieldMedicine.Enabled = false;
            replacement.ActiveHealthController.StartEffect(new ActiveHealthController.PainKiller());
            replacement.ActiveHealthController.StartEffect(new ActiveHealthController.Stimulator());
            config.NatoWeapons.Enabled = false;
            skills.RaiseMastering();
            check(xp.FieldMedicineAction.Total == 6 && xp.UsecRifleAction.Total == 9
                && xp.BearRifleAction.Total == 10, "Disabled skills skip personal and shared awards");

            var next = world.MainPlayer = new Player { HandsController = replacement.HandsController };
            var nextXp = next.Skills.SkillsExtendedManager = new(next.Skills, config);
            skills.RaiseMastering();
            Call("Update");
            next.Skills.RaiseMastering();
            check(!skills.HasSubscribers && xp.BearRifleAction.Total == 10 && nextXp.BearRifleAction.Total == 4,
                "Late events on a replaced profile grant no XP");
            world.MainPlayer = null;
            next.Skills.RaiseMastering();
            Call("OnDestroy");
            check(!next.Skills.HasSubscribers && !next.ActiveHealthController.HasSubscribers,
                "Raid teardown releases both event handlers");
        }
        finally
        {
            SkillsExtendedPlugin.SkillData = previous;
        }
    }
}
