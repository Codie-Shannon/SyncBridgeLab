# SyncBridge Lab

> A synthetic-only .NET 8 offline-first sync proof for outbox ordering, idempotency, conflict review, recovery, and audit evidence.

**Status:** native-validated public release (`v1.0.0`)
**Stack:** .NET 8 / ASP.NET Core / C#
**Evidence:** two screenshot groups, eight native browser captures

## Core flow

1. queue offline commands;
2. preserve deterministic command order;
3. acknowledge only the head command;
4. apply commands idempotently;
5. detect version mismatches;
6. preserve both conflict candidates;
7. resolve explicitly as Local, Remote, or Manual;
8. record operational audit evidence.

## Public boundary

All devices, records, commands, and conflicts are generated fixtures. No cloud account or production secret is required.
