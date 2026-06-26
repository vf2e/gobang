namespace Gobang.Models;

public sealed class GameEngine
{
    private readonly WinChecker _winChecker = new();
    private readonly ForbiddenMoveChecker _forbiddenChecker = new();
    private readonly List<Move> _moves = new();
    private GameOptions _options = GameOptions.Standard;

    public GameEngine(int boardSize = GameBoard.DefaultSize)
    {
        Board = new GameBoard(boardSize);
        CurrentPlayer = Stone.Black;
        Phase = GamePhase.Ready;
    }

    public GameBoard Board { get; }

    public IReadOnlyList<Move> Moves => _moves;

    public Stone CurrentPlayer { get; private set; }

    public GamePhase Phase { get; private set; }

    public GameOptions Options => _options;

    public IReadOnlyList<BoardPosition> WinningLine { get; private set; } = Array.Empty<BoardPosition>();

    public BoardPosition? LastMove { get; private set; }

    public void Configure(GameOptions options) => _options = options;

    public void NewGame(Stone startingPlayer = Stone.Black)
    {
        Board.Clear();
        _moves.Clear();
        CurrentPlayer = startingPlayer;
        Phase = GamePhase.InProgress;
        WinningLine = Array.Empty<BoardPosition>();
        LastMove = null;
    }

    public bool CanPlayAt(BoardPosition position)
    {
        if (Phase != GamePhase.InProgress || !position.IsValid(Board.Size) || !Board.IsEmpty(position))
            return false;

        if (_options.EnableForbiddenMoves && CurrentPlayer == Stone.Black
            && _forbiddenChecker.IsForbidden(Board, position, out _))
            return false;

        return true;
    }

    public bool TryPlay(BoardPosition position, out string? error)
    {
        error = null;

        if (Phase != GamePhase.InProgress)
        {
            error = "对局已结束。";
            return false;
        }

        if (!position.IsValid(Board.Size))
        {
            error = "落子位置无效。";
            return false;
        }

        if (!Board.IsEmpty(position))
        {
            error = "该位置已有棋子。";
            return false;
        }

        if (_options.EnableForbiddenMoves && CurrentPlayer == Stone.Black)
        {
            if (_forbiddenChecker.IsForbidden(Board, position, out var kind))
            {
                error = DescribeForbiddenMove(kind);
                return false;
            }
        }

        Board.SetStone(position, CurrentPlayer);
        _moves.Add(new Move(position, CurrentPlayer));
        LastMove = position;

        if (IsWinningMove(position))
        {
            _winChecker.TryGetWinningLine(Board, position, out var line);
            WinningLine = line;
            Phase = CurrentPlayer == Stone.Black ? GamePhase.BlackWins : GamePhase.WhiteWins;
            return true;
        }

        if (Board.EmptyCount == 0)
        {
            Phase = GamePhase.Draw;
            return true;
        }

        CurrentPlayer = CurrentPlayer == Stone.Black ? Stone.White : Stone.Black;
        return true;
    }

    public bool TryUndo(out string? error)
    {
        error = null;

        if (_moves.Count == 0)
        {
            error = "没有可悔棋的步数。";
            return false;
        }

        if (Phase is GamePhase.BlackWins or GamePhase.WhiteWins or GamePhase.Draw)
        {
            Phase = GamePhase.InProgress;
            WinningLine = Array.Empty<BoardPosition>();
        }

        var last = _moves[^1];
        _moves.RemoveAt(_moves.Count - 1);
        Board.SetStone(last.Position, Stone.Empty);
        CurrentPlayer = last.Stone;
        LastMove = _moves.Count > 0 ? _moves[^1].Position : null;
        return true;
    }

    private bool IsWinningMove(BoardPosition position)
    {
        if (!_winChecker.TryGetWinningLine(Board, position, out _))
            return false;

        if (CurrentPlayer == Stone.Black && _options.EnableForbiddenMoves)
            return _forbiddenChecker.IsExactFiveWin(Board, position);

        return true;
    }

    private static string DescribeForbiddenMove(ForbiddenMoveKind kind)
        => kind switch
        {
            ForbiddenMoveKind.Overline => "长连禁手：黑棋不能形成六连及以上。",
            ForbiddenMoveKind.DoubleThree => "三三禁手：黑棋不能同时形成两个活三。",
            ForbiddenMoveKind.DoubleFour => "四四禁手：黑棋不能同时形成两个四。",
            _ => "该位置为禁手。"
        };
}
