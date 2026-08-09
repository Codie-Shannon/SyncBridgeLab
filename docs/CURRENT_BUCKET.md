# Current Bucket

## Version

`v0.1.0` - Generated two-SG implementation baseline

## Current objective

Review the generated .NET 8 / ASP.NET Core / C# 12 source, run the native build on the intended
Windows/toolchain environment, verify the two evidence groups, and decide
whether the project should proceed to a public `v1.0.0`.

## Included

- project-specific domain source;
- deterministic fixtures and tests or smoke harness;
- responsive evidence UI;
- two screenshot groups;
- architecture, reproduction, limitations, and evidence documentation;
- CI and local verification templates.

## Excluded

- No silent last-write-wins
- No automatic destructive merge
- No claim of distributed-database completeness
- No real user data

## Stop condition

Do not create a public release if the native build fails, the evidence UI
misstates capability, generated preview screenshots are mistaken for native
proof, or any public-safety finding remains unresolved.
