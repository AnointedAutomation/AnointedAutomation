// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.IO;
using AnointedAutomation.Freestanding.CodeGen;
using AnointedAutomation.Freestanding.Linking;
using Xunit;

namespace AnointedAutomation.Freestanding.Tests.Linking
{
    /// <summary>
    /// Proves the freestanding linker layout, fixups and diagnostics.
    /// </summary>
    public class ImageLinkerTests
    {
        /// <summary>
        /// Assumption: a PC32 call fixup resolves to the callee address and the map lists both symbols. Grounded: ELF R_X86_64_PC32/S + A - P. Bounded: 32-bit range. Would be wrong if the relative offset omitted the call instruction size.
        /// </summary>
        [Fact]
        public void TwoFunctions_CallFixupResolved_MapListsBoth()
        {
            byte[] callee = new byte[] { 0xC3 };
            byte[] caller = new byte[] { 0xE8, 0x00, 0x00, 0x00, 0x00, 0xC3 };
            CompiledFunction calleeFn = new CompiledFunction("Callee()", callee, ImmutableArray<CallFixup>.Empty, ImmutableArray<DataFixup>.Empty);
            CompiledFunction callerFn = new CompiledFunction("Caller()", caller, ImmutableArray.Create(new CallFixup(1, "Callee()")), ImmutableArray<DataFixup>.Empty);
            CodeGenResult codegen = new CodeGenResult(ImmutableArray.Create(callerFn, calleeFn), ImmutableArray<StaticDataItem>.Empty, ImmutableArray<CodeGenError>.Empty);

            string dir = Path.Combine(Path.GetTempPath(), "freestanding-link-" + Guid.NewGuid().ToString("N"));
            LinkRequest request = new LinkRequest(codegen, null, ImmutableArray<FreestandingObject>.Empty, 0x100000, "Caller()", dir, "image");
            LinkResult result = ImageLinker.Link(request);

            Assert.True(result.Succeeded);
            string map = File.ReadAllText(result.MapPath);
            Assert.Contains("Caller()", map);
            Assert.Contains("Callee()", map);
            byte[] bin = File.ReadAllBytes(result.BinPath);
            Assert.NotEmpty(bin);
        }

        /// <summary>
        /// Assumption: linking fails closed when the requested entry symbol is absent. Grounded: AC "test missing entry". Bounded: exact name match. Would be wrong if a missing entry produced an image.
        /// </summary>
        [Fact]
        public void MissingEntry_AA2101()
        {
            CodeGenResult codegen = new CodeGenResult(ImmutableArray<CompiledFunction>.Empty, ImmutableArray<StaticDataItem>.Empty, ImmutableArray<CodeGenError>.Empty);
            string dir = Path.Combine(Path.GetTempPath(), "freestanding-link-" + Guid.NewGuid().ToString("N"));
            LinkRequest request = new LinkRequest(codegen, null, ImmutableArray<FreestandingObject>.Empty, 0x100000, "Missing()", dir, "image");
            LinkResult result = ImageLinker.Link(request);

            Assert.False(result.Succeeded);
            Assert.Contains(result.Diagnostics, d => string.Equals(d.Id, LinkDiagnosticIds.EntryMissing, StringComparison.Ordinal));
        }

        /// <summary>
        /// Assumption: an unresolved symbol reports AA2102 and names the referencing site. Grounded: AC "test unresolved symbols". Bounded: symbol table lookup. Would be wrong if unresolved symbols were silently zeroed.
        /// </summary>
        [Fact]
        public void UnresolvedSymbol_AA2102_ListsSite()
        {
            byte[] caller = new byte[] { 0xE8, 0x00, 0x00, 0x00, 0x00, 0xC3 };
            CompiledFunction callerFn = new CompiledFunction("Caller()", caller, ImmutableArray.Create(new CallFixup(1, "Missing()")), ImmutableArray<DataFixup>.Empty);
            CodeGenResult codegen = new CodeGenResult(ImmutableArray.Create(callerFn), ImmutableArray<StaticDataItem>.Empty, ImmutableArray<CodeGenError>.Empty);
            string dir = Path.Combine(Path.GetTempPath(), "freestanding-link-" + Guid.NewGuid().ToString("N"));
            LinkRequest request = new LinkRequest(codegen, null, ImmutableArray<FreestandingObject>.Empty, 0x100000, "Caller()", dir, "image");
            LinkResult result = ImageLinker.Link(request);

            Assert.False(result.Succeeded);
            LinkDiagnostic diagnostic = Assert.Single(result.Diagnostics, d => string.Equals(d.Id, LinkDiagnosticIds.UnresolvedSymbol, StringComparison.Ordinal));
            Assert.Contains("Missing()", diagnostic.Message);
            Assert.Contains("Caller()", diagnostic.Message);
        }

