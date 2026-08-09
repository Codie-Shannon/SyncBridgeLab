# Case Study - SyncBridge Lab

## Problem

Demonstrate mobile/desktop continuity without pretending conflicts can be merged automatically.

## Constraints

- public demonstration data must be synthetic;
- consequential or ambiguous outcomes remain review-first;
- the project must prove a distinct technical lane rather than repeat another
  application with new labels;
- evidence and limitations ship with source.

## Solution

An offline-first synchronization lab with local outbox, server versions, idempotent commands, conflicts, review, retry, and continuity.

The generated baseline combines project-specific domain rules, deterministic
fixtures, a responsive evidence surface, two screenshot groups, release
documentation, and a native CI template for **.NET 8 / ASP.NET Core / C# 12**.

## What was deliberately demonstrated

Sync queues, version vectors, conflict detection, human review, offline continuity, retry policy, and audit history.

## Evidence

- **SG01 - Offline Outbox, Sync, and Device Continuity**
- **SG02 - Conflict Review, Recovery, and Audit Evidence**
- deterministic source tests or smoke harness;
- repository safety and screenshot validation;
- synthetic report/export examples.

## Honest limitations

- No silent last-write-wins
- No automatic destructive merge
- No claim of distributed-database completeness
- No real user data

## Next release gate

Run the native build on Codie's target environment, review the actual
interaction, replace preview captures where required, then approve or reject a
public `v1.0.0`.
