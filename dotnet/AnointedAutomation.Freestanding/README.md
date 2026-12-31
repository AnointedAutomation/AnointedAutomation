# AnointedAutomation.Freestanding

Jesus is King ✝️

Freestanding C# subset contract, host-side validator, and image audit helpers. Checked contracts for the documented patterns, not proven memory safety.

## What it includes

- Freestanding subset validator (`FreestandingValidator`) and diagnostics.
- Image audit library (`ImageAuditor`) for linked freestanding images.
- CLI (`anointed-freestanding`) audit command that writes a machine-readable JSON result.

## Auditing an image

Audit the pre-strip ELF, flat binary, and link map produced by the freestanding build/link step:

```bash
anointed-freestanding audit --elf hello.elf --bin hello.bin --map hello.map --out hello.audit.json
```

Exit codes:

- `0` audit passed
- `1` audit failed (findings are printed as `error AA22xx: ...`)
- `2` usage/input error

The command writes `<name>.audit.json` with:

- `imageSha256` (SHA-256 of `.bin`)
- `elfSha256` (SHA-256 of `.elf`)
- `verdict` (`pass` or `fail`)
- `symbols` (ordered by address)
- `objects` (file, sha256, allowedSymbols)
- `findings` (code, message, symbol)

## Forbidden symbols

The audit fails on these exact symbol names:

`memcpy`, `memset`, `memmove`, `memcmp`, `strlen`, `malloc`, `calloc`, `realloc`, `free`, `abort`, `exit`, `__stack_chk_fail`, `__stack_chk_guard`, `__udivti3`, `__divti3`, `__umodti3`, `__modti3`, `__muldi3`, `__popcountdi2`, `__tls_get_addr`, `dlopen`, `dlsym`, `_start`, `__libc_start_main`

It also fails on these symbol prefixes:

`_Unwind_`, `__cxa_`, `__gxx_`, `Rhp`, `S_P_CoreLib_`, `RhNew`, `coreclr_`, `mono_`, `GC_`, `__asan_`, `__ubsan_`

## Why an empty import table is not enough

Static linking copies helper code into the image without leaving an import. An image can have no dynamic loader, no `PT_INTERP`/`PT_DYNAMIC`, and no import table, yet still contain forbidden runtime, libc, or compiler-runtime helpers such as `memcpy` or `__udivti3`. The audit therefore checks ELF structure, undefined symbols, link-map provenance, allowed object symbols, and a forbidden-symbol scan over the linked symbols.

## MSBuild audit hook

The package includes `build/AnointedAutomation.Freestanding.targets`. When `FreestandingAudit` is `true`, it runs the audit after `Build` using:

- `FreestandingElfPath`
- `FreestandingBinPath`
- `FreestandingMapPath`
- `FreestandingAuditOutPath`

## Scope

This package documents and checks the declared freestanding subset and image provenance rules. It does not claim a successful boot or executable format alone proves independence, and it does not claim Rust-equivalent or proven memory safety.
