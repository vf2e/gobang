namespace Gobang.Models;

public sealed class GameOptions
{
    public bool EnableForbiddenMoves { get; init; }

    public static GameOptions Standard => new();

    public static GameOptions WithForbiddenMoves => new() { EnableForbiddenMoves = true };
}

public enum ForbiddenMoveKind
{
    None,
    Overline,
    DoubleThree,
    DoubleFour
}
