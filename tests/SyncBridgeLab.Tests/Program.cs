using SyncBridgeLab.Core;

var passed = 0;

void Assert(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException($"Assertion failed: {name}");

    passed++;
    Console.WriteLine($"PASS {passed:00} {name}");
}

var engine = new SyncBridgeEngine();

Assert(
    engine.Push("c1", 1, 2).State == "Conflict",
    "version conflict");

Assert(
    engine.Push("c1", 1, 2).State == "ReplayIgnored",
    "idempotent replay");

Assert(
    engine.Push("c2", 2, 2).State == "Synced",
    "matching version sync");

Assert(
    !engine.Push("", 1, 1).Accepted,
    "command id required");

Assert(
    engine.Resolve("Local", true, true).Accepted,
    "local resolution");

Assert(
    engine.Resolve("Remote", true, true).Accepted,
    "remote resolution");

Assert(
    !engine.Resolve("Invalid", true, true).Accepted,
    "invalid resolution rejected");

Assert(
    !engine.Resolve("Manual", false, true).Accepted,
    "both conflict candidates required");

var command1 = new SyncCommand(
    "q1",
    "device-a",
    "record-1",
    1,
    new Dictionary<string,string> { ["value"] = "A" },
    DateTimeOffset.UtcNow);

var command2 = command1 with
{
    CommandId = "q2",
    RecordId = "record-2"
};

Assert(
    engine.Enqueue(command1).State == "Queued",
    "first outbox queue");

Assert(
    engine.Enqueue(command2).State == "Queued",
    "second outbox queue");

Assert(
    engine.Enqueue(command2).State == "AlreadyQueued",
    "duplicate outbox ignored");

Assert(
    engine.OutboxCount == 2,
    "outbox count");

Assert(
    !engine.Acknowledge("q2").Accepted,
    "out-of-order acknowledgement blocked");

Assert(
    engine.Acknowledge("q1").Accepted,
    "head acknowledgement");

var conflict = engine.CreateConflict(
    "record-9",
    3,
    4,
    new Dictionary<string,string> { ["name"] = "Local" },
    new Dictionary<string,string> { ["name"] = "Remote" });

Assert(
    engine.OpenConflicts().Count == 1,
    "open conflict recorded");

Assert(
    engine.ResolveConflict(conflict.ConflictId, "Manual").Accepted &&
    engine.OpenConflicts().Count == 0 &&
    engine.Audit().Count >= 4,
    "conflict resolution and audit");

if (passed != 16)
    throw new InvalidOperationException($"Expected 16 tests, got {passed}.");

Console.WriteLine("SYNCBRIDGE LAB TESTS PASSED 16/16");
