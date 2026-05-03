using ConwayGameOfLife.Models;
using ConwayGameOfLife.Services;

namespace ConwayGameOfLife.Tests;

public class ConwayEngineTests
{
    [Fact]
    public void NextState_still_life_block_unchanged()
    {
        var block = BoardState.Create(4, 4, [
            new CellCoordinate(1, 1), new CellCoordinate(1, 2),
            new CellCoordinate(2, 1), new CellCoordinate(2, 2)
        ]);
        var next = ConwayEngine.NextState(block);
        Assert.True(block.Equals(next));
    }

    [Fact]
    public void NextState_blinker_toggles_orientation()
    {
        var horizontal = BoardState.Create(5, 5, [
            new CellCoordinate(2, 1), new CellCoordinate(2, 2), new CellCoordinate(2, 3)
        ]);
        var vertical = BoardState.Create(5, 5, [
            new CellCoordinate(1, 2), new CellCoordinate(2, 2), new CellCoordinate(3, 2)
        ]);
        var step1 = ConwayEngine.NextState(horizontal);
        Assert.True(vertical.Equals(step1));
        var step2 = ConwayEngine.NextState(step1);
        Assert.True(horizontal.Equals(step2));
    }

    [Fact]
    public void NextState_single_cell_dies()
    {
        var board = BoardState.Create(3, 3, [new CellCoordinate(1, 1)]);
        var next = ConwayEngine.NextState(board);
        Assert.Empty(next.LiveCells);
    }
}
