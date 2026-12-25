using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using FieldAttributes = Mono.Cecil.FieldAttributes;
using Logger = BepInEx.Logging.Logger;

namespace SkillsExtended;

public static class SkillsExtendedPatcher
{
    public static IEnumerable<string> TargetDLLs { get; } = ["Assembly-CSharp.dll"];

    private static TypeDefinition _skillManager = null!;
    private static readonly string PatcherPath = Path.GetDirectoryName(
        Assembly.GetExecutingAssembly().Location
    );
    private static readonly string PluginPath = Path.Combine(
        PatcherPath,
        "..",
        "plugins",
        "SkillsExtended",
        "SkillsExtended.Client.API.dll"
    );

    public static void Patch(ref AssemblyDefinition assembly)
    {
#if !DEBUG
        if (!File.Exists(PluginPath))
        {
            var result = MessageBoxHelper.Show(
                @"Could not find BepInEx\plugins\SkillsExtended\SkillsExtended.Client.API.dll. Extract the full Skills Extended core ZIP into your SPT folder.",
                "Skills Extended error.",
                MessageBoxHelper.MessageBoxType.OK
            );
            Environment.Exit(1);
            return;
        }

#endif
        try
        {
            _skillManager = assembly.MainModule.GetType("EFT.SkillManager");
            PatchNewBuffs(ref assembly);
            PatchHacking(ref assembly);
            PatchSignals(ref assembly);
            PatchSkillManager(ref assembly);
            Logger.CreateLogSource("Skills Extended PrePatch").LogInfo("Patching Complete!");
        }
        catch (Exception ex)
        {
            // Get stack trace for the exception with source file information
            var st = new StackTrace(ex, true);
            // Get the top stack frame
            var frame = st.GetFrame(0);
            // Get the line number from the stack frame
            var line = frame.GetFileLineNumber();
            Logger
                .CreateLogSource("Skills Extended PrePatch")
                .LogError("Error When Patching: " + ex.Message + " - Line " + line);
        }
    }

    private static FieldDefinition CreateNewEnum(
        ref AssemblyDefinition assembly,
        string? attributeName,
        string enumName,
        TypeDefinition enumClass,
        int customConstant
    )
    {
        var enumAttributeClass = assembly.MainModule.GetType("EFT.JsonEnumNameAttribute");
        var attributeConstructor = enumAttributeClass.Methods.First(m => m.IsConstructor);
        var attribute = new CustomAttribute(attributeConstructor);
        if (attributeName is not null)
        {
            var valueArgument = new CustomAttributeArgument(
                assembly.MainModule.TypeSystem.String,
                attributeName
            );
            attribute.ConstructorArguments.Add(valueArgument);
        }

        var newEnum = new FieldDefinition(
            enumName,
            FieldAttributes.Public
                | FieldAttributes.Static
                | FieldAttributes.Literal
                | FieldAttributes.HasDefault,
            enumClass
        )
        {
            Constant = customConstant,
        };
        newEnum.CustomAttributes.Add(attribute);
        return newEnum;
    }

    private static void PatchNewBuffs(ref AssemblyDefinition assembly)
    {
        // New Buffs Enums
        var buffEnums = assembly.MainModule.GetType("EFT.EBuffId");
        var index = 1000;
        // New skills
        FirstAidBuffs(assembly, buffEnums, ref index);
        FieldMedicineBuffs(assembly, buffEnums, ref index);
        WesternRifleBuffs(assembly, buffEnums, ref index);
        EasternRifleBuffs(assembly, buffEnums, ref index);
        LockPickingBuffs(assembly, buffEnums, ref index);
        SilentOpsBuffs(assembly, buffEnums, ref index);
        ShadowConnectionsBuffs(assembly, buffEnums, ref index);
        BearRawPowerBuffs(assembly, buffEnums, ref index);
        UsecNegotiationsBuffs(assembly, buffEnums, ref index);
        // Existing skills
        StrengthBuffs(assembly, buffEnums, ref index);
    }

    private static void FirstAidBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var firstAidHealingSpeedEnum = CreateNewEnum(
            ref assembly,
            "FirstAidHealingSpeed",
            "FirstAidHealingSpeed",
            buffEnum,
            index++
        );
        var firstAidHealingCostEnum = CreateNewEnum(
            ref assembly,
            "FirstAidResourceCost",
            "FirstAidResourceCost",
            buffEnum,
            index++
        );
        var firstAidMovementSpeedElite = CreateNewEnum(
            ref assembly,
            "FirstAidMovementSpeedElite",
            "FirstAidMovementSpeedElite",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(firstAidHealingSpeedEnum);
        buffEnum.Fields.Add(firstAidHealingCostEnum);
        buffEnum.Fields.Add(firstAidMovementSpeedElite);
    }

