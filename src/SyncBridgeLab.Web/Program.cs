using SyncBridgeLab.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<SyncBridgeEngine>();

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
    version = "1.0.0",
    screenshotGroups = 2,
    dataBoundary = "All devices, records, commands, and conflicts are synthetic. The lab has no cloud account requirement."
}));

app.MapGet("/api/demo", () => Results.Ok(new
{
    metrics = new[]
    {
        new { label = "Offline outbox", value = "Ordered", note = "Commands acknowledged in sequence" },
        new { label = "Duplicate commands", value = "Idempotent", note = "Replay ignored safely" },
        new { label = "Conflict model", value = "Review", note = "Local + remote preserved" },
        new { label = "Cloud account", value = "None", note = "Synthetic-only proof" }
    }
}));

app.MapPost(
    "/api/sync/push",
    (
        PushRequest request,
        SyncBridgeEngine engine) =>
    {
        var decision = engine.Push(
            request.CommandId,
            request.BaseVersion,
            request.ServerVersion);

        return decision.Accepted
            ? Results.Ok(decision)
            : Results.Conflict(decision);
    });

app.MapPost(
    "/api/outbox",
    (
        SyncCommand command,
        SyncBridgeEngine engine) =>
            Results.Ok(engine.Enqueue(command)));

app.MapGet(
    "/api/outbox",
    (
        int take,
        SyncBridgeEngine engine) =>
            Results.Ok(engine.PeekOutbox(take)));

app.MapPost(
    "/api/outbox/ack/{commandId}",
    (
        string commandId,
        SyncBridgeEngine engine) =>
    {
        var decision = engine.Acknowledge(commandId);

        return decision.Accepted
            ? Results.Ok(decision)
            : Results.BadRequest(decision);
    });

app.MapPost(
    "/api/conflicts",
    (
        CreateConflictRequest request,
        SyncBridgeEngine engine) =>
            Results.Ok(
                engine.CreateConflict(
                    request.RecordId,
                    request.LocalVersion,
                    request.RemoteVersion,
                    request.LocalData,
                    request.RemoteData)));

app.MapGet(
    "/api/conflicts",
    (
        SyncBridgeEngine engine) =>
            Results.Ok(engine.OpenConflicts()));

app.MapPost(
    "/api/conflicts/{conflictId}/resolve",
    (
        string conflictId,
        ResolveConflictRequest request,
        SyncBridgeEngine engine) =>
    {
        var decision = engine.ResolveConflict(
            conflictId,
            request.Choice);

        return decision.Accepted
            ? Results.Ok(decision)
            : Results.BadRequest(decision);
    });

app.MapGet(
    "/api/audit",
    (
        SyncBridgeEngine engine) =>
            Results.Ok(engine.Audit()));

app.MapFallbackToFile("overview.html");
app.Run();

public sealed record PushRequest(
    string CommandId,
    int BaseVersion,
    int ServerVersion);

public sealed record CreateConflictRequest(
    string RecordId,
    int LocalVersion,
    int RemoteVersion,
    IReadOnlyDictionary<string, string> LocalData,
    IReadOnlyDictionary<string, string> RemoteData);

public sealed record ResolveConflictRequest(string Choice);

public partial class Program { }
