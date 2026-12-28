using System;
using System.Diagnostics;
using System.Linq;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using SPTushonka.Reflection.Commands;
using BepInEx.Configuration;
using BepInEx.Logging;
using EFT;
using SkillsExtended.Config;
using SkillsExtended.Helpers;
using SkillsExtended.Skills.LockPicking;
using SPTushonka.Common.Http;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SkillsExtended;

[BepInPlugin(SkillsExtendedInfo.MOD_GUID, "Skills Extended", SkillsExtendedInfo.PLUGIN_VERSION)]
[BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.fika.headless", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.sptushonka.core", SkillsExtendedInfo.SPT_VERSION)]
public sealed class SkillsExtendedPlugin : BasePlugin
{
    /// <summary>
    ///     Key Information
    /// </summary>
    public static KeysData Keys { get; private set; }

    /// <summary>
    ///     Skills config
    /// </summary>
    public static SkillsConfig SkillData { get; private set; }

    /// <summary>
    ///     Logger
    /// </summary>
    internal static new ManualLogSource Log { get; private set; }

    private static PatchManager _patchManager;

    public override void Load()
    {
        LocalizedText.Resolver = key => key.Localized();
        if (!VersionChecker.CheckEftVersion(base.Log, Config))
        {
            throw new Exception("Invalid EFT Version");
        }

        Log = base.Log;
        SkillIdentifiers.Register();
        ClassInjector.RegisterTypeInIl2Cpp<RaidMemory>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Shared.RaidXp>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.LockPicking.LockPickingGame>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.LockPicking.PickingRuntime>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Hacking.HackingView>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Hacking.HackingAudio>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Hacking.ElectronicsRuntime>();
        ClassInjector.RegisterTypeInIl2Cpp<Hacking.UI.ElectronicsBoardFx>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Signals.SignalsView>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Signals.SignalsRuntime>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Signals.SignalsPlacementPreview>();
        ClassInjector.RegisterTypeInIl2Cpp<DeveloperTools.SkillsDeveloperEditor>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Practice.PracticeController>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Practice.PracticeSkillButton>();
        ClassInjector.RegisterTypeInIl2Cpp<Skills.Practice.PracticeGridSpacing>();
        ClassInjector.RegisterTypeInIl2Cpp<UiMeshDriver>();
        ConfigManager.RegisterConfig(Config);
        _patchManager = new PatchManager(this, true);
        SkillsExtendedInfo.IsFikaPresent = IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fika.core");
        SkillsExtendedInfo.IsFikaHeadless = IL2CPPChainloader.Instance.Plugins.ContainsKey(
            "com.fika.headless"
        );
        AddComponent<SkillsStartup>();
#if DEBUG
        Log.LogWarning($"PRE RELEASE BUILD OF `{SkillsExtendedInfo.VERSION}` - NO SUPPORT");
        Log.LogWarning("DEBUG BUILD FEATURES ENABLED");
        ConsoleCommands.RegisterCommands();
        ConsoleCommandRegistry.RegisterCommandGroup(typeof(Skills.Signals.InventoryChecks));
#endif
    }

    internal static void Start()
    {
        Keys = Get<KeysData>("/skills-extended/get-keys");
        SkillData = Get<SkillsConfig>("/skills-extended/get-skills-config");
        (SkillData.LevelingSpeed ?? throw new InvalidOperationException("Missing leveling speed configuration.")).Validate();
        SkillData.Hacking.Validate();
        SkillData.LockPicking.Validate();
        SkillData.SignalsIntelligence.Validate();
        SkillData.NativeSkills.Validate();
        _patchManager.EnablePatches();
        ModulePatch.Summarise("Skills Extended");
#if DEBUG
        SkillIdentifiers.CheckSkillConverter();
#endif
        if (!SkillsExtendedInfo.IsFikaHeadless)
        {
            ConsoleCommandRegistry.RegisterCommandGroup<Skills.Hacking.ElectronicsConsoleCommands>();
            ConsoleCommandRegistry.RegisterCommandGroup<Skills.LockPicking.LockPickingConsoleCommands>();
            ConsoleCommandRegistry.RegisterCommandGroup<Skills.Signals.SignalsConsoleCommands>();
            ConsoleCommandRegistry.RegisterCommandGroup<Skills.Signals.SignalsAuthoring>();
            ConsoleCommandRegistry.RegisterCommandGroup<DeveloperTools.DeveloperEditorConsoleCommands>();
        }
    }

    /// <summary>
    ///     Get json from the server
    /// </summary>
    /// <param name = "url">url to request</param>
    /// <typeparam name = "T">Type of response</typeparam>
    /// <returns>Response</returns>
    /// <exception cref = "InvalidOperationException"></exception>
    private static T Get<T>(string url)
        where T : class
    {
        var req = RequestHandler.GetJson(url);
        if (string.IsNullOrEmpty(req))
        {
            throw new InvalidOperationException("The response from the server is null or empty.");
        }

        return ConfigurationJson.Deserialize<T>(req);
    }

    [AttributeUsage(AttributeTargets.Assembly)]
    private abstract class VersionChecker : Attribute
    {
        public static bool CheckEftVersion(ManualLogSource logger, ConfigFile config = null)
        {
            var currentVersion = FileVersionInfo
                .GetVersionInfo(BepInEx.Paths.ExecutablePath)
                .FilePrivatePart;
            if (currentVersion == SkillsExtendedInfo.TARKOV_VERSION)
            {
                return true;
            }

            var errorMessage =
                $"ERROR: This version of Skills Extended was built for Tarkov {SkillsExtendedInfo.TARKOV_VERSION}, but you are running {currentVersion}. Please download the correct plugin version.";
            logger.LogError(errorMessage);
            IL2CPPChainloader.Instance.DependencyErrors.Add(errorMessage);
            // TypeofThis results in a bogus config entry in the BepInEx config file for the plugin, but it shouldn't hurt anything
            // We leave the "section" parameter empty so there's no section header drawn
            config?.Bind(
                "",
                "TarkovVersion",
                "",
                new ConfigDescription(
                    errorMessage,
                    null,
                    new ConfigurationManagerAttributes
                    {
                        CustomDrawer = ErrorLabelDrawer,
                        ReadOnly = true,
                        HideDefaultButton = true,
                        HideSettingName = true,
                        Category = null,
                    }
                )
            );
            return false;
        }

        private static void ErrorLabelDrawer(ConfigEntryBase entry)
        {
            var styleNormal = new GUIStyle(GUI.skin.label) { wordWrap = true, stretchWidth = true };
            var styleError = new GUIStyle(GUI.skin.label)
            {
                stretchWidth = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.red },
                fontStyle = FontStyle.Bold,
            };
            // General notice that we're the wrong version
            GUILayout.BeginVertical();
            GUILayout.Label(
                entry.Description.Description,
                styleNormal,
                GUILayout.ExpandWidth(true)
            );
            // Centered red disabled text
            GUILayout.Label(
                "SkillsExtended.Client.Skills has been disabled!",
                styleError,
                GUILayout.ExpandWidth(true)
            );
            GUILayout.EndVertical();
        }
    }
}

internal sealed class SkillsStartup(IntPtr pointer) : MonoBehaviour(pointer)
{
    private void Start() => SkillsExtendedPlugin.Start();
}
