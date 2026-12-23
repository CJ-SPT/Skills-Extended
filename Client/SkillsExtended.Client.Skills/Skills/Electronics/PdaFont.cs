using System;
using TMPro;
using UnityEngine;

namespace SkillsExtended.Skills.Hacking;

internal static class PdaFont
{
    private static TMP_FontAsset _font;

    // The bundled ElectronicsFontSharp can deserialize without an atlas on Unity 6.
    // Use a live EFT font and its matching material for both PDA screens.
    internal static TMP_FontAsset Get()
    {
        if (Usable(_font))
            return _font;

        TMP_FontAsset fallback = null;
        foreach (var candidate in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (!candidate || candidate.name == "ElectronicsFontSharp" || !Usable(candidate))
                continue;
            if (candidate.name.Contains("Bender", StringComparison.OrdinalIgnoreCase))
                return _font = candidate;
            fallback ??= candidate;
        }

        if (Usable(TMP_Settings.defaultFontAsset))
            return _font = TMP_Settings.defaultFontAsset;
        if (fallback)
            return _font = fallback;
        throw new InvalidOperationException("No loaded game font has a usable PDA text atlas and material.");
    }

    private static bool Usable(TMP_FontAsset font) =>
        font && font.material && font.atlasTextures is { Length: > 0 } textures && textures[0];

    internal static void Assign(TMP_Text label, TMP_FontAsset font)
    {
        label.font = font;
        label.fontSharedMaterial = font.material;
    }
}
