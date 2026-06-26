using Gobang.Models;

namespace Gobang.Services;

internal sealed class PatternEvaluator
{
    private static readonly (int Dr, int Dc)[] Directions =
    [
        (0, 1),
        (1, 0),
        (1, 1),
        (1, -1)
    ];

    public int Evaluate(GameBoard board, Stone perspective)
    {
        var opponent = perspective == Stone.Black ? Stone.White : Stone.Black;
        var score = 0;

        for (var row = 0; row < board.Size; row++)
        {
            for (var column = 0; column < board.Size; column++)
            {
                if (board[row, column] != perspective)
                    continue;

                foreach (var (dr, dc) in Directions)
                {
                    if (!IsLineStart(board, row, column, dr, dc, perspective))
                        continue;

                    score += ScoreLine(board, row, column, dr, dc, perspective);
                }
            }
        }

        for (var row = 0; row < board.Size; row++)
        {
            for (var column = 0; column < board.Size; column++)
            {
                if (board[row, column] != opponent)
                    continue;

                foreach (var (dr, dc) in Directions)
                {
                    if (!IsLineStart(board, row, column, dr, dc, opponent))
                        continue;

                    score -= ScoreLine(board, row, column, dr, dc, opponent);
                }
            }
        }

        return score;
    }

    private static bool IsLineStart(GameBoard board, int row, int column, int dr, int dc, Stone stone)
    {
        var pr = row - dr;
        var pc = column - dc;
        if (pr < 0 || pr >= board.Size || pc < 0 || pc >= board.Size)
            return true;

        return board[pr, pc] != stone;
    }

    private static int ScoreLine(GameBoard board, int row, int column, int dr, int dc, Stone stone)
    {
        var length = 1;
        var openEnds = 0;

        var pr = row - dr;
        var pc = column - dc;
        if (pr < 0 || pr >= board.Size || pc < 0 || pc >= board.Size)
            openEnds++;
        else if (board[pr, pc] == Stone.Empty)
            openEnds++;

        var r = row + dr;
        var c = column + dc;
        while (r >= 0 && r < board.Size && c >= 0 && c < board.Size && board[r, c] == stone)
        {
            length++;
            r += dr;
            c += dc;
        }

        if (r < 0 || r >= board.Size || c < 0 || c >= board.Size)
            openEnds++;
        else if (board[r, c] == Stone.Empty)
            openEnds++;

        return PatternScore(length, openEnds);
    }

    private static int PatternScore(int length, int openEnds)
    {
        if (length >= 5)
            return ScoreTable.Win;

        return (length, openEnds) switch
        {
            (4, 2) => ScoreTable.LiveFour,
            (4, 1) => ScoreTable.RushFour,
            (3, 2) => ScoreTable.LiveThree,
            (3, 1) => ScoreTable.SleepThree,
            (2, 2) => ScoreTable.LiveTwo,
            (2, 1) => ScoreTable.SleepTwo,
            _ => length
        };
    }
}