    private static void FieldMedicineBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var fieldMedicineSkillCap = CreateNewEnum(
            ref assembly,
            "FieldMedicineSkillCap",
            "FieldMedicineSkillCap",
            buffEnum,
            index++
        );
        var fieldMedicineDurationBonus = CreateNewEnum(
            ref assembly,
            "FieldMedicineDurationBonus",
            "FieldMedicineDurationBonus",
            buffEnum,
            index++
        );
        var fieldMedicineChanceBonus = CreateNewEnum(
            ref assembly,
            "FieldMedicineChanceBonus",
            "FieldMedicineChanceBonus",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(fieldMedicineSkillCap);
        buffEnum.Fields.Add(fieldMedicineDurationBonus);
        buffEnum.Fields.Add(fieldMedicineChanceBonus);
    }

    private static void WesternRifleBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var usecArSystemsRecoilEnum = CreateNewEnum(
            ref assembly,
            "UsecArSystemsRecoil",
            "UsecArSystemsRecoil",
            buffEnum,
            index++
        );
        var usecArSystemsErgoEnum = CreateNewEnum(
            ref assembly,
            "UsecArSystemsErgo",
            "UsecArSystemsErgo",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(usecArSystemsRecoilEnum);
        buffEnum.Fields.Add(usecArSystemsErgoEnum);
    }

    private static void EasternRifleBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var bearAkSystemsRecoilEnum = CreateNewEnum(
            ref assembly,
            "BearAkSystemsRecoil",
            "BearAkSystemsRecoil",
            buffEnum,
            index++
        );
        var bearAkSystemsErgoEnum = CreateNewEnum(
            ref assembly,
            "BearAkSystemsErgo",
            "BearAkSystemsErgo",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(bearAkSystemsRecoilEnum);
        buffEnum.Fields.Add(bearAkSystemsErgoEnum);
    }

    private static void LockPickingBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var lockpickingTimeIncrease = CreateNewEnum(
            ref assembly,
            "LockpickingTimeIncrease",
            "LockpickingTimeIncrease",
            buffEnum,
            index++
        );
        var lockpickingForgivenessAngle = CreateNewEnum(
            ref assembly,
            "LockpickingForgivenessAngle",
            "LockpickingForgivenessAngle",
            buffEnum,
            index++
        );
        var lockpickingUseElite = CreateNewEnum(
            ref assembly,
            "LockpickingUseElite",
            "LockpickingUseElite",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(lockpickingTimeIncrease);
        buffEnum.Fields.Add(lockpickingForgivenessAngle);
        buffEnum.Fields.Add(lockpickingUseElite);
    }

    private static void SilentOpsBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var silentOpsIncMeleeSpeed = CreateNewEnum(
            ref assembly,
            "SilentOpsIncMeleeSpeed",
            "SilentOpsIncMeleeSpeed",
            buffEnum,
            index++
        );
        var silentOpsRedVolume = CreateNewEnum(
            ref assembly,
            "SilentOpsRedVolume",
            "SilentOpsRedVolume",
            buffEnum,
            index++
        );
        var silentOpsSilencerCostRed = CreateNewEnum(
            ref assembly,
            "SilentOpsSilencerCostRed",
            "SilentOpsSilencerCostRed",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(silentOpsIncMeleeSpeed);
        buffEnum.Fields.Add(silentOpsRedVolume);
        buffEnum.Fields.Add(silentOpsSilencerCostRed);
    }

    private static void StrengthBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var incBushSpeed = CreateNewEnum(
            ref assembly,
            "StrengthColliderSpeedBuff",
            "StrengthColliderSpeedBuff",
            buffEnum,
            index++
        );
        var incBushSpeedElite = CreateNewEnum(
            ref assembly,
            "StrengthColliderSpeedBuffElite",
            "StrengthColliderSpeedBuffElite",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(incBushSpeed);
        buffEnum.Fields.Add(incBushSpeedElite);
    }

