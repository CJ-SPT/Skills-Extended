namespace SkillsExtended;

public static class SkillsExtendedInfo
{
    public const string MOD_GUID = "com.cj.skillsextended";
    public const int TARKOV_VERSION = 48982;
    public const string SPT_VERSION = "~5.0.0";
    public const string VERSION = "4.0.0-beta.1";
    public static readonly bool IS_BETA = VERSION.Contains("-beta");
    public static bool IsFikaPresent { get; set; }
    public static bool IsFikaHeadless { get; set; }
    public static bool SyncPluginPresent { get; set; }
}
