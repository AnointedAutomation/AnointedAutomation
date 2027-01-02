# AnointedAutomation.Ownership.Analyzers

Roslyn analyzers for ownership contracts: the shared per-method ownership flow engine (live, moved, released and uncertain states through branches, loops and finally blocks) and rules AA1000, AA1001, AA1002, AA1003, AA1010 and AA1014.

## Rules

| ID | Rule | Severity |
|----|------|----------|
| AA1000 | Invalid ownership configuration | Error |
| AA1001 | Use after move | Warning |
| AA1002 | Two write leases | Warning |
| AA1003 | Read and write overlap | Warning |
| AA1010 | Write through read lease | Warning |
| AA1014 | Release during lease | Warning |

Each rule has a documentation page under `docs/`.

## Supported behavior

- A use of `x` after it is moved on any path reports AA1001. The successor and a reassigned owner stay clean.
- A second write lease on the same resource reports AA1002.
- Read and write overlap on the same resource reports AA1003.
- Writing through a read lease that is still live reports AA1010.
- The owner being released or moved while a lease is live reports AA1014.
- Analyzes every operation block, so optional parameters and attributed methods are not skipped.

## Configuration

The analyzer reads the build property `AnointedOwnershipStrict` (bool). When set to `true`, it runs in strict mode; any other value reports AA1000. Unset means standard mode.

| Key | Kind | Default | Meaning |
|-----|------|---------|---------|
| `AnointedOwnershipStrict` | bool | unset | Enables strict mode when set to `true` (ordinal, case-insensitive). Any other value reports AA1000. |

## Remediation

Use the successor returned by `Move()`, dispose leases before releasing or moving the owner, or synchronize access before overlapping read and write leases.