    private static void ShadowConnectionsBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var decScavCooldown = CreateNewEnum(
            ref assembly,
            "ShadowConnectionsScavCooldownTimeDec",
            "ShadowConnectionsScavCooldownTimeDec",
            buffEnum,
            index++
        );
        var decScavCooldownElite = CreateNewEnum(
            ref assembly,
            "ShadowConnectionsScavCooldownTimeElite",
            "ShadowConnectionsScavCooldownTimeElite",
            buffEnum,
            index++
        );
        var decCultistCircleReturn = CreateNewEnum(
            ref assembly,
            "ShadowConnectionsCultistCircleReturnTimeDec",
            "ShadowConnectionsCultistCircleReturnTimeDec",
            buffEnum,
            index++
        );
        var scavGenerateAsCultistChance = CreateNewEnum(
            ref assembly,
            "ScavGenerateAsCultistChance",
            "ScavGenerateAsCultistChance",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(decScavCooldown);
        buffEnum.Fields.Add(decScavCooldownElite);
        buffEnum.Fields.Add(decCultistCircleReturn);
        buffEnum.Fields.Add(scavGenerateAsCultistChance);
    }

    private static void BearRawPowerBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var praporTraderCostDec = CreateNewEnum(
            ref assembly,
            "BearRawPowerPraporTraderCostDec",
            "BearRawPowerPraporTraderCostDec",
            buffEnum,
            index++
        );
        var questRewardExpInc = CreateNewEnum(
            ref assembly,
            "BearRawPowerQuestRewardExpInc",
            "BearRawPowerQuestRewardExpInc",
            buffEnum,
            index++
        );
        var bearRawPowerAllTraderCostDec = CreateNewEnum(
            ref assembly,
            "BearRawPowerAllTraderCostDec",
            "BearRawPowerAllTraderCostDec",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(praporTraderCostDec);
        buffEnum.Fields.Add(questRewardExpInc);
        buffEnum.Fields.Add(bearRawPowerAllTraderCostDec);
    }

    private static void UsecNegotiationsBuffs(
        AssemblyDefinition assembly,
        TypeDefinition buffEnum,
        ref int index
    )
    {
        var peacekeeperTraderCostDec = CreateNewEnum(
            ref assembly,
            "UsecNegotiationsPeacekeeperTraderCostDec",
            "UsecNegotiationsPeacekeeperTraderCostDec",
            buffEnum,
            index++
        );
        var questRewardMoneyInc = CreateNewEnum(
            ref assembly,
            "UsecNegotiationRewardMoneyInc",
            "UsecNegotiationRewardMoneyInc",
            buffEnum,
            index++
        );
        var usecNegotiationsAllTraderCostDec = CreateNewEnum(
            ref assembly,
            "UsecNegotiationsAllTraderCostDec",
            "UsecNegotiationsAllTraderCostDec",
            buffEnum,
            index++
        );
        buffEnum.Fields.Add(peacekeeperTraderCostDec);
        buffEnum.Fields.Add(questRewardMoneyInc);
        buffEnum.Fields.Add(usecNegotiationsAllTraderCostDec);
    }

    private static void PatchSkillManager(ref AssemblyDefinition assembly)
    {
        var skillsExtendedModule = ModuleDefinition.ReadModule(PluginPath);
        var skillManagerExtendedType = skillsExtendedModule.GetType(
            "SkillsExtended.SkillsExtendedManager"
        );
        var skillManagerExtendedTypeRef = assembly.MainModule.ImportReference(
            skillManagerExtendedType
        );
        var skillManagerExtField = new FieldDefinition(
            "SkillsExtendedManager",
            FieldAttributes.Public,
            skillManagerExtendedTypeRef
        );
        _skillManager.Fields.Add(skillManagerExtField);
    }

