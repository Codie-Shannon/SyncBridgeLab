# Architecture

`SyncBridgeLab.Core` owns outbox ordering, idempotent push decisions, conflict preservation, explicit resolution, and audit evidence.

`SyncBridgeLab.Web` exposes these deterministic sync contracts through minimal ASP.NET Core endpoints and serves the evidence UI.

`SyncBridgeLab.Tests` is an executable deterministic validation harness without an additional test-framework dependency.

The project intentionally uses no cloud sync provider or durable remote store. The focus is the correctness of sync semantics and recovery boundaries.
