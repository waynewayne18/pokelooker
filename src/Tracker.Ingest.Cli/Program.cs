using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Tracker.Ingest;
using Tracker.Ingest.Cli;

var builder = Host.CreateApplicationBuilder();
builder.Configuration
    .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: true)
    .AddEnvironmentVariables();
builder.Services.AddIngest(builder.Configuration);
using var host = builder.Build();
return await IngestCli.RunAsync(host.Services, args.Length == 0 ? ["help"] : args);
