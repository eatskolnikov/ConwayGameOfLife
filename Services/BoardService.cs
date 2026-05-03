using System.Collections.Concurrent;
using System.Text.Json;
using ConwayGameOfLife.Configuration;
using ConwayGameOfLife.Data;
using ConwayGameOfLife.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ConwayGameOfLife.Services;

public sealed class BoardService : IBoardService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> Locks = new();

    private readonly GameDbContext _db;
    private readonly BoardGameLimitsOptions _limits;

    public BoardService(GameDbContext db, IOptions<BoardGameLimitsOptions> limits)
    {
        _db = db;
        _limits = limits.Value;
    }

    public async Task<Guid> CreateBoardAsync(BoardStateDocument initialState, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(initialState);
        ValidateDimensions(initialState.Width, initialState.Height);

        var board = initialState.ToBoardState();
        var id = Guid.NewGuid();
        var json = JsonSerializer.Serialize(BoardStateDocument.FromBoardState(board), JsonOptions);

        _db.Boards.Add(new BoardRecord
        {
            Id = id,
            StateJson = json,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return id;
    }

    public Task<BoardStateDocument?> GetBoardAsync(Guid id, CancellationToken cancellationToken = default) =>
        LoadDocumentAsync(id, cancellationToken);

    public Task<BoardStateDocument?> AdvanceOneAsync(Guid id, CancellationToken cancellationToken = default) =>
        AdvanceByAsync(id, 1, cancellationToken);

    public async Task<BoardStateDocument?> AdvanceByAsync(Guid id, int generations, CancellationToken cancellationToken = default)
    {
        if (generations < 0)
            throw new ArgumentOutOfRangeException(nameof(generations), "Generations cannot be negative.");
        if (generations > _limits.MaxGenerationsPerRequest)
            throw new ArgumentOutOfRangeException(nameof(generations), $"Generations cannot exceed {_limits.MaxGenerationsPerRequest}.");

        var gate = Locks.GetOrAdd(id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
            var record = await _db.Boards.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
            if (record is null)
                return null;

            var current = Deserialize(record.StateJson);
            var next = ConwayEngine.AdvanceBy(current, generations);
            record.StateJson = JsonSerializer.Serialize(BoardStateDocument.FromBoardState(next), JsonOptions);
            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return BoardStateDocument.FromBoardState(next);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<(bool ok, BoardStateDocument? state, string? error)> TryFinalizeAsync(
        Guid id,
        int maxIterations,
        CancellationToken cancellationToken = default)
    {
        if (maxIterations < 1)
            throw new ArgumentOutOfRangeException(nameof(maxIterations), "Must be at least 1.");
        if (maxIterations > _limits.MaxFinalStateIterations)
            throw new ArgumentOutOfRangeException(nameof(maxIterations), $"Cannot exceed {_limits.MaxFinalStateIterations}.");

        var gate = Locks.GetOrAdd(id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
            var record = await _db.Boards.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
            if (record is null)
                return (false, null, "Board not found.");

            var current = Deserialize(record.StateJson);
            var result = ConwayEngine.TryAdvanceUntilStable(current, maxIterations);
            if (!result.ReachedStable)
            {
                await tx.RollbackAsync(cancellationToken);
                return (false, null, $"No stable state within {maxIterations} generations (oscillators are not treated as final).");
            }

            record.StateJson = JsonSerializer.Serialize(BoardStateDocument.FromBoardState(result.Board), JsonOptions);
            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return (true, BoardStateDocument.FromBoardState(result.Board), null);
        }
        finally
        {
            gate.Release();
        }
    }

    private void ValidateDimensions(int width, int height)
    {
        if (width < 1 || height < 1)
            throw new ArgumentException("Width and height must be positive.");
        if (width > _limits.MaxDimension || height > _limits.MaxDimension)
            throw new ArgumentException($"Width and height cannot exceed {_limits.MaxDimension}.");
    }

    private async Task<BoardStateDocument?> LoadDocumentAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await _db.Boards.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (record is null)
            return null;
        return JsonSerializer.Deserialize<BoardStateDocument>(record.StateJson, JsonOptions);
    }

    private static BoardState Deserialize(string json)
    {
        var doc = JsonSerializer.Deserialize<BoardStateDocument>(json, JsonOptions)
                  ?? throw new InvalidOperationException("Stored board JSON is invalid.");
        return doc.ToBoardState();
    }
}
