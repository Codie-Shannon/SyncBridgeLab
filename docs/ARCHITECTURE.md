# Architecture

## Overview

```text
Reviewer / operator
        |
        v
Evidence UI / application shell
        |
        v
SyncBridgeEngine and project-specific domain rules
        |
        +--> synthetic fixtures
        +--> audit/evidence output
        +--> reports/exports
```

## Stack

.NET 8 / ASP.NET Core / C# 12

## Design principles

1. **Synthetic by default.** All devices, records, commands, and conflicts are synthetic. The lab has no cloud account requirement.
2. **Review before consequence.** Ambiguous, destructive, external, or
   security-sensitive actions stop at an explicit review boundary.
3. **Evidence is part of the product.** The two screenshot groups, tests,
   reports, and limitations are maintained with source.
4. **No reskinned-clone claim.** The domain engine and evidence surfaces are
   specific to SyncBridge Lab.
5. **Fail visibly.** Unknown, offline, invalid, conflicting, or unsupported
   states are represented explicitly.

## Product boundary

- No silent last-write-wins
- No automatic destructive merge
- No claim of distributed-database completeness
- No real user data
