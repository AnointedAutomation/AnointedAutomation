# AnointedAutomation.Freestanding

Jesus is King ✝️

Freestanding x86-64 startup for the AnointedAutomation suite: an assembler, a Multiboot 1 header and a startup stub that compiles restricted C# to a freestanding image without a linked .NET runtime.

## Boot protocol

Multiboot 1, loaded by QEMU's built-in `-kernel` loader. The header uses flags `0x00010002` (memory info requested, a.out-kludge address fields valid) and the image is a flat binary loaded at `0x100000` (`ImageBase`).

The stub (`__aa_start32`) runs in 32-bit protected mode:
- `cli`; preserve the Multiboot magic (`eax`) in `edi` and the info address (`ebx`) in `esi`.
- Zero `.bss` with `rep stosd` from `__aa_bss_start` to `__aa_bss_end`.
- Build 4 KiB-aligned page tables (`__aa_pml4`, `__aa_pdpt`, `__aa_pd`) in `.bss`: 512 2 MiB entries identity-mapping the first 1 GiB, present + writable + page-size.
- Load `cr3` with the PML4 address, set `cr4.PAE`, set `EFER.LME` (`wrmsr` MSR `0xC0000080`), set `cr0.PG` — now in 64-bit long mode with an identity map.
- `lgdt` a three-entry GDT (null, 64-bit code `0x08`, data `0x10`) stored in `.boot`, then far jump to `__aa_start64`.

The 64-bit part (`__aa_start64`):
- Load `ds`, `es`, `ss` with `0x10`; set `rsp` to `__aa_stack_top` (16 KiB stack in `.bss`, 16-byte aligned).
- Zero-extend the magic (`mov edi, edi`) and info address (`mov esi, esi`), then `call <EntrySymbol>`.
- On return: `cli; hlt` and `jmp` back to the `hlt`.

No IDT and no interrupts are set up; a CPU fault triple-faults and QEMU with `-no-reboot` exits. SSE is not initialized.

## Installation

```bash
dotnet add package AnointedAutomation.Freestanding
```

- Target framework: `net10.0`
- Dependencies: none

## Usage

Set the MSBuild property `FreestandingStartup` to `multiboot1` (any other value fails the build). The CLI adds the stub and forces the entry point to `__aa_start32`; the C# `[EntryPoint]` method becomes the stub's call target:

```csharp
[EntryPoint]
static void KernelMain(uint multibootMagic, ulong multibootInfo)
{
    // validated by the C# kernel fixture
}
```
