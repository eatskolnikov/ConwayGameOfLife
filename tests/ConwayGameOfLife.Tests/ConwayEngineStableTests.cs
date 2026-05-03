using ConwayGameOfLife.Models;
using ConwayGameOfLife.Services;

namespace ConwayGameOfLife.Tests;

public class ConwayEngineStableTests
{
    [Fact]
    public void TryAdvanceUntilStable_block_reaches_stable_in_one_evaluation()
    {
        var block = BoardState.Create(4, 4, [
            new CellCoordinate(1, 1), new CellCoordinate(1, 2),
            new CellCoordinate(2, 1), new CellCoordinate(2, 2)
        ]);
        var result = ConwayEngine.TryAdvanceUntilStable(block, maxIterations: 10);
        Assert.True(result.ReachedStable);
        Assert.True(block.Equals(result.Board));
        Assert.Equal(1, result.GenerationsTried);
    }

    [Fact]
    public void TryAdvanceUntilStable_all_dead_immediate_fixed_point()
    {
        var dead = BoardState.Create(2, 2, []);
        var result = ConwayEngine.TryAdvanceUntilStable(dead, maxIterations: 5);
        Assert.True(result.ReachedStable);
        Assert.True(dead.Equals(result.Board));
        Assert.Equal(1, result.GenerationsTried);
    }

    [Fact]
    public void TryAdvanceUntilStable_blinker_does_not_converge_within_cap()
    {
        var horizontal = BoardState.Create(5, 5, [
            new CellCoordinate(2, 1), new CellCoordinate(2, 2), new CellCoordinate(2, 3)
        ]);
        var result = ConwayEngine.TryAdvanceUntilStable(horizontal, maxIterations: 20);
        Assert.False(result.ReachedStable);
        Assert.Equal(20, result.GenerationsTried);
    }

    [Fact]
    public void TryAdvanceUntilStable_rejects_non_positive_max()
    {
        var board = BoardState.Create(1, 1, []);
        Assert.Throws<ArgumentOutOfRangeException>(() => ConwayEngine.TryAdvanceUntilStable(board, 0));
    }
}
