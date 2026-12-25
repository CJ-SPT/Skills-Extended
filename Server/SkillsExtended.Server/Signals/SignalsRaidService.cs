using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using HarmonyLib;
using SkillsExtended.Core;
using SkillsExtended.Signals;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils;

namespace SkillsExtended.ServerSignals;

[Injectable(InjectionType.Singleton)]
public class SignalsRaidService(ConfigController config, TemplateTable templates, JsonUtil json)
{
    private readonly Dictionary<string, SignalManifest> _sessions = new();
    private readonly object _gate = new();

    public SignalManifest Get(string session)
    {
        lock (_gate)
            return _sessions.GetValueOrDefault(session)
                ?? new SignalManifest { Error = "No supported PMC raid." };
    }

    public void Start(string session, string raid, string map, bool pmc)
    {
        map = SignalsMaps.Normalize(map);
        lock (_gate)
        {
            if (_sessions.TryGetValue(session, out var old) && old.Raid == raid)
                return;
            var data = json.Deserialize<Config.Skills.SignalsIntelligenceData>(
                json.Serialize(config.SkillsConfig.SignalsIntelligence)!
            )!;
            var manifest = new SignalManifest { Raid = raid, Config = data };
            _sessions[session] = manifest;
            if (!pmc || !data.Enabled || !SignalsMaps.IsSupported(map))
            {
                manifest.Error = "No signal hunt on this raid.";
                return;
            }
            try
            {
                data.Validate();
                var points = data.Placements.Where(p => p.Enabled && p.Map == map).ToArray();
                if (points.Length == 0)
                    throw new InvalidDataException("No signal placements configured for this map.");
                manifest.Seed = BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4));
                manifest.PlacementCandidates = SignalPlacementSearch.Order(points, manifest.Seed);
                manifest.Frequency = 88 + RandomNumberGenerator.GetInt32(2001) / 100f;
                manifest.ContainerId = SignalsIds.Prefix + raid;
                manifest.RootId = new MongoId().ToString();
                manifest.ContainerTemplate = "5909d50c86f774659e6aaebe";
                manifest.ItemsJson = Generate(manifest);
                // Peers need the frozen rules, not the complete location and reward catalogs.
                manifest.Config.Placements.Clear();
                manifest.Config.Loot.Clear();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                manifest.Error = "Signal cache unavailable: " + ex.Message;
            }
        }
    }

    private readonly record struct Reward(SignalLootEntry Entry, int Width, int Height, double Value);

    private string Generate(SignalManifest manifest)
    {
        var grid = templates.Items[new MongoId(manifest.ContainerTemplate)].Properties?.Grids?.FirstOrDefault();
        if (grid?.Properties?.CellsH is not int width || grid.Properties.CellsV is not int height
            || width <= 0 || height <= 0 || string.IsNullOrEmpty(grid.Name))
            throw new InvalidDataException("Signal cache has no usable grid.");

        var config = manifest.Config;
        var prices = templates.Handbook.Items!.ToDictionary(item => item.Id, item => item.Price ?? 0);
        var candidates = new List<Reward>();
        foreach (var entry in config.Loot)
        {
            var id = new MongoId(entry.Template);
            if (!templates.Items.TryGetValue(id, out var item)
                || !prices.TryGetValue(id, out var price)
                || !double.IsFinite(price) || price <= 0 || price > config.MaximumLootValue
                || item.Properties is not { QuestItem: false } props
                || props.Width is not int itemWidth || itemWidth <= 0 || itemWidth > width
                || props.Height is not int itemHeight || itemHeight <= 0 || itemHeight > height
                || props.Grids?.Any() == true || props.Slots?.Any() == true)
                continue;

            // Only barter valuables or medical supplies, never keys/access cards.
            for (var depth = 0; depth < 12; depth++)
            {
                if (item.Parent.ToString() is "5448eb774bdc2d0a728b4567" or "543be5664bdc2dd4348b4569")
                {
                    candidates.Add(new(entry, itemWidth, itemHeight, price));
                    break;
                }
                if (!templates.Items.TryGetValue(item.Parent, out item))
                    break;
            }
        }
        if (candidates.Count == 0)
            throw new InvalidDataException("No eligible signal loot templates.");

        var rewards = Pack(candidates, width, height, config.MinimumLootValue, config.MaximumLootValue);
        var result = new JsonArray(
            new JsonObject
            {
                ["_id"] = manifest.RootId,
                ["_tpl"] = manifest.ContainerTemplate,
                ["upd"] = new JsonObject { ["StackObjectsCount"] = 1, ["SpawnedInSession"] = true },
            }
        );
        foreach (var (reward, x, y) in rewards)
            result.Add(
                new JsonObject
                {
                    ["_id"] = new MongoId().ToString(),
                    ["_tpl"] = reward.Entry.Template,
                    ["parentId"] = manifest.RootId,
                    ["slotId"] = grid.Name,
                    ["location"] = new JsonObject
                    {
                        ["x"] = x, ["y"] = y, ["r"] = 0, ["isSearched"] = false,
                    },
                    ["upd"] = new JsonObject { ["StackObjectsCount"] = 1, ["SpawnedInSession"] = true },
                }
            );
        return result.ToJsonString();
    }

    private static List<(Reward, int, int)> Pack(
        List<Reward> candidates, int width, int height, int minimum, int maximum
    )
    {
        // Commit only a complete single-theme case. A high-weight early roll
        // can leave too little space or budget for even the cheapest next item.
        var themes = candidates.GroupBy(c => c.Entry.Theme).ToArray();
        RandomNumberGenerator.Shuffle(themes.AsSpan());
        var occupied = new bool[width, height];
        var result = new List<(Reward, int, int)>();
        foreach (var theme in themes)
        {
            // Bound work for custom tables with impossible value/size combinations.
            var remaining = 4096;
            var bestValuePerCell = theme.Max(c => c.Value / (c.Width * c.Height));
            if (Fill(0, width * height))
                return result;

            bool Fill(double total, int freeCells)
            {
                if (total >= minimum)
                    return true;
                if (remaining <= 0 || result.Count >= 100 || total + freeCells * bestValuePerCell < minimum)
                    return false;

                var options = theme.Where(c => total + c.Value <= maximum && c.Width * c.Height <= freeCells).ToList();
                while (options.Count > 0 && remaining-- > 0)
                {
                    var roll = RandomNumberGenerator.GetInt32(options.Sum(c => c.Entry.Weight));
                    var index = 0;
                    while ((roll -= options[index].Entry.Weight) >= 0)
                        index++;
                    var item = options[index];
                    options.RemoveAt(index);
                    if (!FindSpace(item, out var x, out var y))
                        continue;

                    Mark(item, x, y, true);
                    result.Add((item, x, y));
                    if (Fill(total + item.Value, freeCells - item.Width * item.Height))
                        return true;
                    result.RemoveAt(result.Count - 1);
                    Mark(item, x, y, false);
                }
                return false;
            }
        }
        throw new InvalidDataException("Configured reward table cannot fill the case within its value limits.");

        bool FindSpace(Reward item, out int x, out int y)
        {
            x = y = 0;
            for (y = 0; y <= height - item.Height; y++)
            for (x = 0; x <= width - item.Width; x++)
            {
                var clear = true;
                for (var yy = y; yy < y + item.Height && clear; yy++)
                for (var xx = x; xx < x + item.Width; xx++)
                    clear &= !occupied[xx, yy];
                if (clear)
                    return true;
            }
            return false;
        }

        void Mark(Reward item, int x, int y, bool taken)
        {
            for (var yy = y; yy < y + item.Height; yy++)
            for (var xx = x; xx < x + item.Width; xx++)
                occupied[xx, yy] = taken;
        }
    }
}

