using Mono.Cecil;

using var game = ModuleDefinition.ReadModule(Path.Combine(AppContext.BaseDirectory, "references", "Assembly-CSharp.dll"));
var codec = game.GetType("EFT.BinarySerialization.BinarySerializationMirrorExtensions");
var writer = codec.Methods.Single(m => m.Name == "WriteEFTItemDescriptor");
var reader = codec.Methods.Single(m => m.Name == "ReadEFTItemDescriptor");
if (writer.Parameters[0].ParameterType.FullName != "Mirror.NetworkWriter"
    || writer.Parameters[1].ParameterType.FullName != "EFT.ItemDescriptor"
    || reader.Parameters[0].ParameterType.FullName != "Mirror.NetworkReader"
    || reader.ReturnType.FullName != "EFT.ItemDescriptor")
    throw new Exception("Native descriptor codec signature changed.");

var descriptor = game.GetType("EFT.ItemDescriptor");
foreach (var property in new[] { "Id", "TemplateId", "SpawnedInSession", "StackCount", "Components", "Grids", "Slots", "StackSlots" })
    if (!descriptor.Properties.Any(p => p.Name == property))
        throw new Exception("Missing item descriptor property " + property);

foreach (var name in new[] { "ResourceItem", "MedKit", "Key" })
{
    var component = game.GetType("EFT." + name + "ComponentDescriptor");
    if (component?.BaseType.FullName != "EFT.ItemComponentDescriptor")
        throw new Exception("Component type changed for " + name);
}
Console.WriteLine("Signals inventory codec and item descriptor signatures match GameLibs. Run skills_inventory_check in a Debug client for the native round trip.");
