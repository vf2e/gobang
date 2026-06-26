using Gobang.Models;

namespace Gobang.Services;

public interface IGameAiService
{
    Task<BoardPosition?> GetBestMoveAsync(
        GameBoard board,
        Stone aiStone,
        AiDifficulty difficulty,
        GameOptions options,
        CancellationToken cancellationToken = default);
}
