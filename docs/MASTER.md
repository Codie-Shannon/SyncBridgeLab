# SyncBridge Lab Master

## Core

- SyncBridgeEngine
- SyncCommand
- ConflictRecord
- AuditEntry
- Decision

## Web

- GET `/health`
- GET `/api/status`
- GET `/api/demo`
- POST `/api/sync/push`
- POST/GET `/api/outbox`
- POST `/api/outbox/ack/{commandId}`
- POST/GET `/api/conflicts`
- POST `/api/conflicts/{conflictId}/resolve`
- GET `/api/audit`

## Validation

- net8.0 Release build
- 16/16 deterministic scenarios
- native outbox/push/conflict/audit smoke
- eight native browser screenshots
- cross-platform GitHub CI

## Boundary

Synthetic offline-first proof with no cloud account dependency.
