using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Tracker.Ingest;

// Azure Functions worker with the two timer triggers. For one-off runs from the
// command line (stats, replays, migrate) use the Tracker.Ingest.Cli project.
var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((ctx, services) => services.AddIngest(ctx.Configuration))
    .Build();
await host.RunAsync();
