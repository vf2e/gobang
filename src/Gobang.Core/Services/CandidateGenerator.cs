using Gobang.Models;

namespace Gobang.Services;

internal static class CandidateGenerator
{
    private static readonly (int Dr, int Dc)[] Offsets =
    [
        (-2, -2), (-2, -1), (-2, 0), (-2, 1), (-2, 2),
        (-1, -2), (-1, -1), (-1, 0), (-1, 1), (-1, 2),
        (0, -2), (0, -1), (0, 1), (0, 2),
        (1, -2), (1, -1), (1, 0), (1, 1), (1, 2),
        (2, -2), (2, -1), (2, 0), (2, 1), (2, 2)
    ];

    public static List<BoardPosition> GetCandidates(GameBoard board)
    {
        var hasStone = false;
        for (var row = 0; row < board.Size; row++)
        {
            for (var column = 0; column < board.Size; column++)
            {
                if (board[row, column] != Stone.Empty)
                {
                    hasStone = true;
                    break;
                }
            }

            if (hasStone)
                break;
        }

        if (!hasStone)
            return [new BoardPosition(board.Size / 2, board.Size / 2)];

        var set = new HashSet<BoardPosition>();
        for (var row = 0; row < board.Size; row++)
        {
            for (var column = 0; column < board.Size; column++)
            {
                if (board[row, column] == Stone.Empty)
                    continue;

                foreach (var (dr, dc) in Offsets)
                {
                    var nr = row + dr;
                    var nc = column + dc;
                    if (nr < 0 || nr >= board.Size || nc < 0 || nc >= board.Size)
                        continue;

                    if (board.IsEmpty(nr, nc))
                        set.Add(new BoardPosition(nr, nc));
                }
            }
        }

        return set.ToList();
    }
}
