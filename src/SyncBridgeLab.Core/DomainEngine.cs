namespace SyncBridgeLab.Core;

public sealed record DomainRecord(
    string Id,
    string Category,
    string State,
    int Priority,
    DateTimeOffset UpdatedAt,
    IReadOnlyDictionary<string, string> Data);

public sealed record Decision(
    bool Accepted,
    string State,
    string Reason,
    IReadOnlyList<string> Evidence);

public sealed class SyncBridgeEngine
{
    private readonly HashSet<string> _commands = new(StringComparer.Ordinal);

    public Decision Push(string commandId, int baseVersion, int serverVersion)
    {
        if (!_commands.Add(commandId))
            return new(true, "ReplayIgnored", "Duplicate command did not apply twice.", new[] { "command:" + commandId });
        if (baseVersion != serverVersion)
            return new(false, "Conflict", "Local and server versions differ; both values must be preserved.",
                new[] { "base:" + baseVersion, "server:" + serverVersion });
        return new(true, "Synced", "Command accepted at expected server version.", new[] { "version:" + (serverVersion + 1) });
    }

    public Decision Resolve(string choice, bool localPresent, bool remotePresent)
    {
        if (!localPresent || !remotePresent)
            return new(false, "Blocked", "Both conflict candidates must remain available.", Array.Empty<string>());
        if (choice is not ("Local" or "Remote" or "Manual"))
            return new(false, "Conflict", "Explicit conflict choice is required.", Array.Empty<string>());
        return new(true, "Resolved", "Conflict resolved using " + choice + " review.", new[] { "choice:" + choice });
    }
}
