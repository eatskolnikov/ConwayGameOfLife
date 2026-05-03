namespace ConwayGameOfLife.Models;

/// <summary>
/// Immutable snapshot of a finite Conway board: explicit width/height and a set of live cells (sparse inside the rectangle).
/// For JSON over HTTP use <see cref="BoardStateDocument"/> (width, height, liveCells with row/column).
/// </summary>
public sealed class BoardState : IEquatable<BoardState>
{
    private readonly HashSet<CellCoordinate> _liveCells;

    public int Width { get; }
    public int Height { get; }
    public IReadOnlySet<CellCoordinate> LiveCells => _liveCells;

    private BoardState(int width, int height, HashSet<CellCoordinate> liveCells)
    {
        Width = width;
        Height = height;
        _liveCells = liveCells;
    }

    /// <summary>
    /// Creates a board after validating dimensions and that every live cell lies inside [0, Height) x [0, Width).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Width or height is not positive.</exception>
    /// <exception cref="ArgumentException">A cell is out of bounds or duplicate coordinates were supplied.</exception>
    public static BoardState Create(int width, int height, IEnumerable<CellCoordinate> liveCells)
    {
        if (width < 1)
            throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be at least 1.");
        if (height < 1)
            throw new ArgumentOutOfRangeException(nameof(height), height, "Height must be at least 1.");

        ArgumentNullException.ThrowIfNull(liveCells);

        var set = new HashSet<CellCoordinate>();
        foreach (var cell in liveCells)
        {
            if (cell.Row < 0 || cell.Row >= height || cell.Column < 0 || cell.Column >= width)
                throw new ArgumentException(
                    $"Live cell ({cell.Row},{cell.Column}) is outside the {height}x{width} board.",
                    nameof(liveCells));

            if (!set.Add(cell))
                throw new ArgumentException(
                    $"Duplicate live cell ({cell.Row},{cell.Column}).",
                    nameof(liveCells));
        }

        return new BoardState(width, height, set);
    }

    public bool Equals(BoardState? other) =>
        other is not null && Width == other.Width && Height == other.Height && _liveCells.SetEquals(other._liveCells);

    public override bool Equals(object? obj) => obj is BoardState other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Width);
        hash.Add(Height);
        foreach (var c in _liveCells.OrderBy(x => x.Row).ThenBy(x => x.Column))
            hash.Add(c);
        return hash.ToHashCode();
    }
}
