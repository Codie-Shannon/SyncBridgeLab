using SyncBridgeLab.Core;

static void Assert(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException($"Assertion failed: {name}");
    Console.WriteLine($"PASS {name}");
}

var engine = new SyncBridgeEngine();
Assert(engine.Push("c1",1,2).State=="Conflict","conflict"); Assert(engine.Push("c1",1,2).State=="ReplayIgnored","idempotency");
Console.WriteLine("SyncBridge Lab deterministic smoke tests passed.");
