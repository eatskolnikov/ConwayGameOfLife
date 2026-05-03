using ConwayGameOfLife.Models;

namespace ConwayGameOfLife.Services;

/// <summary>
/// Conway transition rules on a finite hard-border grid (dead outside bounds).
/// Complexity per cell check: O(1); full-board neighbor scan is O(width × height).
/// </summary>
public static class ConwayRules
{
    public static bool IsLive(BoardState board, int row, int column) =>
        (uint)row < (uint)board.Height && (uint)column < (uint)board.Width &&
        board.LiveCells.Contains(new CellCoordinate(row, column));

    /// <summary>Counts live neighbors in the eight surrounding cells (inside the board only).</summary>
    public static int CountLiveNeighbors(BoardState board, int row, int column)
    {
        var count = 0;
        for (var dr = -1; dr <= 1; dr++)
        for (var dc = -1; dc <= 1; dc++)
        {
            if (dr == 0 && dc == 0)
                continue;
            var r = row + dr;
            var c = column + dc;
            if (IsLive(board, r, c))
                count++;
        }

        return count;
    }

    /// <summary>Whether the cell should be alive in the next generation.</summary>
    public static bool NextAlive(bool currentlyAlive, int liveNeighborCount) =>
        liveNeighborCount == 3 || (currentlyAlive && liveNeighborCount == 2);
}
