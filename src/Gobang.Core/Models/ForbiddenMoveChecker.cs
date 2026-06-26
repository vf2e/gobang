using System.Text;

namespace Gobang.Models;

/// <summary>
/// 专业规则黑棋禁手判定：长连、三三、四四（仅对黑棋落子点生效）。
/// </summary>
public sealed class ForbiddenMoveChecker
{
    private static readonly (int Dr, int Dc)[] Directions =
    [
        (0, 1),
        (1, 0),
        (1, 1),
        (1, -1)
    ];

    public bool IsForbidden(GameBoard board, BoardPosition position, out ForbiddenMoveKind kind)
    {
        kind = ForbiddenMoveKind.None;

        if (!board.IsEmpty(position))
            return false;

        var probe = board.Clone();
        probe.SetStone(position, Stone.Black);

        if (HasOverline(probe, position))
        {
            kind = ForbiddenMoveKind.Overline;
            return true;
        }

        var openThreeDirections = 0;
        var fourDirections = 0;

        foreach (var (dr, dc) in Directions)
        {
            var line = BuildLine(probe, position, dr, dc);
            if (ContainsOpenThree(line))
                openThreeDirections++;

            if (ContainsFour(line))
                fourDirections++;
        }

        if (openThreeDirections >= 2)
        {
            kind = ForbiddenMoveKind.DoubleThree;
            return true;
        }

        if (fourDirections >= 2)
        {
            kind = ForbiddenMoveKind.DoubleFour;
            return true;
        }

        return false;
    }

    public bool IsExactFiveWin(GameBoard board, BoardPosition position)
    {
        if (board[position] != Stone.Black)
            return false;

        foreach (var (dr, dc) in Directions)
        {
            if (CountConsecutive(board, position, dr, dc, Stone.Black) == 5)
                return true;
        }

        return false;
    }

    public bool WouldWinExactlyFive(GameBoard board, BoardPosition position)
    {
        if (!board.IsEmpty(position))
            return false;

        var probe = board.Clone();
        probe.SetStone(position, Stone.Black);

        foreach (var (dr, dc) in Directions)
        {
            var count = CountConsecutive(probe, position, dr, dc, Stone.Black);
            if (count == 5)
                return true;
        }

        return false;
    }

    private static bool HasOverline(GameBoard board, BoardPosition position)
    {
        foreach (var (dr, dc) in Directions)
        {
            if (CountConsecutive(board, position, dr, dc, Stone.Black) > 5)
                return true;
        }

        return false;
    }

    private static int CountConsecutive(GameBoard board, BoardPosition origin, int dr, int dc, Stone stone)
    {
        var count = 1;
        count += Walk(board, origin, dr, dc, stone);
        count += Walk(board, origin, -dr, -dc, stone);
        return count;
    }

    private static int Walk(GameBoard board, BoardPosition start, int dr, int dc, Stone stone)
    {
        var total = 0;
        var row = start.Row + dr;
        var column = start.Column + dc;

        while (row >= 0 && row < board.Size && column >= 0 && column < board.Size
               && board[row, column] == stone)
        {
            total++;
            row += dr;
            column += dc;
        }

        return total;
    }

    private static string BuildLine(GameBoard board, BoardPosition center, int dr, int dc, int radius = 4)
    {
        var builder = new StringBuilder(radius * 2 + 1);
        for (var i = -radius; i <= radius; i++)
        {
            var row = center.Row + i * dr;
            var column = center.Column + i * dc;
            builder.Append(ToSymbol(board, row, column));
        }

        return builder.ToString();
    }

    private static char ToSymbol(GameBoard board, int row, int column)
    {
        if (row < 0 || row >= board.Size || column < 0 || column >= board.Size)
            return 'N';

        return board[row, column] switch
        {
            Stone.Black => 'B',
            Stone.White => 'W',
            _ => '.'
        };
    }

    private static bool ContainsOpenThree(string line)
    {
        const int center = 4;
        ReadOnlySpan<string> patterns =
        [
            ".BBB.",
            ".BB.B.",
            ".B.BB.",
            "B.BB.",
            "BB.B."
        ];

        foreach (var pattern in patterns)
        {
            if (PatternIncludesCenter(line, pattern, center))
                return true;
        }

        return false;
    }

    private static bool ContainsFour(string line)
    {
        const int center = 4;
        ReadOnlySpan<string> patterns =
        [
            ".BBBB",
            "BBBB.",
            "BBB.B",
            "BB.BB",
            "B.BBB",
            "B.B.BB",
            "BB.B.B"
        ];

        foreach (var pattern in patterns)
        {
            if (PatternIncludesCenter(line, pattern, center))
                return true;
        }

        return false;
    }

    private static bool PatternIncludesCenter(string line, string pattern, int centerIndex)
    {
        for (var start = 0; start <= line.Length - pattern.Length; start++)
        {
            if (start > centerIndex || start + pattern.Length <= centerIndex)
                continue;

            var matched = true;
            for (var i = 0; i < pattern.Length; i++)
            {
                var lineChar = line[start + i];
                var patternChar = pattern[i];
                if (patternChar == 'B' || patternChar == 'W' || patternChar == '.')
                {
                    if (lineChar != patternChar)
                    {
                        matched = false;
                        break;
                    }
                }
                else if (patternChar == 'N')
                {
                    if (lineChar != 'N')
                    {
                        matched = false;
                        break;
                    }
                }
            }

            if (matched)
                return true;
        }

        return false;
    }
}
