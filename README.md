# SyncBridge Lab

> An offline-first synchronization lab with local outbox, server versions, idempotent commands, conflicts, review, retry, and continuity.

**Status:** generated review baseline (`v0.1.0`)  
**Portfolio lane:** Technical support lab  
**Stack:** .NET 8 / ASP.NET Core / C# 12  
**Evidence plan:** exactly two screenshot groups

## Purpose

Demonstrate mobile/desktop continuity without pretending conflicts can be merged automatically.

## What it proves

Sync queues, version vectors, conflict detection, human review, offline continuity, retry policy, and audit history.

## Intended audience

Application developers building offline-capable web, desktop, or mobile systems.

## Evidence groups

1. **SG01 - Offline Outbox, Sync, and Device Continuity**
   - desktop overview
   - desktop workflow
   - desktop review surface
   - mobile workflow

2. **SG02 - Conflict Review, Recovery, and Audit Evidence**
   - desktop assurance
   - desktop reporting
   - desktop boundaries
   - mobile assurance

The generated screenshots are stored in [`docs/screenshot-groups`](docs/screenshot-groups).

## Synthetic demonstration metrics

| Metric | Value | Context |
| --- | --- | --- |
| Queued changes | 17 | 3 devices |
| Conflicts | 4 | Human review |
| Last sync | 18 sec | Demo clock |
| Retry failures | 2 | Bounded |

## Run the evidence UI

```powershell
./tools/run-demo.ps1
```

Then open the local URL printed by the script.

## Verify the repository

```powershell
./tools/verify-release.ps1
```

The verifier checks documentation, source boundaries, screenshot count and dimensions, public-safety patterns, and the native test path available for this stack.

## Generated baseline versus final release

This repository is a **substantial generated implementation baseline**, not a claim that a platform-specific final release has already been manually reviewed on Codie's Windows hardware.

Before publishing the repository as a finished product:

1. run the native build and tests on the required toolchain;
2. launch the real application or editor package;
3. replace generated preview screenshots where `BUILD_STATUS.md` says recapture is required;
4. review accessibility, privacy, security, and claims;
5. create the final GitHub repository and release only after the gates pass.

## Data boundary

All devices, records, commands, and conflicts are synthetic. The lab has no cloud account requirement.

## Out of scope

- No silent last-write-wins
- No automatic destructive merge
- No claim of distributed-database completeness
- No real user data

## Repository map

```text
src/                     product source
tests/                   deterministic tests or smoke harness
evidence-site/           generated public-safe review surface
docs/                    architecture, roadmap, evidence, limitations
tools/                   local run and verification commands
.github/workflows/       CI template
```

## Rights

Public visibility does not grant a blanket open-source licence. See
[`RIGHTS_AND_LICENSING.md`](RIGHTS_AND_LICENSING.md).

Created by **Codie Shannon**.
