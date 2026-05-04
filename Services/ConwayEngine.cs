using ConwayGameOfLife.Models;

namespace ConwayGameOfLife.Services;

/// <summary>
/// Conway stepping on a finite board. Each generation scans the full grid (O(width × height));
/// live cells are stored sparsely in <see cref="BoardState"/> but neighbor counts use that dense scan.
/// </summary>
public static class ConwayEngine
{
    public static BoardState NextState(BoardState current)
    {
        ArgumentNullException.ThrowIfNull(current);

        var nextLive = new List<CellCoordinate>();
        for (var row = 0; row < current.Height; row++)
        for (var col = 0; col < current.Width; col++)
        {
            var alive = ConwayRules.IsLive(current, row, col);
            var n = ConwayRules.CountLiveNeighbors(current, row, col);
            if (ConwayRules.NextAlive(alive, n))
                nextLive.Add(new CellCoordinate(row, col));
        }

        return BoardState.Create(current.Width, current.Height, nextLive);
    }

    /// <summary>Applies <see cref="NextState"/> exactly <paramref name="generations"/> times (0 is a no-op).</summary>
    public static BoardState AdvanceBy(BoardState current, int generations)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (generations < 0)
            throw new ArgumentOutOfRangeException(nameof(generations), generations, "Generations cannot be negative.");

        var state = current;
        for (var i = 0; i < generations; i++)
            state = NextState(state);
        return state;
    }

    /// <summary>
    /// Repeatedly applies <see cref="NextState"/> until the board is unchanged (still life, period 1) or <paramref name="maxIterations"/> is reached.
    /// Oscillators with period &gt; 1 never satisfy <c>next.Equals(state)</c> and therefore return <c>ReachedStable: false</c>.
    /// </summary>
    /// <param name="initial">Board to evolve.</param>
    /// <param name="maxIterations">Maximum generations to evaluate (must be ≥ 1).</param>
    public static StableRunResult TryAdvanceUntilStable(BoardState initial, int maxIterations)
    {
        ArgumentNullException.ThrowIfNull(initial);
        if (maxIterations < 1)
            throw new ArgumentOutOfRangeException(nameof(maxIterations), maxIterations, "Must be at least 1.");

        var state = initial;
        for (var i = 0; i < maxIterations; i++)
        {
            var next = NextState(state);
            if (next.Equals(state))
                return new StableRunResult(true, state, i + 1);
            state = next;
        }

        return new StableRunResult(false, state, maxIterations);
    }
}

/// <summary>Result of <see cref="ConwayEngine.TryAdvanceUntilStable"/>.</summary>
/// <param name="ReachedStable">True if a fixed point was reached (two identical consecutive generations).</param>
/// <param name="Board">The stable board when <paramref name="ReachedStable"/> is true; otherwise the board after <paramref name="GenerationsTried"/> steps.</param>
/// <param name="GenerationsTried">Number of <see cref="ConwayEngine.NextState"/> evaluations performed.</param>
public readonly record struct StableRunResult(bool ReachedStable, BoardState Board, int GenerationsTried);
