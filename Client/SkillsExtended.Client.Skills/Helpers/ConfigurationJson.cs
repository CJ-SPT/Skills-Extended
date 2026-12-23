using System.Text.Json;
using System.Text.Json.Serialization;

namespace SkillsExtended.Helpers;

// Mod DTOs are managed objects. The game's Newtonsoft assembly operates on
// IL2CPP objects and must only be used by the game's own serializer.
public static class ConfigurationJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new JsonStringEnumConverter() }
    };

    public static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Options);

    public static string Serialize<T>(T value) =>
        JsonSerializer.Serialize(value, Options);
}
