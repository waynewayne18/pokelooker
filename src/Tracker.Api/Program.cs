using Microsoft.EntityFrameworkCore;
using Tracker.Api.Endpoints;
using Tracker.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddTrackerDb(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<MetaQueries>();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOutputCache(o => o.AddBasePolicy(p => p.Expire(TimeSpan.FromMinutes(5))));
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
    .AllowAnyHeader()
    .WithMethods("GET")));

var app = builder.Build();

if (app.Configuration.GetValue("Database:MigrateOnStartup", app.Environment.IsDevelopment()))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<TrackerDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseOutputCache();

app.MapGet("/", () => Results.Redirect("/formats")).ExcludeFromDescription();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapFormatEndpoints();

app.Run();

public partial class Program;
