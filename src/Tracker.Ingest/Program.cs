using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Tracker.Ingest;
using Tracker.Ingest.Cli;

// With a command (stats, replays, migrate) this runs once from the command line.
// Without one it starts as an Azure Functions worker with the two timer triggers.
if (args.Length > 0 && IngestCli.IsCommand(args[0]))
{
    var builder = Host.CreateApplicationBuilder();
    builder.Configuration.AddJsonFile("appsettings.json", optional: true).AddEnvironmentVariables();
    builder.Services.AddIngest(builder.Configuration);
    using var cliHost = builder.Build();
    return await IngestCli.RunAsync(cliHost.Services, args);
}

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((ctx, services) => services.AddIngest(ctx.Configuration))
    .Build();
await host.RunAsync();
return 0;
