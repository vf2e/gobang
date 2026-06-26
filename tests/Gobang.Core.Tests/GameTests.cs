using Gobang.Models;
using Gobang.Services;
using Xunit;

namespace Gobang.Core.Tests;

public class WinCheckerTests
{
    private readonly WinChecker _checker = new();

    [Fact]
    public void TryGetWinningLine_HorizontalFive_ReturnsTrue()
    {
        var board = new GameBoard();
        for (var column = 0; column < 5; column++)
            board.SetStone(7, column, Stone.Black);

        var last = new BoardPosition(7, 4);
        var won = _checker.TryGetWinningLine(board, last, out var line);

        Assert.True(won);
        Assert.Equal(5, line.Count);
    }

    [Fact]
    public void TryGetWinningLine_DiagonalFive_ReturnsTrue()
    {
        var board = new GameBoard();
        for (var i = 0; i < 5; i++)
            board.SetStone(i, i, Stone.White);

        var won = _checker.TryGetWinningLine(board, new BoardPosition(4, 4), out _);
        Assert.True(won);
    }

    [Fact]
    public void WouldWin_BlockedFour_ReturnsFalse()
    {
        var board = new GameBoard();
        board.SetStone(7, 0, Stone.Black);
        board.SetStone(7, 1, Stone.Black);
        board.SetStone(7, 2, Stone.Black);
        board.SetStone(7, 3, Stone.Black);
        board.SetStone(7, 4, Stone.White);

        Assert.False(_checker.WouldWin(board, new BoardPosition(7, 4), Stone.Black));
    }
}

public class ForbiddenMoveCheckerTests
{
    private readonly ForbiddenMoveChecker _checker = new();

    [Fact]
    public void IsForbidden_Overline_ReturnsTrue()
    {
        var board = new GameBoard();
        for (var column = 0; column < 5; column++)
            board.SetStone(7, column, Stone.Black);

        var forbidden = _checker.IsForbidden(board, new BoardPosition(7, 5), out var kind);

        Assert.True(forbidden);
        Assert.Equal(ForbiddenMoveKind.Overline, kind);
    }

    [Fact]
    public void IsForbidden_DoubleThree_ReturnsTrue()
    {
        var board = new GameBoard();
        board.SetStone(7, 6, Stone.Black);
        board.SetStone(7, 8, Stone.Black);
        board.SetStone(6, 7, Stone.Black);
        board.SetStone(8, 7, Stone.Black);

        var forbidden = _checker.IsForbidden(board, new BoardPosition(7, 7), out var kind);

        Assert.True(forbidden);
        Assert.Equal(ForbiddenMoveKind.DoubleThree, kind);
    }

    [Fact]
    public void IsExactFiveWin_FiveInRow_ReturnsTrue()
    {
        var board = new GameBoard();
        for (var column = 3; column <= 7; column++)
            board.SetStone(7, column, Stone.Black);

        Assert.True(_checker.IsExactFiveWin(board, new BoardPosition(7, 7)));
    }
}

public class GameEngineTests
{
    [Fact]
    public void TryPlay_FiveInRow_EndsGame()
    {
        var engine = new GameEngine();
        engine.NewGame();

        engine.TryPlay(new BoardPosition(7, 7), out _);
        engine.TryPlay(new BoardPosition(6, 6), out _);
        engine.TryPlay(new BoardPosition(7, 8), out _);
        engine.TryPlay(new BoardPosition(6, 7), out _);
        engine.TryPlay(new BoardPosition(7, 9), out _);
        engine.TryPlay(new BoardPosition(6, 8), out _);
        engine.TryPlay(new BoardPosition(7, 10), out _);
        engine.TryPlay(new BoardPosition(6, 9), out _);
        var played = engine.TryPlay(new BoardPosition(7, 11), out _);

        Assert.True(played);
        Assert.Equal(GamePhase.BlackWins, engine.Phase);
        Assert.Equal(5, engine.WinningLine.Count);
    }

    [Fact]
    public void TryUndo_RestoresCurrentPlayer()
    {
        var engine = new GameEngine();
        engine.NewGame();
        engine.TryPlay(new BoardPosition(7, 7), out _);

        Assert.Equal(Stone.White, engine.CurrentPlayer);
        Assert.True(engine.TryUndo(out _));
        Assert.Equal(Stone.Black, engine.CurrentPlayer);
        Assert.True(engine.Board.IsEmpty(7, 7));
    }

    [Fact]
    public void TryPlay_ForbiddenMove_IsRejected()
    {
        var engine = new GameEngine();
        engine.Configure(GameOptions.WithForbiddenMoves);
        engine.NewGame();

        engine.Board.SetStone(7, 6, Stone.Black);
        engine.Board.SetStone(7, 8, Stone.Black);
        engine.Board.SetStone(6, 7, Stone.Black);
        engine.Board.SetStone(8, 7, Stone.Black);

        var played = engine.TryPlay(new BoardPosition(7, 7), out var error);

        Assert.False(played);
        Assert.Contains("三三", error);
    }
}

public class GobangAiServiceTests
{
    [Fact]
    public async Task GetBestMoveAsync_BlocksOpponentWin()
    {
        var ai = new GobangAiService();
        var board = new GameBoard();

        board.SetStone(7, 7, Stone.White);
        board.SetStone(6, 6, Stone.Black);
        board.SetStone(7, 8, Stone.White);
        board.SetStone(6, 7, Stone.Black);
        board.SetStone(7, 9, Stone.White);
        board.SetStone(6, 8, Stone.Black);
        board.SetStone(7, 10, Stone.White);

        var move = await ai.GetBestMoveAsync(board, Stone.Black, AiDifficulty.Expert, GameOptions.Standard);
        Assert.NotNull(move);
        Assert.True(move.Value.Row == 7 && (move.Value.Column == 6 || move.Value.Column == 11));
    }

    [Fact]
    public async Task GetBestMoveAsync_WithForbiddenRules_AvoidsForbiddenMove()
    {
        var ai = new GobangAiService();
        var board = new GameBoard();

        for (var column = 0; column < 5; column++)
            board.SetStone(7, column, Stone.Black);

        board.SetStone(6, 6, Stone.White);
        board.SetStone(8, 0, Stone.White);

        var move = await ai.GetBestMoveAsync(board, Stone.Black, AiDifficulty.Expert, GameOptions.WithForbiddenMoves);
        Assert.NotNull(move);
        Assert.NotEqual(new BoardPosition(7, 5), move.Value);
    }
}
