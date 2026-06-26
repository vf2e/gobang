using Gobang.Models;

namespace Gobang.Services;

public sealed class GobangAiService : IGameAiService
{
    private readonly WinChecker _winChecker = new();
    private readonly ForbiddenMoveChecker _forbiddenChecker = new();
    private readonly PatternEvaluator _evaluator = new();
    private readonly Random _random = new();

    public Task<BoardPosition?> GetBestMoveAsync(
        GameBoard board,
        Stone aiStone,
        AiDifficulty difficulty,
        GameOptions options,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Search(board, aiStone, difficulty, options, cancellationToken), cancellationToken);
    }

    private BoardPosition? Search(
        GameBoard board,
        Stone aiStone,
        AiDifficulty difficulty,
        GameOptions options,
        CancellationToken cancellationToken)
    {
        var settings = GetSearchSettings(difficulty);
        var deadline = DateTime.UtcNow.AddMilliseconds(settings.TimeBudgetMs);
        var opponent = Opponent(aiStone);
        var candidates = GetLegalCandidates(board, aiStone, options);
        if (candidates.Count == 0)
            return new BoardPosition(board.Size / 2, board.Size / 2);

        var ordered = OrderCandidates(board, candidates, aiStone, opponent, options).ToList();
        var fallback = ordered.FirstOrDefault();

        foreach (var position in ordered)
        {
            if (IsExpired(deadline))
                return fallback;

            cancellationToken.ThrowIfCancellationRequested();

            if (WouldWin(board, position, aiStone, options))
                return position;
        }

        foreach (var position in ordered)
        {
            if (IsExpired(deadline))
                return fallback;

            cancellationToken.ThrowIfCancellationRequested();

            if (WouldWin(board, position, opponent, options))
                return position;
        }

        if (difficulty == AiDifficulty.Beginner && _random.NextDouble() < 0.22)
        {
            var randomPool = ordered.Take(settings.TopN).ToList();
            return randomPool[_random.Next(randomPool.Count)];
        }

        if (IsExpired(deadline))
            return fallback;

        // 固定深度搜索：难度严格随 depth / 分支 / 时限递增，避免「迭代加深未完成反而更弱」
        var (move, completed) = SearchAtDepth(
            board, ordered, settings.SearchDepth, settings.TopN, settings.BranchFactor,
            aiStone, opponent, options, deadline, cancellationToken);

        return completed && move is not null ? move : fallback;
    }

    private (BoardPosition? Move, bool Completed) SearchAtDepth(
        GameBoard board,
        IReadOnlyList<BoardPosition> orderedCandidates,
        int depth,
        int topN,
        int branchFactor,
        Stone aiStone,
        Stone opponent,
        GameOptions options,
        DateTime deadline,
        CancellationToken cancellationToken)
    {
        var ordered = orderedCandidates.Take(topN).ToList();
        if (ordered.Count == 0)
            return (null, false);

        BoardPosition? bestMove = ordered[0];
        var bestScore = int.MinValue;
        var alpha = int.MinValue / 2;
        var beta = int.MaxValue / 2;
        var completed = true;

        foreach (var move in ordered)
        {
            if (IsExpired(deadline))
            {
                completed = false;
                break;
            }

            cancellationToken.ThrowIfCancellationRequested();

            var next = board.Clone();
            next.SetStone(move, aiStone);
            var (rawScore, childCompleted) = Negamax(
                next, depth - 1, -beta, -alpha, opponent, aiStone,
                branchFactor, options, deadline, cancellationToken);

            if (!childCompleted)
                completed = false;

            var score = -rawScore;
            if (score > bestScore)
            {
                bestScore = score;
                bestMove = move;
            }

            alpha = Math.Max(alpha, score);
        }

        return (bestMove, completed);
    }

    private (int Score, bool Completed) Negamax(
        GameBoard board,
        int depth,
        int alpha,
        int beta,
        Stone current,
        Stone aiStone,
        int branchFactor,
        GameOptions options,
        DateTime deadline,
        CancellationToken cancellationToken)
    {
        if (IsExpired(deadline))
            return (_evaluator.Evaluate(board, aiStone), false);

        cancellationToken.ThrowIfCancellationRequested();

        var opponent = Opponent(current);
        if (depth == 0)
            return (_evaluator.Evaluate(board, aiStone), true);

        var candidates = GetLegalCandidates(board, current, options);
        if (candidates.Count == 0)
            return (_evaluator.Evaluate(board, aiStone), true);

        var branchLimit = Math.Min(branchFactor, depth >= 4 ? branchFactor : branchFactor - 1);
        var completed = true;
        var best = int.MinValue / 2;

        foreach (var move in OrderCandidates(board, candidates, current, opponent, options).Take(branchLimit))
        {
            if (IsExpired(deadline))
                return (best == int.MinValue / 2 ? _evaluator.Evaluate(board, aiStone) : best, false);

            if (WouldWin(board, move, current, options))
                return (ScoreTable.Win - (10 - depth), true);

            var next = board.Clone();
            next.SetStone(move, current);
            var (score, childCompleted) = Negamax(
                next, depth - 1, -beta, -alpha, opponent, aiStone,
                branchFactor, options, deadline, cancellationToken);

            if (!childCompleted)
                completed = false;

            best = Math.Max(best, -score);
            alpha = Math.Max(alpha, best);
            if (alpha >= beta)
                break;
        }

        return (best, completed);
    }

    private static bool IsExpired(DateTime deadline) => DateTime.UtcNow >= deadline;

    private List<BoardPosition> GetLegalCandidates(GameBoard board, Stone player, GameOptions options)
    {
        var candidates = CandidateGenerator.GetCandidates(board);
        if (!options.EnableForbiddenMoves || player != Stone.Black)
            return candidates;

        return candidates
            .Where(p => !_forbiddenChecker.IsForbidden(board, p, out _))
            .ToList();
    }

    private bool WouldWin(GameBoard board, BoardPosition position, Stone stone, GameOptions options)
    {
        if (stone == Stone.Black && options.EnableForbiddenMoves)
            return _forbiddenChecker.WouldWinExactlyFive(board, position);

        return _winChecker.WouldWin(board, position, stone);
    }

    private IEnumerable<BoardPosition> OrderCandidates(
        GameBoard board,
        IReadOnlyList<BoardPosition> candidates,
        Stone player,
        Stone opponent,
        GameOptions options)
    {
        return candidates
            .Select(p => (Position: p, Score: CandidateScore(board, p, player, opponent, options)))
            .OrderByDescending(x => x.Score)
            .ThenBy(x => Math.Abs(x.Position.Row - board.Size / 2) + Math.Abs(x.Position.Column - board.Size / 2))
            .Select(x => x.Position);
    }

    private int CandidateScore(GameBoard board, BoardPosition position, Stone player, Stone opponent, GameOptions options)
    {
        var score = 0;
        if (WouldWin(board, position, player, options))
            score += ScoreTable.Win;
        if (WouldWin(board, position, opponent, options))
            score += ScoreTable.Win - 1;

        if (options.EnableForbiddenMoves && player == Stone.Black
            && _forbiddenChecker.IsForbidden(board, position, out _))
            return int.MinValue / 4;

        var probe = board.Clone();
        probe.SetStone(position, player);
        score += _evaluator.Evaluate(probe, player) / 8;
        return score;
    }

    /// <summary>
    /// 难度参数单调递增：SearchDepth、TopN、BranchFactor、TimeBudgetMs 均随等级提升。
    /// </summary>
    private static SearchSettings GetSearchSettings(AiDifficulty difficulty)
        => difficulty switch
        {
            AiDifficulty.Beginner => new(SearchDepth: 3, TopN: 8, BranchFactor: 6, TimeBudgetMs: 700),
            AiDifficulty.Normal => new(SearchDepth: 4, TopN: 10, BranchFactor: 8, TimeBudgetMs: 1400),
            AiDifficulty.Expert => new(SearchDepth: 5, TopN: 11, BranchFactor: 9, TimeBudgetMs: 2800),
            AiDifficulty.Master => new(SearchDepth: 6, TopN: 12, BranchFactor: 10, TimeBudgetMs: 5000),
            _ => new(SearchDepth: 4, TopN: 10, BranchFactor: 8, TimeBudgetMs: 1400)
        };

    private static Stone Opponent(Stone stone)
        => stone == Stone.Black ? Stone.White : Stone.Black;

    private readonly record struct SearchSettings(
        int SearchDepth,
        int TopN,
        int BranchFactor,
        int TimeBudgetMs);
}
