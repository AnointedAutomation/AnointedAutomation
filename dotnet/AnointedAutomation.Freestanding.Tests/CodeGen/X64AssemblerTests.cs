// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Freestanding.CodeGen;
using Xunit;

namespace AnointedAutomation.Freestanding.Tests.CodeGen
{
    /// <summary>
    /// Unit tests for the x86-64 assembler: each emitted instruction matches its documented golden bytes, and
    /// Abs32 linker fixups and label references are recorded and patched correctly.
    /// </summary>
    public class X64AssemblerTests
    {
        /// <summary>
        /// Proves every system and 32-bit encoding the stub needs emits exactly the documented bytes, so the
        /// startup stub assembles to a known image the linker can fix up.
        /// </summary>
        [Theory]
        [MemberData(nameof(EncodingCases))]
        public void SystemEncodings_MatchGoldenBytes(string name, Action<X64Assembler> emit, byte[] expected)
        {
            X64Assembler assembler = new X64Assembler();
            emit(assembler);
            _ = name;
            Assert.Equal(expected, assembler.Bytes);
        }

        /// <summary>
        /// Proves Abs32 emits four placeholder bytes and records a fixup at the placeholder offset for the symbol,
        /// so the linker knows where to write the linked address.
        /// </summary>
        [Fact]
        public void Abs32_RecordsFixup_WithPlaceholderBytes()
        {
            X64Assembler assembler = new X64Assembler();
            assembler.Emit(0xFA);
            assembler.Abs32("kernel_entry");
            assembler.Emit(0xF4);

            byte[] bytes = assembler.Bytes;
            Assert.Equal(new byte[] { 0xFA, 0x00, 0x00, 0x00, 0x00, 0xF4 }, bytes);

            IReadOnlyList<Fixup> fixups = assembler.Fixups;
            Assert.Single(fixups);
            Assert.Equal(1, fixups[0].Offset);
            Assert.Equal(FixupKind.Abs32, fixups[0].Kind);
            Assert.Equal("kernel_entry", fixups[0].Symbol);
        }

        /// <summary>
        /// Proves LabelAbs32 writes the label address immediately when the label is already defined.
        /// </summary>
        [Fact]
        public void LabelAbs32_DefinedBefore_PatchesAddress()
        {
            X64Assembler assembler = new X64Assembler();
            assembler.DefineLabel("gdt");
            assembler.Emit(0x0F);
            assembler.LabelAbs32("gdt");

            Assert.Equal(new byte[] { 0x0F, 0x00, 0x00, 0x00, 0x00 }, assembler.Bytes);
        }

        /// <summary>
        /// Proves LabelAbs32 patches a forward reference when the label is defined later, so the stub can refer to
        /// symbols that appear after their use (for example the far jump target).
        /// </summary>
        [Fact]
        public void LabelAbs32_DefinedAfter_PatchesForwardReference()
        {
            X64Assembler assembler = new X64Assembler();
            assembler.LabelAbs32("start64");
            assembler.Emit(0xEA);
            assembler.DefineLabel("start64");

            Assert.Equal(new byte[] { 0x05, 0x00, 0x00, 0x00, 0xEA }, assembler.Bytes);
        }

        /// <summary>
        /// Proves Abs32 refuses a null or whitespace symbol, so a missing call target fails where it is written.
        /// </summary>
        [Fact]
        public void Abs32_InvalidSymbol_Throws()
        {
            X64Assembler assembler = new X64Assembler();
            Assert.Throws<ArgumentException>(() => assembler.Abs32(""));
            Assert.Throws<ArgumentException>(() => assembler.Abs32(null!));
        }

        /// <summary>
        /// Proves DefineLabel refuses an empty or duplicate name, so a mistyped label fails where it is written.
        /// </summary>
        [Fact]
        public void DefineLabel_InvalidOrDuplicate_Throws()
        {
            X64Assembler assembler = new X64Assembler();
            Assert.Throws<ArgumentException>(() => assembler.DefineLabel(""));
            assembler.DefineLabel("foo");
            Assert.Throws<ArgumentException>(() => assembler.DefineLabel("foo"));
        }

