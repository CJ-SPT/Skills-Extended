using Achievement = SPTarkov.Server.Core.Models.Eft.Common.Tables.Achievement;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Json;

internal static class DatabaseImportChecks
{
    // Use the same serializer and concrete SPT models as DatabaseImporter.OnLoadAsync.
    internal static void Run(Action<bool, string> check)
    {
        var json = new JsonUtil([new SptJsonConverterRegistrator()]);
        var root = Path.Combine(AppContext.BaseDirectory, "Resources");
        T Read<T>(string path) where T : class =>
            json.Deserialize<T>(File.ReadAllText(path)) ?? throw new InvalidDataException(path);

        var items = Read<List<NewItemFromCloneDetails>>(Path.Combine(root, "Items", "Items.json"));
        var crafts = Read<List<HideoutProduction>>(Path.Combine(root, "Items", "Crafting.json"));
        check(items.Count == 2 && crafts.Count == 2 && crafts.All(c => !c.IsCodeProduction)
              && items.All(item => crafts.Count(c => c.EndProduct == item.NewId) == 1),
            "The lockpick and PDA have ordinary production recipes accepted by SPT");

        var achievements = Directory.GetFiles(Path.Combine(root, "Achievements"), "*.json");
        check(achievements.Length > 0 && achievements.All(f => Read<List<Achievement>>(f).Count > 0),
            "SPT accepts every shipped achievement list");
        var locales = Directory.GetFiles(Path.Combine(root, "Locales"), "*.json");
        check(locales.Any(f => Path.GetFileName(f) == "en.json")
              && locales.All(f => Read<Dictionary<string, string>>(f) != null),
            "SPT accepts every shipped locale dictionary");
    }
}
