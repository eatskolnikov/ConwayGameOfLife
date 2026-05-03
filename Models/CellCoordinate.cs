namespace ConwayGameOfLife.Models;

/// <summary>
/// One live cell on a finite grid. Row grows downward, column rightward; both are zero-based.
/// </summary>
public readonly record struct CellCoordinate(int Row, int Column);
