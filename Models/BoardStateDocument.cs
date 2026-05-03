namespace ConwayGameOfLife.Models;

/// <summary>
/// JSON DTO for board upload/response (camelCase in HTTP). Maps to <see cref="BoardState"/> via <see cref="ToBoardState"/> / <see cref="FromBoardState"/>.
/// </summary>
public sealed class BoardStateDocument
{
    public int Width { get; set; }
    public int Height { get; set; }
    public List<CellCoordinate> LiveCells { get; set; } = [];

    public BoardState ToBoardState() =>
        BoardState.Create(Width, Height, LiveCells);

    public static BoardStateDocument FromBoardState(BoardState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new BoardStateDocument
        {
            Width = state.Width,
            Height = state.Height,
            LiveCells = state.LiveCells.OrderBy(c => c.Row).ThenBy(c => c.Column).ToList()
        };
    }
}
