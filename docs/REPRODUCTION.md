# Reproduction

## Requirements

- Git
- Python 3.11 or later for repository verification
- Chromium, Chrome, or Edge for viewing/capturing evidence
- Install the .NET 8 SDK.

## Evidence UI

```powershell
./tools/run-demo.ps1
```

The evidence UI is dependency-free and uses synthetic data.

## Repository verification

```powershell
./tools/verify-release.ps1
```

## Native product review

Follow `BUILD_STATUS.md`. The native review is deliberately separate from the
static evidence-site validation so a generated preview cannot be mistaken for a
platform build.
