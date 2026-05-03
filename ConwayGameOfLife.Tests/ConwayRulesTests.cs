using ConwayGameOfLife.Models;
using ConwayGameOfLife.Services;

namespace ConwayGameOfLife.Tests;

public class ConwayRulesTests
{
    [Fact]
    public void CountLiveNeighbors_center_of_block_counts_eight_neighbors()
    {
        var board = BoardState.Create(3, 3, [
            new CellCoordinate(0, 0), new CellCoordinate(0, 1), new CellCoordinate(0, 2),
            new CellCoordinate(1, 0), new CellCoordinate(1, 1), new CellCoordinate(1, 2),
            new CellCoordinate(2, 0), new CellCoordinate(2, 1), new CellCoordinate(2, 2)
        ]);
        Assert.Equal(8, ConwayRules.CountLiveNeighbors(board, 1, 1));
    }

    [Fact]
    public void CountLiveNeighbors_corner_sees_only_three_cells()
    {
        var board = BoardState.Create(2, 2, [new CellCoordinate(0, 0), new CellCoordinate(0, 1), new CellCoordinate(1, 0)]);
        Assert.Equal(2, ConwayRules.CountLiveNeighbors(board, 0, 0));
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(2, true)]
    [InlineData(4, false)]
    [InlineData(1, false)]
    [InlineData(0, false)]
    public void NextAlive_matches_conway_rules_for_live_cell(int neighbors, bool expected)
    {
        Assert.Equal(expected, ConwayRules.NextAlive(currentlyAlive: true, neighbors));
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(2, false)]
    [InlineData(4, false)]
    public void NextAlive_matches_conway_rules_for_dead_cell(int neighbors, bool expected)
    {
        Assert.Equal(expected, ConwayRules.NextAlive(currentlyAlive: false, neighbors));
    }
}
