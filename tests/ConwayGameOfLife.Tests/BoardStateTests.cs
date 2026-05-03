using System.Text.Json;
using ConwayGameOfLife.Models;

namespace ConwayGameOfLife.Tests;

public class BoardStateTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public void Create_accepts_all_dead_board_empty_live_cells()
    {
        var board = BoardState.Create(5, 4, Array.Empty<CellCoordinate>());
        Assert.Empty(board.LiveCells);
    }

    [Fact]
    public void Create_accepts_valid_board_and_deduplicates_is_not_needed_when_unique()
    {
        var board = BoardState.Create(3, 2, [new CellCoordinate(0, 0), new CellCoordinate(1, 2)]);

        Assert.Equal(3, board.Width);
        Assert.Equal(2, board.Height);
        Assert.Equal(2, board.LiveCells.Count);
    }

    [Fact]
    public void Create_rejects_non_positive_dimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BoardState.Create(0, 5, []));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoardState.Create(5, 0, []));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 3)]
    [InlineData(2, -1)]
    [InlineData(2, 3)]
    public void Create_rejects_cell_out_of_bounds(int row, int col)
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            BoardState.Create(3, 2, [new CellCoordinate(row, col)]));
        Assert.Contains("outside", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_rejects_duplicate_cells()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            BoardState.Create(2, 2, [new CellCoordinate(0, 0), new CellCoordinate(0, 0)]));
        Assert.Contains("Duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Json_roundtrip_via_BoardStateDocument_matches_api_contract()
    {
        var original = BoardState.Create(4, 3, [new CellCoordinate(1, 2), new CellCoordinate(2, 0)]);
        var dto = BoardStateDocument.FromBoardState(original);
        var json = JsonSerializer.Serialize(dto, JsonOptions);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal(4, root.GetProperty("width").GetInt32());
        Assert.Equal(3, root.GetProperty("height").GetInt32());
        Assert.Equal(2, root.GetProperty("liveCells").GetArrayLength());

        var deserialized = JsonSerializer.Deserialize<BoardStateDocument>(json, JsonOptions);
        Assert.NotNull(deserialized);
        var roundTrip = deserialized.ToBoardState();
        Assert.True(original.Equals(roundTrip));
    }
}
