using SyncBridgeLab.Core;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    service = "SyncBridgeLab.Web",
    mode = "Synthetic portfolio environment"
}));

app.MapGet("/api/status", () => Results.Ok(new
{
    project = "SyncBridge Lab",
    version = "0.1.0",
    screenshotGroups = 2,
    dataBoundary = "All devices, records, commands, and conflicts are synthetic. The lab has no cloud account requirement."
}));

app.MapGet("/api/demo", () => Results.Ok(new
{
    metrics = new[]
    {
        new { label = "Queued changes", value = "17", note = "3 devices" }, new { label = "Conflicts", value = "4", note = "Human review" }, new { label = "Last sync", value = "18 sec", note = "Demo clock" }, new { label = "Retry failures", value = "2", note = "Bounded" }
    }
}));

app.MapFallbackToFile("overview.html");
app.Run();

public partial class Program { }
