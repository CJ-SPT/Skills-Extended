using Comfort.Common;
using EFT;
using SkillsExtended;
using SkillsExtended.Skills.SkillClasses.Physical;
using SkillsExtended.Skills.Strength.Patches;

internal static class StrengthSpeedChecks
{
    public static void Run(Action<bool, string> check)
    {
        var config = SkillsExtendedPlugin.SkillData.Strength;
        var enabled = config.Enabled;
        var maximum = config.BuffSprintSpeedIncMax;
        var headless = SkillsExtendedInfo.IsFikaHeadless;
        var player = new Player { IsYourPlayer = true };
        var context = new MovementContext { _player = player };
        void CheckSpeeds(float walk, float sprint, bool native, string label)
        {
            var max = context.MaxSpeed;
            var component = context.SprintingSpeed;
            check(StrengthWalkSpeedPatch.Prefix(player, ref max) == native
                && StrengthSprintSpeedPatch.Prefix(player, ref component) == native
                && Math.Abs(max - walk) < .00001f && Math.Abs(1f + component - sprint) < .00001f, label);
        }

        try
        {
            config.Enabled = true;
            SkillsExtendedInfo.IsFikaHeadless = false;
            CheckSpeeds(.717f, 2f, true, "Missing global config keeps native speeds");
            check(MovementContextSetSpeedLimitPatch.Prefix(context, null)
                && MovementContextSetSpeedLimitPatch.Prefix(context, player),
                "An absent player or uninitialized profile keeps native obstacle handling");
            player.Skills.SkillsExtendedManager = new(player.Skills, SkillsExtendedPlugin.SkillData);
            Singleton<GlobalConfiguration>.Instance = new()
            {
                WalkSpeed = (.625f, .717f),
                SprintSpeed = (.5f, 1f),
            };
            SkillsExtendedInfo.IsFikaHeadless = true;
            CheckSpeeds(.717f, 2f, true, "Headless host keeps native speeds");
            check(MovementContextSetSpeedLimitPatch.Prefix(context, player),
                "Headless host keeps native obstacle handling");
            SkillsExtendedInfo.IsFikaHeadless = false;
            player.IsYourPlayer = false;
            CheckSpeeds(.717f, 2f, true, "Remote players keep native speeds");
            player.IsYourPlayer = true;
            config.Enabled = false;
            CheckSpeeds(.717f, 2f, true, "Disabled Strength keeps native speeds");
            config.Enabled = true;
            CheckSpeeds(.625f, 1.5f, false, "Zero bonus uses level-zero speeds");
            config.BuffSprintSpeedIncMax = 20f;
            StrengthSkill.GetBuffs(player.Skills);
            var buff = player.Skills.StrengthBuffSprintSpeedInc;
            buff.Value = buff.MaxValue;
            CheckSpeeds(.75f, 1.8f, false, "20% bonus applies once to both speeds");
            config.BuffSprintSpeedIncMax = 100f;
            StrengthSkill.GetBuffs(player.Skills);
            buff.Value = buff.MaxValue;
            CheckSpeeds(1.25f, 3f, false, "A larger configured maximum changes both speeds");
            player.Profile = new Profile();
            player.Skills.StrengthBuffSprintSpeedInc.Value = .1f;
            CheckSpeeds(.6875f, 1.65f, false, "A different local profile uses its own bonus");
        }
        finally
        {
            Singleton<GlobalConfiguration>.Instance = null;
            config.Enabled = enabled;
            config.BuffSprintSpeedIncMax = maximum;
            SkillsExtendedInfo.IsFikaHeadless = headless;
        }
    }
}

namespace Comfort.Common
{
    public static class Singleton<T> where T : class
    {
        public static T Instance;
        public static bool Instantiated => Instance != null;
    }
}

namespace EFT
{
    public class GlobalConfiguration
    {
        public (float x, float y) WalkSpeed, SprintSpeed;
    }
}
