using SkillsExtended.DeveloperTools;
using SkillsExtended.Skills.Signals;

namespace SkillsExtended.Skills.Hacking;

internal static class ElectronicsCursor
{
    internal static bool WantsPointer =>
        (HackingView.Current && HackingView.Current.InRaid) ||
        (SignalsView.Current && SignalsView.Current.InRaid) ||
        (SkillsDeveloperEditor.Current?.IsOpen == true && !SkillsDeveloperEditor.Current.Looking);
}
