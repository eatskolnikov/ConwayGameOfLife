namespace ConwayGameOfLife.Configuration;

public sealed class BoardGameLimitsOptions
{
    public const string SectionName = "BoardGame";

    /// <summary>Maximum width or height allowed when uploading a board.</summary>
    public int MaxDimension { get; set; } = 256;

    /// <summary>Maximum generations for a single /advance request.</summary>
    public int MaxGenerationsPerRequest { get; set; } = 10_000;

    /// <summary>Maximum iterations when searching for a stable (still-life) final state.</summary>
    public int MaxFinalStateIterations { get; set; } = 100_000;
}
