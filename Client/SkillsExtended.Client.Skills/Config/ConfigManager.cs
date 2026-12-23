using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using UnityEngine;

namespace SkillsExtended.Config;

public static class ConfigManager
{
    private static int _lpOrder = 1000;
    public static ConfigEntry<KeyCode> LpMiniGameTurnKey;
    public static ConfigEntry<bool> LpMiniEnableHealthBar;
    public static ConfigEntry<int> HackingVolume;
    public static ConfigEntry<int> LockPickingVolume;
    public static ConfigEntry<float> LockPickingSensitivity;
    public static ConfigEntry<bool> LockPickingReducedMotion;
    public static ConfigEntry<bool> LockPickingToggleTension;
    public static ConfigEntry<KeyboardShortcut> LockPickingTensionIncrease;
    public static ConfigEntry<KeyboardShortcut> LockPickingTensionDecrease;
    public static ConfigEntry<KeyboardShortcut> LockPickingFineControl;
    public static ConfigEntry<int> SignalsVolume;
    public static ConfigEntry<KeyboardShortcut> SignalsShortcut;
    public static ConfigEntry<bool> DeveloperEditorEnabled;
    public static ConfigEntry<KeyboardShortcut> DeveloperEditorShortcut;
    public static ConfigEntry<bool> AutomaticRaidCollection;

    public static void RegisterConfig(ConfigFile config)
    {
        AutomaticRaidCollection = config.Bind("Memory", "Automatic garbage collection during raids", true,
            "Keep automatic garbage collection enabled in raids so temporary allocations can be reclaimed. Restores the latest game-requested mode at raid exit. Can be changed during a raid.");
        DeveloperEditorEnabled = config.Bind("Developer tools", "Enable developer editor", false,
            "Enable the in-game developer editor. Fika requires server authorization for your profile. AI and raid time continue while editing.");
        DeveloperEditorShortcut = config.Bind("Developer tools", "Open developer editor",
            new KeyboardShortcut(KeyCode.F9, KeyCode.LeftControl), "Toggle the in-game developer editor on a loaded map.");
        LockPickingTensionIncrease = config.Bind("Lock Picking", "Increase tension",
            new KeyboardShortcut(KeyCode.E), "Increase pressure while tension is applied. Mouse wheel also adjusts pressure.");
        LockPickingTensionDecrease = config.Bind("Lock Picking", "Decrease tension",
            new KeyboardShortcut(KeyCode.Q), "Decrease pressure while tension is applied. Releasing tension resets all pins.");
        LockPickingFineControl = config.Bind("Lock Picking", "Fine control",
            new KeyboardShortcut(KeyCode.LeftShift), "Hold for quarter-speed lift and 1% pressure steps. Depth movement is unchanged.");
        LockPickingToggleTension = config.Bind("Lock Picking", "Toggle tension", false,
            "Press the tension key once to apply tension and again to release it and reset the pins. When disabled, hold the key to apply tension. Each new attempt starts with toggle tension off.");
        LockPickingVolume = config.Bind(
            "Lock Picking",
            "Volume (%)",
            80,
            new ConfigDescription(
                "Mechanical picking feedback volume.",
                new AcceptableValueRange<int>(0, 100)
            )
        );
        LockPickingSensitivity = config.Bind(
            "Lock Picking",
            "Mouse sensitivity",
            1f,
            new ConfigDescription(
                "Pick depth and lift sensitivity.",
                new AcceptableValueRange<float>(.2f, 3f)
            )
        );
        LockPickingReducedMotion = config.Bind(
            "Lock Picking",
            "Reduced motion",
            false,
            "Disable strain vibration; all mechanical feedback remains visible."
        );
        SignalsVolume = config.Bind(
            "Signals Intelligence",
            "Receiver volume (%)",
            70,
            new ConfigDescription(
                "Live receiver and search-area proximity beep volume. Visual readings work when muted.",
                new AcceptableValueRange<int>(0, 100)
            )
        );
        SignalsShortcut = config.Bind(
            "Signals Intelligence",
            "Open receiver",
            new KeyboardShortcut(KeyCode.P, KeyCode.LeftControl),
            "Open the receiver while carrying a Modified PDA."
        );
        HackingVolume = config.Bind(
            "Hacking",
            "Hacking volume (%)",
            100,
            new ConfigDescription(
                "Volume of all PDA hacking sounds, including feedback, ambience and alerts. "
                    + "0 mutes them; 100 keeps the original volume. Applies immediately in practice and raids, alongside the game's volume settings.",
                new AcceptableValueRange<int>(0, 100),
                new ConfigurationManagerAttributes
                {
                    Order = 1000,
                    Category = "Hacking",
                    IsAdvanced = false,
                    ShowRangeAsPercent = false,
                }
            )
        );
        LpMiniGameTurnKey = config.Bind(
            "LP Mini Game",
            "Turn Cylinder Key bind",
            KeyCode.A,
            new ConfigDescription(
                "Apply tension while working pins. Hold by default, or press to turn tension on/off when Toggle tension is enabled. Releasing tension resets the pins.",
                null,
                new ConfigurationManagerAttributes
                {
                    Order = _lpOrder--,
                    Category = "Lock Picking",
                    DispName = "Tension key",
                }
            )
        );
        /*
        LpMiniEnableHealthBar = config.Bind(
            "LP Mini Game",
            "Mini-game health bar",
            true,
            new ConfigDescription(
                "Enable or disable the health bar",
                null,
                new ConfigurationManagerAttributes
                {
                    Order =  _lpOrder--
                }));
        */
    }
}
