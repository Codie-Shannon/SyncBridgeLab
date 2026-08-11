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

public sealed record SyncCommand(
    string CommandId,
    string DeviceId,
    string RecordId,
    int BaseVersion,
    IReadOnlyDictionary<string, string> Data,
    DateTimeOffset CreatedAt);

public sealed record ConflictRecord(
    string ConflictId,
    string RecordId,
    int LocalVersion,
    int RemoteVersion,
    IReadOnlyDictionary<string, string> LocalData,
    IReadOnlyDictionary<string, string> RemoteData,
    string State);

public sealed record AuditEntry(
    DateTimeOffset Timestamp,
    string Action,
    string Reference,
    string Detail);

public sealed class SyncBridgeEngine
{
    private readonly HashSet<string> _commands =
        new(StringComparer.Ordinal);

    private readonly Queue<SyncCommand> _outbox = new();
    private readonly Dictionary<string, ConflictRecord> _conflicts =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly List<AuditEntry> _audit = new();

    public Decision Push(
        string commandId,
        int baseVersion,
        int serverVersion)
    {
        if (string.IsNullOrWhiteSpace(commandId))
            return new(false, "Rejected", "Command id is required.", new[] { "field:commandId" });

        if (!_commands.Add(commandId))
        {
            return new(
                true,
                "ReplayIgnored",
                "Duplicate command did not apply twice.",
                new[] { "command:" + commandId });
        }

        if (baseVersion != serverVersion)
        {
            return new(
                false,
                "Conflict",
                "Local and server versions differ; both values must be preserved.",
                new[]
                {
                    "base:" + baseVersion,
                    "server:" + serverVersion
                });
        }

        return new(
            true,
            "Synced",
            "Command accepted at expected server version.",
            new[] { "version:" + (serverVersion + 1) });
    }

    public Decision Resolve(
        string choice,
        bool localPresent,
        bool remotePresent)
    {
        if (!localPresent || !remotePresent)
        {
            return new(
                false,
                "Blocked",
                "Both conflict candidates must remain available.",
                Array.Empty<string>());
        }

        if (choice is not ("Local" or "Remote" or "Manual"))
        {
            return new(
                false,
                "Conflict",
                "Explicit conflict choice is required.",
                Array.Empty<string>());
        }

        return new(
            true,
            "Resolved",
            "Conflict resolved using " + choice + " review.",
            new[] { "choice:" + choice });
    }

    public Decision Enqueue(SyncCommand command)
    {
        if (command is null)
            return new(false, "Rejected", "Sync command is required.", Array.Empty<string>());

        if (string.IsNullOrWhiteSpace(command.CommandId))
            return new(false, "Rejected", "Command id is required.", Array.Empty<string>());

        if (_outbox.Any(x => x.CommandId == command.CommandId))
        {
            return new(
                true,
                "AlreadyQueued",
                "Duplicate outbox command was ignored.",
                new[] { "command:" + command.CommandId });
        }

        _outbox.Enqueue(command);
        _audit.Add(new(
            DateTimeOffset.UtcNow,
            "OutboxQueued",
            command.CommandId,
            "Synthetic offline command queued."));

        return new(
            true,
            "Queued",
            "Command added to offline outbox.",
            new[]
            {
                "command:" + command.CommandId,
                "device:" + command.DeviceId
            });
    }

    public IReadOnlyList<SyncCommand> PeekOutbox(int take)
    {
        if (take <= 0)
            return Array.Empty<SyncCommand>();

        return _outbox.Take(take).ToArray();
    }

    public Decision Acknowledge(string commandId)
    {
        if (_outbox.Count == 0)
            return new(false, "Missing", "Outbox is empty.", Array.Empty<string>());

        var head = _outbox.Peek();

        if (!head.CommandId.Equals(commandId, StringComparison.Ordinal))
        {
            return new(
                false,
                "OutOfOrder",
                "Outbox acknowledgements must preserve command order.",
                new[] { "expected:" + head.CommandId });
        }

        _outbox.Dequeue();
        _audit.Add(new(
            DateTimeOffset.UtcNow,
            "OutboxAcknowledged",
            commandId,
            "Synthetic command acknowledged in order."));

        return new(
            true,
            "Acknowledged",
            "Outbox command acknowledged.",
            new[] { "command:" + commandId });
    }

    public ConflictRecord CreateConflict(
        string recordId,
        int localVersion,
        int remoteVersion,
        IReadOnlyDictionary<string, string> localData,
        IReadOnlyDictionary<string, string> remoteData)
    {
        var id = "CF-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

        var conflict = new ConflictRecord(
            id,
            recordId,
            localVersion,
            remoteVersion,
            localData,
            remoteData,
            "Review");

        _conflicts[id] = conflict;
        _audit.Add(new(
            DateTimeOffset.UtcNow,
            "ConflictCreated",
            id,
            "Both local and remote candidates preserved."));

        return conflict;
    }

    public Decision ResolveConflict(string conflictId, string choice)
    {
        if (!_conflicts.TryGetValue(conflictId, out var conflict))
            return new(false, "Missing", "Conflict was not found.", Array.Empty<string>());

        var decision = Resolve(
            choice,
            conflict.LocalData is not null,
            conflict.RemoteData is not null);

        if (!decision.Accepted)
            return decision;

        _conflicts[conflictId] = conflict with { State = "Resolved:" + choice };
        _audit.Add(new(
            DateTimeOffset.UtcNow,
            "ConflictResolved",
            conflictId,
            "Resolved using " + choice + "."));

        return decision;
    }

    public IReadOnlyList<ConflictRecord> OpenConflicts() =>
        _conflicts.Values
            .Where(x => x.State == "Review")
            .OrderBy(x => x.ConflictId)
            .ToArray();

    public IReadOnlyList<AuditEntry> Audit() =>
        _audit
            .OrderBy(x => x.Timestamp)
            .ToArray();

    public int OutboxCount => _outbox.Count;
}
