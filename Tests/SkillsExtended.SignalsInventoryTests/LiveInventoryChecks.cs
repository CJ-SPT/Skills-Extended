using System;
using System.IO;
using System.Linq;
using EFT;
using SPTushonka.Reflection.Commands;
using SkillsExtended.Helpers;

namespace SkillsExtended.Skills.Signals;

// The native descriptor codec requires the IL2CPP player. Only debug builds
// register this offline inventory round-trip command in the game console.
internal static class InventoryChecks
{
    [ConsoleCommand("skills_inventory_check", description: "Test Signals inventory serialization")]
    public static void Run()
    {
        var checks = 0;
        void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
            checks++;
        }
        ItemDescriptor Item(string id, Il2CppSystem.Collections.Generic.List<ItemComponentDescriptor> components = null) => new()
        {
            Id = id, TemplateId = "5448bf274bdc2dfc2f8b456a", StackCount = 1,
            SpawnedInSession = true, Components = components,
        };
        var child = Item("000000000000000000000002", new()
        {
            new ResourceItemComponentDescriptor { Resource = 37.25f },
            new MedKitComponentDescriptor { HpResource = 123.5f },
            new KeyComponentDescriptor { NumberOfUsages = 4 },
        });
        child.StackCount = 7;
        var root = Item("000000000000000000000001");
        root.Grids = new()
        {
            new() { GridNumber = 0, ContainedItems = new()
            {
                new() { Item = child, X = 3, Y = 5, Horizontal = true },
            } },
        };
        root.Slots = new() { new() { SlotNumber = 2, ContainedItem = Item("000000000000000000000003") } };
        root.StackSlots = new() { new() { SlotNumber = 1, ContainedItems = new() { Item("000000000000000000000004") } } };

        const string legacy = "{\"Inventory\":{}}";
        var wire = SignalsInventoryCodec.Serialize(root);
        // Exercise the existing JSON string transport, including escaping and roundtrip.
        var envelope = ConfigurationJson.Serialize(new { Inventory = wire });
        var restored = SignalsInventoryCodec.Deserialize(System.Text.Json.Nodes.JsonNode.Parse(envelope)["Inventory"].GetValue<string>());
        Check(restored.Id == root.Id && restored.TemplateId == root.TemplateId, "Container identity preserved.");
        Check(restored.Components == null, "Null component lists preserved.");
        Check(restored.SpawnedInSession && restored.StackCount == 1, "Root raid flags preserved.");
        var grid = restored.Grids.Single();
        var entry = grid.ContainedItems.Single();
        var loot = entry.Item;
        Check(grid.GridNumber == 0 && entry.X == 3 && entry.Y == 5 && entry.Horizontal, "Grid position and orientation preserved.");
        Check(loot.Id == child.Id && loot.TemplateId == child.TemplateId && loot.StackCount == 7 && loot.SpawnedInSession,
            "Loot identity, stack and raid flags preserved.");
        Check(loot.Components[0].TryCast<ResourceItemComponentDescriptor>() is { Resource: 37.25f }, "Resource component reconstructed.");
        Check(loot.Components[1].TryCast<MedKitComponentDescriptor>() is { HpResource: 123.5f }, "Medical component reconstructed.");
        Check(loot.Components[2].TryCast<KeyComponentDescriptor>() is { NumberOfUsages: 4 }, "Key uses reconstructed.");
        Check(restored.Slots.Single().ContainedItem.Id == root.Slots[0].ContainedItem.Id, "Nested slot identity preserved.");
        Check(restored.StackSlots.Single().ContainedItems.Single().Id == root.StackSlots[0].ContainedItems[0].Id,
            "Nested stack-slot identity preserved.");
        Check(SignalsInventoryCodec.Serialize(restored) == wire, "Native descriptor roundtrip is lossless.");
        // A later snapshot must retain consumed resources and removed loot, not recreate manifest items.
        loot.Components[0].Cast<ResourceItemComponentDescriptor>().Resource = 2.5f;
        restored.Slots.Clear();
        var updated = SignalsInventoryCodec.Deserialize(SignalsInventoryCodec.Serialize(restored));
        Check(updated.Grids[0].ContainedItems[0].Item.Components[0].Cast<ResourceItemComponentDescriptor>().Resource == 2.5f
            && updated.Slots.Count == 0, "Current host inventory changes preserved.");
        var separator = wire.IndexOf(':') + 1;
        var bytes = Convert.FromBase64String(wire[separator..]);
        Array.Resize(ref bytes, bytes.Length + 1);
        var trailing = wire[..separator] + Convert.ToBase64String(bytes);
        foreach (var invalid in new[] { legacy, "eft-item-v1:!", wire[..^4], trailing })
        {
            try { SignalsInventoryCodec.Deserialize(invalid); }
            catch (Exception e) when (e is InvalidDataException or IOException or FormatException or ArgumentException or Il2CppInterop.Runtime.Il2CppException)
            { checks++; continue; }
            throw new Exception("Invalid or incompatible inventory was accepted.");
        }
        SkillsExtendedPlugin.Log.LogInfo($"Signals inventory: {checks} real EFT codec checks passed.");
    }
}
