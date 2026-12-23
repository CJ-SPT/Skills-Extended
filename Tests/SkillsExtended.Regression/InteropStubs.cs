global using DamageEffects = System.Collections.Generic.Dictionary<EFT.InventoryLogic.EDamageEffectType, JsonType.DamageEffectSpecification>;

// Bind the production IL2CPP signatures to the offline fixture's managed substitutes.
public sealed class Il2CppReferenceArray<T>(T[] items) : List<T>(items)
{
    public static implicit operator Il2CppReferenceArray<T>(T[] items) => new(items);
}

public static class InteropCasts
{
    public static T TryCast<T>(this object value) where T : class => value as T;
}

namespace SkillsExtended.Skills.Signals
{
    public class SignalsView : UnityEngine.Object
    {
        public static SignalsView Current;
        public bool InRaid;
    }
}

namespace SkillsExtended.DeveloperTools
{
    public class SkillsDeveloperEditor
    {
        public static SkillsDeveloperEditor Current;
        public bool IsOpen, Looking;
    }
}
