using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Tracker.Data;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTrackerDb(this IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("Tracker") ?? DesignTimeFactory.LocalConnection;
        services.AddDbContext<TrackerDbContext>(o => o.UseNpgsql(cs));
        return services;
    }
}
