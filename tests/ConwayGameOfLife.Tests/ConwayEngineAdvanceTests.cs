using ConwayGameOfLife.Models;
using ConwayGameOfLife.Services;

namespace ConwayGameOfLife.Tests;

public class ConwayEngineAdvanceTests
{
    [Fact]
    public void AdvanceBy_zero_returns_same_reference_semantics_equal_state()
    {
        var board = BoardState.Create(3, 3, [new CellCoordinate(1, 1)]);
        var same = ConwayEngine.AdvanceBy(board, 0);
        Assert.True(board.Equals(same));
    }

    [Fact]
    public void AdvanceBy_negative_throws()
    {
        var board = BoardState.Create(2, 2, []);
        Assert.Throws<ArgumentOutOfRangeException>(() => ConwayEngine.AdvanceBy(board, -1));
    }

    [Fact]
    public void AdvanceBy_three_on_blinker_returns_horizontal()
    {
        var horizontal = BoardState.Create(5, 5, [
            new CellCoordinate(2, 1), new CellCoordinate(2, 2), new CellCoordinate(2, 3)
        ]);
        var after3 = ConwayEngine.AdvanceBy(horizontal, 3);
        var after1 = ConwayEngine.NextState(horizontal);
        var after2 = ConwayEngine.NextState(after1);
        var expected = ConwayEngine.NextState(after2);
        Assert.True(expected.Equals(after3));
    }
}
