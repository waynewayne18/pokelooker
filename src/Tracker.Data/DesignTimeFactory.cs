using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Tracker.Data;

/// <summary>Used by `dotnet ef` so migrations can be created without running the API.</summary>
public class DesignTimeFactory : IDesignTimeDbContextFactory<TrackerDbContext>
{
    public const string LocalConnection = "Host=localhost;Port=5432;Database=tracker;Username=tracker;Password=tracker";

    public TrackerDbContext CreateDbContext(string[] args)
    {
        var cs = Environment.GetEnvironmentVariable("ConnectionStrings__Tracker") ?? LocalConnection;
        return new TrackerDbContext(new DbContextOptionsBuilder<TrackerDbContext>().UseNpgsql(cs).Options);
    }
}
