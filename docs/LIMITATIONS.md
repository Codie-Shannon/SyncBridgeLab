# Limitations

## Current generated-baseline limitations

- Native platform execution has not been performed in this container where the
  required toolchain was unavailable.
- The evidence UI is a public-safe review surface, not proof of production
  deployment.
- Synthetic metrics demonstrate the intended workflow and do not represent
  customer outcomes.
- Platform-specific preview screenshots must be recaptured from the real
  application/editor when `BUILD_STATUS.md` requires it.

## Product-specific boundaries

- No silent last-write-wins
- No automatic destructive merge
- No claim of distributed-database completeness
- No real user data

## Data boundary

All devices, records, commands, and conflicts are synthetic. The lab has no cloud account requirement.