[Injectable]
public class SignalsRaidStartPatch(SignalsRaidService service) : AbstractPatch
{
    private static SignalsRaidService _service = null!;

    protected override MethodBase GetTargetMethod()
    {
        _service = service;
        return AccessTools.Method(
            typeof(MatchController),
            nameof(MatchController.StartLocalRaidAsync)
        );
    }

    [PatchPostfix]
    private static void Postfix(
        MongoId sessionId,
        StartLocalRaidRequestData request,
        ref Task<StartLocalRaidResponseData> __result
    ) => __result = Complete(__result, sessionId.ToString(), request);

    private static async Task<StartLocalRaidResponseData> Complete(
        Task<StartLocalRaidResponseData> pending,
        string session,
        StartLocalRaidRequestData request
    )
    {
        var response = await pending;
        _service.Start(
            session,
            response.ServerId!,
            request.Location!,
            string.Equals(request.PlayerSide, "pmc", StringComparison.OrdinalIgnoreCase)
        );
        return response;
    }
}

[Injectable]
public class SignalsRouter : StaticRouter
{
    public SignalsRouter(JsonUtil json, SignalsRaidService service)
        : base(
            json,
            [
                new RouteAction(
                    "/skills-extended/signals/raid",
                    (_, _, session, _, _) =>
                        new ValueTask<object>(json.Serialize(service.Get(session.ToString()))!)
                ),
            ]
        ) { }
}
