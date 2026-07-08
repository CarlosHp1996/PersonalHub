using AssistantAPI.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssistantAPI.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<MarketSnapshot> MarketSnapshots => Set<MarketSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bill>(e => {
            e.HasKey(b => b.Id);
            e.Property(b => b.Name).HasMaxLength(255).IsRequired();
            e.Property(b => b.Amount).HasPrecision(10, 2);
            e.Property(b => b.Status).HasConversion<string>();
        });

        modelBuilder.Entity<MarketSnapshot>(e => {
            e.HasKey(m => m.Id);
            e.Property(m => m.Symbol).HasMaxLength(20).IsRequired();
            e.Property(m => m.Price).HasPrecision(20, 8);
            e.Property(m => m.Currency).HasMaxLength(5).IsRequired();
            e.Property(m => m.Source).HasMaxLength(50);
            e.HasIndex(m => new { m.Symbol, m.CapturedAt });
        });
    }
}
