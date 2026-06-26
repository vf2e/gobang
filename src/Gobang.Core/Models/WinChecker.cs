namespace Gobang.Models;

public sealed class WinChecker
{
    private static readonly (int Dr, int Dc)[] Directions =
    [
        (0, 1),
        (1, 0),
        (1, 1),
        (1, -1)
    ];

    public bool TryGetWinningLine(GameBoard board, BoardPosition lastMove, out IReadOnlyList<BoardPosition> line)
    {
        line = Array.Empty<BoardPosition>();
        var stone = board[lastMove];
        if (stone == Stone.Empty)
            return false;

        foreach (var (dr, dc) in Directions)
        {
            var cells = CollectLine(board, lastMove, stone, dr, dc);
            if (cells.Count >= 5)
            {
                line = cells;
                return true;
            }
        }

        return false;
    }

    public bool WouldWin(GameBoard board, BoardPosition position, Stone stone)
    {
        if (!board.IsEmpty(position))
            return false;

        var probe = board.Clone();
        probe.SetStone(position, stone);
        return TryGetWinningLine(probe, position, out _);
    }

    private static List<BoardPosition> CollectLine(
        GameBoard board,
        BoardPosition origin,
        Stone stone,
        int dr,
        int dc)
    {
        var line = new List<BoardPosition> { origin };

        line.InsertRange(0, Walk(board, origin, stone, -dr, -dc));
        line.AddRange(Walk(board, origin, stone, dr, dc));
        return line;
    }

    private static IEnumerable<BoardPosition> Walk(
        GameBoard board,
        BoardPosition start,
        Stone stone,
        int dr,
        int dc)
    {
        var row = start.Row + dr;
        var column = start.Column + dc;

        while (row >= 0 && row < board.Size && column >= 0 && column < board.Size
               && board[row, column] == stone)
        {
            yield return new BoardPosition(row, column);
            row += dr;
            column += dc;
        }
    }
}
