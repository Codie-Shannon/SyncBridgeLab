# SyncBridge Lab Synthetic Evidence Report

## Metrics

| Metric | Value | Context |
| --- | --- | --- |
| Queued changes | 17 | 3 devices |
| Conflicts | 4 | Human review |
| Last sync | 18 sec | Demo clock |
| Retry failures | 2 | Bounded |

## Review records

| Record | Device | Local version | Server version | State |
| --- | --- | --- | --- | --- |
| Shopping-14 | Phone-A | 6 | 6 | Synced |
| Note-22 | Laptop | 3 | 4 | Conflict |
| PhotoTag-07 | Tablet | 8 | 8 | Queued |
| Task-88 | Phone-A | 5 | 5 | Retry |

## Assurance

| Check | State | Evidence |
| --- | --- | --- |
| Outbox durability | Passed | Commands survive restart fixture |
| Idempotent replay | Passed | Duplicate command ignored |
| Conflict preservation | Passed | Both values retained |
| Retry cap | Passed | Moves to review after limit |

## Boundary

All devices, records, commands, and conflicts are synthetic. The lab has no cloud account requirement.
