using System.Collections.Concurrent;
using DoomsdayTraining.Api;
using Microsoft.AspNetCore.RateLimiting;
using DoomsdayTraining.Domain.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("history-writes", limits =>
    {
        limits.PermitLimit = 120;
        limits.Window = TimeSpan.FromMinutes(1);
    });
});
var app = builder.Build();

app.UseDefaultFiles();
var types = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
types.Mappings[".webmanifest"] = "application/manifest+json";
types.Mappings[".dat"] = "application/octet-stream";
types.Mappings[".blat"] = "application/octet-stream";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = types });

var sessions = new ConcurrentDictionary<string, DateOnly>();

app.MapGet("/date", (string queryId) =>
{
    var date = sessions.GetOrAdd(queryId, _ => RandomDateGenerator.Generate());
    return Results.Text(date.ToString("yyyy-MM-dd"));
});

app.MapGet("/result", (string queryId) =>
{
    if (!sessions.TryGetValue(queryId, out var date))
        return Results.Text("Ingen session hittades. Anropa /date först.", statusCode: 404);

    var result = DoomsdayAlgorithm.Calculate(date);
    return Results.Text(result.Weekday.ToString());
});

app.MapGet("/session/clear", (string queryId) =>
{
    sessions.TryRemove(queryId, out _);
    return Results.Text("Session rensad.");
});

app.UseRateLimiter();
app.MapHistory();
app.MapFallbackToFile("index.html");
app.Run();
