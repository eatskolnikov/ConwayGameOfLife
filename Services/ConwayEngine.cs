using ConwayGameOfLife.Models;

namespace ConwayGameOfLife.Services;

/// <summary>
/// Advances a <see cref="BoardState"/> by one Conway generation (O(width × height) per step).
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
}
