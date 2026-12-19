using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tracker.Data.Entities;

namespace Tracker.Data;

public class TrackerDbContext(DbContextOptions<TrackerDbContext> options) : DbContext(options)
{
    public DbSet<StatsMonth> StatsMonths => Set<StatsMonth>();
    public DbSet<PokemonUsage> PokemonUsage => Set<PokemonUsage>();
    public DbSet<Replay> Replays => Set<Replay>();
    public DbSet<ReplayTeam> ReplayTeams => Set<ReplayTeam>();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected override void OnModelCreating(ModelBuilder b)
    {
        var jsonType = Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL" ? "jsonb" : null;

        b.Entity<StatsMonth>(e =>
        {
            e.Property(x => x.Format).HasMaxLength(64);
            e.Property(x => x.Month).HasMaxLength(7);
            e.HasIndex(x => new { x.Format, x.Month, x.Cutoff }).IsUnique();
            e.HasMany(x => x.Pokemon).WithOne(x => x.StatsMonth).HasForeignKey(x => x.StatsMonthId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<PokemonUsage>(e =>
        {
            e.Property(x => x.Pokemon).HasMaxLength(64);
            e.Property(x => x.PokemonId).HasMaxLength(64);
            e.HasIndex(x => new { x.StatsMonthId, x.PokemonId }).IsUnique();
            e.HasIndex(x => new { x.StatsMonthId, x.Rank });
            JsonColumn(e.Property(x => x.Abilities), jsonType);
            JsonColumn(e.Property(x => x.Items), jsonType);
            JsonColumn(e.Property(x => x.Moves), jsonType);
            JsonColumn(e.Property(x => x.Spreads), jsonType);
            JsonColumn(e.Property(x => x.TeraTypes), jsonType);
            JsonColumn(e.Property(x => x.Teammates), jsonType);
            JsonColumn(e.Property(x => x.Counters), jsonType);
        });

        b.Entity<Replay>(e =>
        {
            e.Property(x => x.Id).HasMaxLength(128);
            e.Property(x => x.Format).HasMaxLength(64);
            e.HasIndex(x => new { x.Format, x.UploadTime });
            e.HasMany(x => x.Teams).WithOne(x => x.Replay).HasForeignKey(x => x.ReplayId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ReplayTeam>(e =>
        {
            e.Property(x => x.Format).HasMaxLength(64);
            e.Property(x => x.Player).HasMaxLength(64);
            e.Property(x => x.TeamKey).HasMaxLength(512);
            e.HasIndex(x => new { x.Format, x.PlayedAt });
            e.HasIndex(x => new { x.Format, x.TeamKey });
            JsonColumn(e.Property(x => x.Species), jsonType);
        });
    }

    private static void JsonColumn<T>(PropertyBuilder<List<T>> property, string? columnType)
    {
        property.HasConversion(
            v => JsonSerializer.Serialize(v, Json),
            v => JsonSerializer.Deserialize<List<T>>(v, Json) ?? new List<T>(),
            new ValueComparer<List<T>>(
                (a, c) => JsonSerializer.Serialize(a, Json) == JsonSerializer.Serialize(c, Json),
                v => JsonSerializer.Serialize(v, Json).GetHashCode(),
                v => JsonSerializer.Deserialize<List<T>>(JsonSerializer.Serialize(v, Json), Json)!));
        if (columnType is not null) property.HasColumnType(columnType);
    }
}
