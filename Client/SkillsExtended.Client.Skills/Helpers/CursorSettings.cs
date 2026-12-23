using EFT.UI;
using UnityEngine;

namespace SkillsExtended.Helpers;

public static class CursorSettings
{
    public static void SetCursor(ECursorType type) => CursorSwitcher.SetCursor(type);
    public static ECursorType CurrentCursor => CursorSwitcher.PreviousType;

    public static void SetCursorLockMode(bool visible, FullScreenMode fullscreenMode) =>
        CursorSwitcher.SetCursorLockMode(visible, fullscreenMode);
}
