using ConwayGameOfLife.Models;

namespace ConwayGameOfLife.Services;

public interface IBoardService
{
    Task<Guid> CreateBoardAsync(BoardStateDocument initialState, CancellationToken cancellationToken = default);

    Task<BoardStateDocument?> GetBoardAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BoardStateDocument?> AdvanceOneAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BoardStateDocument?> AdvanceByAsync(Guid id, int generations, CancellationToken cancellationToken = default);

    /// <summary>
    /// Computes a stable final state from the current persisted board and, if found, persists it.
    /// On failure the stored board is left unchanged.
    /// </summary>
    Task<(bool ok, BoardStateDocument? state, string? error)> TryFinalizeAsync(Guid id, int maxIterations, CancellationToken cancellationToken = default);
}
