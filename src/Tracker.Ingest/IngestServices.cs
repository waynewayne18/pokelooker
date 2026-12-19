using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tracker.Data;
using Tracker.Ingest.Services;

namespace Tracker.Ingest;

public static class IngestServices
{
    public static IServiceCollection AddIngest(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<IngestOptions>(config.GetSection(IngestOptions.Section));
        services.AddTrackerDb(config);
        services.AddHttpClient<PoliteHttp>(c => c.Timeout = TimeSpan.FromSeconds(60));
        services.AddTransient<IStatsSource, SmogonStatsClient>();
        services.AddTransient<IReplaySource, ShowdownReplayClient>();
        services.AddTransient<StatsImporter>();
        services.AddTransient<ReplayImporter>();
        return services;
    }
}