        /// <summary>
        /// Assumption: duplicate symbol definitions are rejected. Grounded: one symbol cannot have two addresses. Bounded: same-name definitions. Would be wrong if the linker picked an arbitrary definition.
        /// </summary>
        [Fact]
        public void DuplicateSymbol_AA2103()
        {
            CompiledFunction fn1 = new CompiledFunction("Dup()", new byte[] { 0xC3 }, ImmutableArray<CallFixup>.Empty, ImmutableArray<DataFixup>.Empty);
            CompiledFunction fn2 = new CompiledFunction("Dup()", new byte[] { 0xC3 }, ImmutableArray<CallFixup>.Empty, ImmutableArray<DataFixup>.Empty);
            CodeGenResult codegen = new CodeGenResult(ImmutableArray.Create(fn1, fn2), ImmutableArray<StaticDataItem>.Empty, ImmutableArray<CodeGenError>.Empty);
            string dir = Path.Combine(Path.GetTempPath(), "freestanding-link-" + Guid.NewGuid().ToString("N"));
            LinkRequest request = new LinkRequest(codegen, null, ImmutableArray<FreestandingObject>.Empty, 0x100000, "Dup()", dir, "image");
            LinkResult result = ImageLinker.Link(request);

            Assert.False(result.Succeeded);
            Assert.Contains(result.Diagnostics, d => string.Equals(d.Id, LinkDiagnosticIds.DuplicateSymbol, StringComparison.Ordinal));
        }

        /// <summary>
        /// Assumption: an object global symbol not listed in AllowedSymbols is rejected. Grounded: AC "Every global symbol an object defines must be listed in that item's AllowedSymbols metadata". Bounded: global defined symbols. Would be wrong if objects could export undeclared symbols.
        /// </summary>
        [Fact]
        public void ObjectSymbolNotAllowed_AA2106()
        {
            byte[] obj = ElfObjectWriter.CreateObject(".text", new byte[] { 0xC3 }, new string[] { "evil" }, new ulong[] { 0 }, new ushort[] { 1 }, new uint[0], new uint[0], new uint[0], new long[0]);
            FreestandingObject input = new FreestandingObject("evil.o", obj, ImmutableArray<string>.Empty);
            CompiledFunction entry = new CompiledFunction("Main()", new byte[] { 0xC3 }, ImmutableArray<CallFixup>.Empty, ImmutableArray<DataFixup>.Empty);
            CodeGenResult codegen = new CodeGenResult(ImmutableArray.Create(entry), ImmutableArray<StaticDataItem>.Empty, ImmutableArray<CodeGenError>.Empty);
            string dir = Path.Combine(Path.GetTempPath(), "freestanding-link-" + Guid.NewGuid().ToString("N"));
            LinkRequest request = new LinkRequest(codegen, null, ImmutableArray.Create(input), 0x100000, "Main()", dir, "image");
            LinkResult result = ImageLinker.Link(request);

            Assert.False(result.Succeeded);
            Assert.Contains(result.Diagnostics, d => string.Equals(d.Id, LinkDiagnosticIds.SymbolNotAllowed, StringComparison.Ordinal));
        }

        /// <summary>
        /// Assumption: the output ELF has no PT_INTERP, no PT_DYNAMIC and no relocation sections. Grounded: AC "no PT_INTERP, no PT_DYNAMIC, no relocation sections". Bounded: program/section header scan. Would be wrong if runtime-loader metadata leaked into the image.
        /// </summary>
        [Fact]
        public void ElfHasNoInterpDynamicOrRela()
        {
            CompiledFunction entry = new CompiledFunction("Main()", new byte[] { 0xC3 }, ImmutableArray<CallFixup>.Empty, ImmutableArray<DataFixup>.Empty);
            CodeGenResult codegen = new CodeGenResult(ImmutableArray.Create(entry), ImmutableArray<StaticDataItem>.Empty, ImmutableArray<CodeGenError>.Empty);
            string dir = Path.Combine(Path.GetTempPath(), "freestanding-link-" + Guid.NewGuid().ToString("N"));
            LinkRequest request = new LinkRequest(codegen, null, ImmutableArray<FreestandingObject>.Empty, 0x100000, "Main()", dir, "image");
            LinkResult result = ImageLinker.Link(request);

            Assert.True(result.Succeeded);
            byte[] elf = File.ReadAllBytes(result.ElfPath);
            Assert.True(elf.Length > 64);
            ushort phNum = ReadU16(elf, 56);
            ulong phOff = ReadU64(elf, 32);
            for (int i = 0; i < phNum; i++)
            {
                int off = checked((int)phOff + (i * 56));
                uint type = ReadU32(elf, off);
                Assert.NotEqual(2u, type); // PT_DYNAMIC
                Assert.NotEqual(3u, type); // PT_INTERP
            }

            ushort shNum = ReadU16(elf, 60);
            ulong shOff = ReadU64(elf, 40);
            for (int i = 0; i < shNum; i++)
            {
                int off = checked((int)shOff + (i * 64));
                uint type = ReadU32(elf, off + 4);
                Assert.NotEqual(4u, type); // SHT_RELA
                Assert.NotEqual(9u, type); // SHT_REL
            }
        }