    private static void PatchHacking(ref AssemblyDefinition assembly)
    {
        var skills = assembly.MainModule.GetType("EFT.ESkillId");
        AddReserved(ref assembly, skills, "Hacking", "Hacking", 200);
        // Raid saves use Newtonsoft's StringEnumConverter, which ignores JsonEnumName.
        // Match the server's declared enum name while retaining the reserved numeric ID.
        var hacking = skills.Fields.Single(f => f.Name == "Hacking");
        const string enumMemberName = "System.Runtime.Serialization.EnumMemberAttribute";
        var enumMember = hacking.CustomAttributes.FirstOrDefault(a =>
            a.AttributeType.FullName == enumMemberName
        );
        if (enumMember == null)
        {
            // Resolve against the game's framework, not the framework hosting an offline test.
            var serialization = assembly.MainModule.AssemblyResolver.Resolve(
                new AssemblyNameReference("System.Runtime.Serialization", new Version(4, 0, 0, 0))
            );
            var constructor = serialization
                .MainModule.GetType(enumMemberName)
                .Methods.Single(m => m.IsConstructor && !m.IsStatic && !m.HasParameters);
            enumMember = new CustomAttribute(assembly.MainModule.ImportReference(constructor));
            hacking.CustomAttributes.Add(enumMember);
        }

        for (var i = enumMember.Properties.Count - 1; i >= 0; i--)
        {
            if (enumMember.Properties[i].Name == "Value")
            {
                enumMember.Properties.RemoveAt(i);
            }
        }

        enumMember.Properties.Add(
            new Mono.Cecil.CustomAttributeNamedArgument(
                "Value",
                new CustomAttributeArgument(assembly.MainModule.TypeSystem.String, "Hacking")
            )
        );
        var buffs = assembly.MainModule.GetType("EFT.EBuffId");
        AddReserved(ref assembly, buffs, "HackingCoherence", "HackingCoherence", 1028);
        AddReserved(ref assembly, buffs, "HackingStrength", "HackingStrength", 1029);
        AddReserved(ref assembly, buffs, "HackingUtilitySlots", "HackingUtilitySlots", 1030);
    }

    private static void PatchSignals(ref AssemblyDefinition assembly)
    {
        var skills = assembly.MainModule.GetType("EFT.ESkillId");
        AddReserved(ref assembly, skills, "SignalsIntelligence", "SignalsIntelligence", 201);
        // Raid saves use Newtonsoft's StringEnumConverter, which ignores JsonEnumName.
        // Match the server's declared enum name while retaining the reserved numeric ID.
        var hacking = skills.Fields.Single(f => f.Name == "SignalsIntelligence");
        const string enumMemberName = "System.Runtime.Serialization.EnumMemberAttribute";
        var enumMember = hacking.CustomAttributes.FirstOrDefault(a =>
            a.AttributeType.FullName == enumMemberName
        );
        if (enumMember == null)
        {
            // Resolve against the game's framework, not the framework hosting an offline test.
            var serialization = assembly.MainModule.AssemblyResolver.Resolve(
                new AssemblyNameReference("System.Runtime.Serialization", new Version(4, 0, 0, 0))
            );
            var constructor = serialization
                .MainModule.GetType(enumMemberName)
                .Methods.Single(m => m.IsConstructor && !m.IsStatic && !m.HasParameters);
            enumMember = new CustomAttribute(assembly.MainModule.ImportReference(constructor));
            hacking.CustomAttributes.Add(enumMember);
        }

        for (var i = enumMember.Properties.Count - 1; i >= 0; i--)
        {
            if (enumMember.Properties[i].Name == "Value")
            {
                enumMember.Properties.RemoveAt(i);
            }
        }

        enumMember.Properties.Add(
            new Mono.Cecil.CustomAttributeNamedArgument(
                "Value",
                new CustomAttributeArgument(
                    assembly.MainModule.TypeSystem.String,
                    "SignalsIntelligence"
                )
            )
        );
        var buffs = assembly.MainModule.GetType("EFT.EBuffId");
        AddReserved(ref assembly, buffs, "SignalsBearingAccuracy", "SignalsBearingAccuracy", 1031);
        AddReserved(ref assembly, buffs, "SignalsTuningTolerance", "SignalsTuningTolerance", 1032);
        AddReserved(ref assembly, buffs, "SignalsReadingMemory", "SignalsReadingMemory", 1033);
    }

    private static void AddReserved(
        ref AssemblyDefinition assembly,
        TypeDefinition type,
        string name,
        string jsonName,
        int value
    )
    {
        var existing = type.Fields.FirstOrDefault(f =>
            f.HasConstant && Convert.ToInt32(f.Constant) == value
        );
        if (existing != null)
        {
            if (existing.Name != name)
            {
                throw new InvalidOperationException(
                    $"Hacking enum collision: {type.FullName} {value} is {existing.Name}"
                );
            }

            return;
        }

        if (type.Fields.Any(f => f.Name == name))
        {
            throw new InvalidOperationException($"Hacking enum name collision: {name}");
        }

        var field = CreateNewEnum(ref assembly, jsonName, name, type, value);
        if (type.Fields.First(f => f.Name == "value__").FieldType.MetadataType == MetadataType.Byte)
        {
            field.Constant = (byte)value;
        }

        type.Fields.Add(field);
    }
}
