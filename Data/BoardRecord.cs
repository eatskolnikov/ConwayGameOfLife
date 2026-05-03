namespace ConwayGameOfLife.Data;

/// <summary>
/// Persisted snapshot: opaque id and JSON payload in the same shape as <c>BoardStateDocument</c> (width, height, liveCells).
/// </summary>
public sealed class BoardRecord
{
    public Guid Id { get; set; }
    public required string StateJson { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
