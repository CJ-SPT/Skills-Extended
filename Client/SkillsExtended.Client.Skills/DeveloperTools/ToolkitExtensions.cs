using System;
using UnityEngine.UIElements;

namespace SkillsExtended.DeveloperTools;

internal static class ToolkitExtensions
{
    // The generic UQuery overloads are stripped from the player.
    internal static T FindElement<T>(this VisualElement root, string name = null, string className = null)
        where T : VisualElement
    {
        if ((name == null || root.name == name) && (className == null || root.ClassListContains(className))
            && root.TryCast<T>() is { } match) return match;
        for (int i = 0; i < root.childCount; i++)
            if (root.ElementAt(i).FindElement<T>(name, className) is { } child) return child;
        return null;
    }

    internal static void OnChange(this TextField field, Action<ChangeEvent<string>> callback) =>
        field.RegisterCallback<ChangeEvent<string>>(callback);

    internal static void OnChange(this Toggle toggle, Action<ChangeEvent<bool>> callback) =>
        toggle.RegisterCallback<ChangeEvent<bool>>(callback);
}
