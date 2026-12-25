namespace SkillsExtended;

public static partial class SkillsExtendedInfo
{
    public const string MOD_GUID = "com.cj.skillsextended";
    public const int TARKOV_VERSION = 40743;
    public const string SPT_VERSION = "~4.1.0";
    public static readonly bool IS_BETA = VERSION.Contains("-beta");
    public static bool IsFikaPresent { get; set; }
    public static bool IsFikaHeadless { get; set; }
    public static bool SyncPluginPresent { get; set; }
}
