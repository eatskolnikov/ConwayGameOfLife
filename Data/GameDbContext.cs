using Microsoft.EntityFrameworkCore;

namespace ConwayGameOfLife.Data;

public sealed class GameDbContext : DbContext
{
    public GameDbContext(DbContextOptions<GameDbContext> options)
        : base(options)
    {
    }

    public DbSet<BoardRecord> Boards => Set<BoardRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var e = modelBuilder.Entity<BoardRecord>();
        e.HasKey(b => b.Id);
        e.Property(b => b.StateJson).IsRequired();
        e.Property(b => b.CreatedAt).IsRequired();
    }
}
