namespace EFT;

public sealed class GamePlayerOwner : PlayerOwner
{
    public static Player? MyPlayer { get; set; }
    public static bool IgnoreInputWithKeepResetLook { get; set; }
    public static bool IgnoreInputInNPCDialog { get; set; }
}

public sealed class Il2CppStructArray<T>(params T[] values)
{
    public Span<T> AsSpan() => values;
}