        public static IEnumerable<object[]> EncodingCases()
        {
            yield return new object[] { "cli", (Action<X64Assembler>)(a => a.Cli()), new byte[] { 0xFA } };
            yield return new object[] { "sti", (Action<X64Assembler>)(a => a.Sti()), new byte[] { 0xFB } };
            yield return new object[] { "hlt", (Action<X64Assembler>)(a => a.Hlt()), new byte[] { 0xF4 } };
            yield return new object[] { "nop", (Action<X64Assembler>)(a => a.Nop()), new byte[] { 0x90 } };
            yield return new object[] { "int3", (Action<X64Assembler>)(a => a.Int3()), new byte[] { 0xCC } };
            yield return new object[] { "rep stosd", (Action<X64Assembler>)(a => a.RepStosd()), new byte[] { 0xF3, 0xAA } };
            yield return new object[] { "stosd", (Action<X64Assembler>)(a => a.Stosd()), new byte[] { 0xAA } };
            yield return new object[] { "mov edi, eax", (Action<X64Assembler>)(a => a.Mov32To32(7, 0)), new byte[] { 0x89, 0xC7 } };
            yield return new object[] { "mov eax, edi", (Action<X64Assembler>)(a => a.Mov32From32(0, 7)), new byte[] { 0x8B, 0xC7 } };
            yield return new object[] { "mov eax, 0x12345678", (Action<X64Assembler>)(a => a.Mov32Imm32(0, 0x12345678u)), new byte[] { 0xB8, 0x78, 0x56, 0x34, 0x12 } };
            yield return new object[] { "mov edi, 0x1000", (Action<X64Assembler>)(a => a.Mov32Imm32(7, 0x1000u)), new byte[] { 0xBF, 0x00, 0x10, 0x00, 0x00 } };
            yield return new object[] { "mov rax, imm64", (Action<X64Assembler>)(a => a.Mov64Imm64(0, 0x1122334455667788ul)), new byte[] { 0x48, 0xB8, 0x88, 0x77, 0x66, 0x55, 0x44, 0x33, 0x22, 0x11 } };
            yield return new object[] { "mov r10, imm64", (Action<X64Assembler>)(a => a.Mov64Imm64(10, 0x1122334455667788ul)), new byte[] { 0x49, 0xBA, 0x88, 0x77, 0x66, 0x55, 0x44, 0x33, 0x22, 0x11 } };
            yield return new object[] { "or eax, 1", (Action<X64Assembler>)(a => a.Or32Imm32(0, 1u)), new byte[] { 0x81, 0xC8, 0x01, 0x00, 0x00, 0x00 } };
            yield return new object[] { "add eax, 2", (Action<X64Assembler>)(a => a.Add32Imm32(0, 2u)), new byte[] { 0x81, 0xC0, 0x02, 0x00, 0x00, 0x00 } };
            yield return new object[] { "mov eax, cr0", (Action<X64Assembler>)(a => a.Mov32FromCr(0, 0)), new byte[] { 0x0F, 0x20, 0xC0 } };
            yield return new object[] { "mov cr0, eax", (Action<X64Assembler>)(a => a.MovCr32(0, 0)), new byte[] { 0x0F, 0x22, 0xC0 } };
            yield return new object[] { "wrmsr", (Action<X64Assembler>)(a => a.Wrmsr()), new byte[] { 0x0F, 0x30 } };
            yield return new object[] { "rdmsr", (Action<X64Assembler>)(a => a.Rdmsr()), new byte[] { 0x0F, 0x32 } };
            yield return new object[] { "lgdt [eax]", (Action<X64Assembler>)(a => a.LgdtReg(0)), new byte[] { 0x0F, 0x01, 0x10 } };
            yield return new object[] { "lgdt [edi]", (Action<X64Assembler>)(a => a.LgdtReg(7)), new byte[] { 0x0F, 0x01, 0x17 } };
            yield return new object[] { "far jmp 0x08:start64", (Action<X64Assembler>)(a => a.FarJmp("start64", 0x0008)), new byte[] { 0xEA, 0x00, 0x00, 0x00, 0x00, 0x08, 0x00 } };
            yield return new object[] { "call eax", (Action<X64Assembler>)(a => a.CallReg32(0)), new byte[] { 0xFF, 0xD0 } };
            yield return new object[] { "call edi", (Action<X64Assembler>)(a => a.CallReg32(7)), new byte[] { 0xFF, 0xD7 } };
            yield return new object[] { "jmp eax", (Action<X64Assembler>)(a => a.JmpReg32(0)), new byte[] { 0xFF, 0xE0 } };
            yield return new object[] { "loop -4", (Action<X64Assembler>)(a => a.LoopRel8(-4)), new byte[] { 0xE2, 0xFC } };
            yield return new object[] { "jmp +5", (Action<X64Assembler>)(a => a.JmpRel8(5)), new byte[] { 0xEB, 0x05 } };
            yield return new object[] { "mov ds, ax", (Action<X64Assembler>)(a => a.MovSeg16(3, 0)), new byte[] { 0x8E, 0xD8 } };
            yield return new object[] { "mov ss, ax", (Action<X64Assembler>)(a => a.MovSeg16(2, 0)), new byte[] { 0x8E, 0xD0 } };
        }
    }
}
