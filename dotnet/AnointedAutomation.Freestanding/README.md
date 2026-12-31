# AnointedAutomation.Freestanding

Jesus is King ✝️

Host-side x86-64 code generator for the validated freestanding subset with an explicit calling convention. Checked contracts for the documented patterns, not proven memory safety.

## Backend and calling convention

Backend: our own x86-64 code generator in C# that lowers Roslyn `IOperation` trees. No LLVM, no clang, no NativeAOT/ILCompiler, no new NuGet package.

Calling convention "AA-SysV": integer and pointer arguments in `rdi, rsi, rdx, rcx, r8, r9` (max 6, enforced by AA2009), `ref`/`in`/`out` and `this` passed as pointers, result in `rax`, callee-saved `rbx, rbp, r12` to `r15`, stack 16-byte aligned at `call`, no red zone, direction flag clear.

Unsupported cases: operations outside the validated subset return a `CodeGenError` naming the operation and location instead of calling anything; no fallback to hosted .NET.
