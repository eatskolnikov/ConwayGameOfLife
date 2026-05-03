using ConwayGameOfLife.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConwayGameOfLife.Tests;

public class GameDbContextTests
{
    [Fact]
    public async Task EnsureCreated_persists_board_record_with_id()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<GameDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var db = new GameDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            var id = Guid.NewGuid();
            db.Boards.Add(new BoardRecord
            {
                Id = id,
                StateJson = """{"width":2,"height":2,"liveCells":[]}""",
                CreatedAt = DateTimeOffset.Parse("2026-05-03T12:00:00Z")
            });
            await db.SaveChangesAsync();

            var loaded = await db.Boards.FindAsync(id);
            Assert.NotNull(loaded);
            Assert.Equal(id, loaded.Id);
            Assert.Contains("liveCells", loaded.StateJson, StringComparison.Ordinal);
        }
    }
}
