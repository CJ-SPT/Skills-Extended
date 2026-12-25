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
        var configuredMaximum = config.BuffSprintSpeedIncMax;
        var player = new Player { IsYourPlayer = true };
        var context = new MovementContext
        {
            _player = player,
            MaxSpeed = .717f,
            SprintingSpeed = 1f,
            SprintingSpeedPerkMultiplier = 1.15f,
            StateSpeedLimit = .4f,
        };
        void CheckSpeeds(float walk, float sprint, string label)
        {
            StrengthSpeedPatch.Postfix(context);
            check(Math.Abs(context.MaxSpeed - walk) < .00001f
                && Math.Abs(1f + context.SprintingSpeed - sprint) < .00001f, label);
        }

        try
        {
            config.Enabled = true;
            CheckSpeeds(.717f, 2f, "Missing global config keeps native speeds");
            Singleton<GlobalConfiguration>.Instance = new()
            {
                WalkSpeed = (.625f, .717f),
                SprintSpeed = (.5f, 1f),
            };
            player.IsYourPlayer = false;
            CheckSpeeds(.717f, 2f, "Remote players keep native speeds");
            player.IsYourPlayer = true;
            config.Enabled = false;
            CheckSpeeds(.717f, 2f, "Disabled Strength keeps native speeds");
            config.Enabled = true;
            CheckSpeeds(.625f, 1.5f, "Zero bonus uses level-zero speeds");
            config.BuffSprintSpeedIncMax = 20f;
            player.Skills.SkillsExtendedManager = new(player.Skills, SkillsExtendedPlugin.SkillData);
            StrengthSkill.GetBuffs(player.Skills);
            var buff = player.Skills.StrengthBuffSprintSpeedInc;
            buff.Value = buff.MaxValue;
            CheckSpeeds(.75f, 1.8f, "20% bonus applies once to both speeds");
            CheckSpeeds(.75f, 1.8f, "Weight and level refreshes do not compound");
            config.BuffSprintSpeedIncMax = 100f;
            StrengthSkill.GetBuffs(player.Skills);
            buff.Value = buff.MaxValue;
            CheckSpeeds(1.25f, 3f, "A larger configured maximum changes both cached speeds");
            player.Profile = new Profile();
            player.Skills.StrengthBuffSprintSpeedInc.Value = .1f;
            CheckSpeeds(.6875f, 1.65f, "A different local profile uses its own bonus");
            check(context.SprintingSpeedPerkMultiplier == 1.15f && context.StateSpeedLimit == .4f,
                "Perks and movement restrictions survive");
        }
        finally
        {
            Singleton<GlobalConfiguration>.Instance = null;
            config.Enabled = enabled;
            config.BuffSprintSpeedIncMax = configuredMaximum;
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
