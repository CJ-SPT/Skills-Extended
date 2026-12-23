using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SkillsExtended.Skills.UI;

internal static class SkillIcons
{
    private static readonly Dictionary<string, Sprite> Icons = new();

    internal static Sprite Load(string fileName)
    {
        if (Icons.TryGetValue(fileName, out var icon) && (icon is null || icon))
            return icon;

        Texture2D texture = null;
        try
        {
            var directory = Path.GetDirectoryName(typeof(SkillIcons).Assembly.Location);
            var bytes = File.ReadAllBytes(Path.Combine(directory, "Images", fileName));
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = fileName,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            if (!ImageConversion.LoadImage(texture, (Il2CppStructArray<byte>)bytes, true))
                throw new InvalidDataException("Invalid image");
            return Icons[fileName] = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f)
            );
        }
        catch (Exception ex)
        {
            if (texture)
                UnityEngine.Object.Destroy(texture);
            SkillsExtendedPlugin.Log.LogWarning($"Could not load {fileName}: {ex.Message}");
            return Icons[fileName] = null;
        }
    }
}