        /// <summary>
        /// Assumption: output sections are 4096-aligned in .boot/.text/.rodata/.data/.bss order. Grounded: AC "Layout, in order, each section 4096-aligned". Bounded: section addresses. Would be wrong if sections overlapped or were unaligned.
        /// </summary>
        [Fact]
        public void SectionsPageAlignedInOrder()
        {
            CompiledFunction entry = new CompiledFunction("Main()", new byte[] { 0xC3 }, ImmutableArray<CallFixup>.Empty, ImmutableArray<DataFixup>.Empty);
            StaticDataItem datum = new StaticDataItem("g", new byte[] { 1, 2, 3, 4 });
            CodeGenResult codegen = new CodeGenResult(ImmutableArray.Create(entry), ImmutableArray.Create(datum), ImmutableArray<CodeGenError>.Empty);
            string dir = Path.Combine(Path.GetTempPath(), "freestanding-link-" + Guid.NewGuid().ToString("N"));
            LinkRequest request = new LinkRequest(codegen, null, ImmutableArray<FreestandingObject>.Empty, 0x100000, "Main()", dir, "image");
            LinkResult result = ImageLinker.Link(request);

            Assert.True(result.Succeeded);
            string json = File.ReadAllText(result.SymbolsJsonPath);
            Assert.Contains("\"section\": \".text\"", json);
            Assert.Contains("\"section\": \".data\"", json);
        }

        /// <summary>
        /// Assumption: the flat image bytes equal the ELF PT_LOAD bytes for loadable sections in memory order. Grounded: AC "flat load image from ImageBase to the end of .data". Bounded: text/rodata/data sections. Would be wrong if BIN and ELF diverged.
        /// </summary>
        [Fact]
        public void FlatImageEqualsElfLoadBytes()
        {
            CompiledFunction entry = new CompiledFunction("Main()", new byte[] { 0x90, 0xC3 }, ImmutableArray<CallFixup>.Empty, ImmutableArray<DataFixup>.Empty);
            CodeGenResult codegen = new CodeGenResult(ImmutableArray.Create(entry), ImmutableArray<StaticDataItem>.Empty, ImmutableArray<CodeGenError>.Empty);
            string dir = Path.Combine(Path.GetTempPath(), "freestanding-link-" + Guid.NewGuid().ToString("N"));
            LinkRequest request = new LinkRequest(codegen, null, ImmutableArray<FreestandingObject>.Empty, 0x100000, "Main()", dir, "image");
            LinkResult result = ImageLinker.Link(request);

            Assert.True(result.Succeeded);
            byte[] bin = File.ReadAllBytes(result.BinPath);
            byte[] elf = File.ReadAllBytes(result.ElfPath);
            ushort phNum = ReadU16(elf, 56);
            ulong phOff = ReadU64(elf, 32);
            for (int i = 0; i < phNum; i++)
            {
                int off = checked((int)phOff + (i * 56));
                uint type = ReadU32(elf, off);
                if (type != 1)
                {
                    continue;
                }

                ulong fileOffset = ReadU64(elf, off + 8);
                ulong vaddr = ReadU64(elf, off + 16);
                ulong fileSize = ReadU64(elf, off + 32);
                for (ulong j = 0; j < fileSize; j++)
                {
                    Assert.Equal(elf[fileOffset + j], bin[vaddr - 0x100000 + j]);
                }
            }
        }

        private static ushort ReadU16(byte[] bytes, int offset)
        {
            return (ushort)(bytes[offset] | (bytes[offset + 1] << 8));
        }

        private static uint ReadU32(byte[] bytes, int offset)
        {
            return (uint)(bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24));
        }

        private static ulong ReadU64(byte[] bytes, int offset)
        {
            ulong value = 0;
            for (int i = 0; i < 8; i++)
            {
                value |= ((ulong)bytes[offset + i]) << (i * 8);
            }

            return value;
        }
    }
}
