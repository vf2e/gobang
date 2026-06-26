namespace Gobang.Models;

public enum Stone
{
    Empty = 0,
    Black = 1,
    White = 2
}

public enum GamePhase
{
    Ready,
    InProgress,
    BlackWins,
    WhiteWins,
    Draw
}

public enum AiDifficulty
{
    Beginner,
    Normal,
    Expert,
    Master
}

public enum PlayerKind
{
    Human,
    Ai
}

public readonly record struct BoardPosition(int Row, int Column)
{
    public static BoardPosition FromIndex(int index, int boardSize)
        => new(index / boardSize, index % boardSize);

    public int ToIndex(int boardSize) => Row * boardSize + Column;

    public bool IsValid(int boardSize)
        => Row >= 0 && Row < boardSize && Column >= 0 && Column < boardSize;
}

public readonly record struct Move(BoardPosition Position, Stone Stone);
