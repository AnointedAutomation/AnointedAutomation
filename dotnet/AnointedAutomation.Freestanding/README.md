# AnointedAutomation.Freestanding

Jesus is King ✝️

Host-side x86-64 code generator for the validated freestanding subset with an explicit calling convention. Checked contracts for the documented patterns, not proven memory safety.

## Backend and calling convention

Backend: our own x86-64 code generator in C# that lowers Roslyn `IOperation` trees. No LLVM, no clang, no NativeAOT/ILCompiler, no new NuGet package.

Calling convention "AA-SysV": integer and pointer arguments in `rdi, rsi, rdx, rcx, r8, r9` (max 6, enforced by AA2009), `ref`/`in`/`out` and `this` passed as pointers, result in `rax`, callee-saved `rbx, rbp, r12` to `r15`, stack 16-byte aligned at `call`, no red zone, direction flag clear.

Unsupported cases: operations outside the validated subset return a `CodeGenError` naming the operation and location instead of calling anything; no fallback to hosted .NET.

## Building an image

The `AnointedAutomation.Freestanding` package ships `build/AnointedAutomation.Freestanding.targets`. Set `FreestandingTarget=true` to run the pipeline after `CoreCompile` through the `anointed-freestanding` CLI (`Exec`, not an in-process task).

Required MSBuild properties:

- `FreestandingCliDll`: path to `AnointedAutomation.Freestanding.Cli.dll`.
- `FreestandingImageBase`: image base address (for example `0x100000`).
- `FreestandingEntry`: required entry symbol name.

Optional inputs:

- `FreestandingOutputDir` (default `$(OutDir)freestanding/`)
- `FreestandingOutputName` (default `$(AssemblyName)`)
- `@(FreestandingSource)`, `@(FreestandingObject)` with `AllowedSymbols` metadata, `@(FreestandingAllowedExtern)`

The target writes a response file and runs `dotnet "<FreestandingCliDll>" build @freestanding.rsp`. The normal hosted DLL the project also produces is unused and documented as such. `RunAnalyzers=false` does not disable validation because the CLI runs validation itself.

Outputs in `<OutputDirectory>`:

- `<name>.elf` (ELF64 `ET_EXEC`, one `PT_LOAD` per load section, `.symtab`/`.strtab`, no `PT_INTERP`, no `PT_DYNAMIC`, no relocation sections)
- `<name>.bin` (flat load image from `ImageBase` to end of `.data`)
- `<name>.map`
- `<name>.symbols.json`

## Link map format

Each map line is:

`0x<address16> 0x<size8> <section> <symbol> <provenance>`

Provenance is `csharp:<name>`, `startup:<stub name>`, or `object:<file name>`. `symbols.json` contains the same fields as objects: `name`, `address`, `size`, `section`, `provenance`.

## Ownership / unsupported cases

The linker accepts only generated `CodeGenResult` input, optional `StartupStub` bytes/symbols/fixups, and ELF64 little-endian `ET_REL` `EM_X86_64` objects with `.text*`/`.rodata*`/`.data*`/`.bss*` sections and `R_X86_64_PC32`, `R_X86_64_PLT32`, `R_X86_64_64` relocations. Every object global symbol must be listed in `AllowedSymbols`. Missing entry, unresolved/duplicate symbols, unsupported objects/relocations, relocation overflow, and disallowed object symbols fail with AA2101-AA2106 diagnostics.
