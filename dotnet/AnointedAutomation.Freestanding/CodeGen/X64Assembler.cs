// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Freestanding.CodeGen
{
    /// <summary>
    /// The kind of a linker fixup recorded by the assembler. The linker patches the placeholder bytes at
    /// <see cref="Fixup.Offset"/> once it knows the linked address of <see cref="Fixup.Symbol"/>.
    /// </summary>
    public enum FixupKind
    {
        /// <summary>
        /// A 32-bit absolute address, patched with the linked address of the symbol.
        /// </summary>
        Abs32,
    }

    /// <summary>
    /// One fixup the linker must resolve: patch the 4 bytes at <see cref="Offset"/> with the linked address of
    /// <see cref="Symbol"/>.
    /// </summary>
    public sealed class Fixup
    {
        /// <summary>
        /// Creates a fixup.
        /// </summary>
        /// <param name="offset">The offset, in the emitted byte buffer, of the 4-byte placeholder to patch.</param>
        /// <param name="kind">The kind of fixup to apply.</param>
        /// <param name="symbol">The symbol whose linked address fills the placeholder.</param>
        /// <exception cref="ArgumentException"><paramref name="symbol"/> is null or white space.</exception>
        public Fixup(int offset, FixupKind kind, string symbol)
        {
            Offset = offset;
            Kind = kind;
            Symbol = Required(symbol, nameof(symbol));
        }

        /// <summary>Gets the offset of the placeholder to patch.</summary>
        public int Offset { get; }

        /// <summary>Gets the kind of fixup to apply.</summary>
        public FixupKind Kind { get; }

        /// <summary>Gets the symbol whose linked address fills the placeholder.</summary>
        public string Symbol { get; }

        private static string Required(string text, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("A fixup needs a symbol name.", parameterName);
            }

            return text;
        }
    }

    /// <summary>
    /// Emits x86-64 machine code, with 32-bit protected-mode forms, labels and Abs32 linker fixups, into a flat
    /// byte buffer. One encoder is used for both the 32-bit and the 64-bit part of the freestanding startup stub.
    /// </summary>
    public sealed class X64Assembler
    {
        private readonly List<byte> _bytes = new();
        private readonly Dictionary<string, int> _labels = new(StringComparer.Ordinal);
        private readonly List<LabelReference> _pendingLabels = new();
        private readonly List<Fixup> _fixups = new();

        /// <summary>
        /// Creates an empty assembler.
        /// </summary>
        public X64Assembler()
        {
        }

        /// <summary>Gets the current emit offset, equal to the number of bytes emitted so far.</summary>
        public int Offset => _bytes.Count;

        /// <summary>Gets the emitted bytes.</summary>
        public byte[] Bytes => _bytes.ToArray();

        /// <summary>Gets the Abs32 linker fixups recorded so far, in emission order.</summary>
        public IReadOnlyList<Fixup> Fixups => _fixups;

        /// <summary>
        /// Emits one byte.
        /// </summary>
        /// <param name="value">The byte to emit.</param>
        public void Emit(byte value)
        {
            _bytes.Add(value);
        }

        /// <summary>
        /// Emits a sequence of bytes.
        /// </summary>
        /// <param name="bytes">The bytes to emit.</param>
        /// <exception cref="ArgumentNullException"><paramref name="bytes"/> is null.</exception>
        public void Emit(ReadOnlySpan<byte> bytes)
        {
            for (int i = 0; i < bytes.Length; i++)
            {
                _bytes.Add(bytes[i]);
            }
        }

        /// <summary>
        /// Emits a little-endian 16-bit unsigned integer.
        /// </summary>
        /// <param name="value">The value to emit.</param>
        public void EmitU16(ushort value)
        {
            _bytes.Add((byte)(value & 0xFF));
            _bytes.Add((byte)((value >> 8) & 0xFF));
        }

        /// <summary>
        /// Emits a little-endian 32-bit unsigned integer.
        /// </summary>
        /// <param name="value">The value to emit.</param>
        public void EmitU32(uint value)
        {
            _bytes.Add((byte)(value & 0xFF));
            _bytes.Add((byte)((value >> 8) & 0xFF));
            _bytes.Add((byte)((value >> 16) & 0xFF));
            _bytes.Add((byte)((value >> 24) & 0xFF));
        }

        /// <summary>
        /// Defines a label at the current offset and patches any earlier forward references to it.
        /// </summary>
        /// <param name="name">The label name.</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or white space, or the label is already defined.</exception>
        public void DefineLabel(string name)
        {
            ValidateLabelName(name);
            if (_labels.ContainsKey(name))
            {
                throw new ArgumentException("The label '" + name + "' is already defined.", nameof(name));
            }

            _labels[name] = _bytes.Count;
            for (int i = 0; i < _pendingLabels.Count; i++)
            {
                LabelReference reference = _pendingLabels[i];
                if (string.Equals(reference.Name, name, StringComparison.Ordinal))
                {
                    EmitU32At(reference.Offset, (uint)_labels[name]);
                }
            }
        }

        /// <summary>
        /// Emits a 4-byte placeholder for an absolute address and records an Abs32 linker fixup at that offset.
        /// </summary>
        /// <param name="symbol">The symbol whose linked address the linker writes into the placeholder.</param>
        /// <exception cref="ArgumentException"><paramref name="symbol"/> is null or white space.</exception>
        public void Abs32(string symbol)
        {
            _fixups.Add(new Fixup(_bytes.Count, FixupKind.Abs32, Required(symbol, nameof(symbol))));
            EmitU32(0);
        }

        /// <summary>
        /// Emits a 4-byte placeholder for the absolute address of a label, patched when the label is defined.
        /// </summary>
        /// <param name="name">The label whose address fills the placeholder.</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or white space.</exception>
        public void LabelAbs32(string name)
        {
            ValidateLabelName(name);
            int offset = _bytes.Count;
            if (_labels.TryGetValue(name, out int address))
            {
                EmitU32((uint)address);
            }
            else
            {
                EmitU32(0);
                _pendingLabels.Add(new LabelReference(offset, name));
            }
        }

        /// <summary>
        /// Builds a ModR/M byte: <c>mod(2) reg(3) r/m(3)</c>.
        /// </summary>
        /// <param name="mod">The mod field.</param>
        /// <param name="reg">The reg field.</param>
        /// <param name="rM">The r/m field.</param>
        /// <returns>The ModR/M byte.</returns>
        public static byte Modrm(byte mod, byte reg, byte rM)
        {
            return (byte)((mod << 6) | (reg << 3) | rM);
        }

        /// <summary>
        /// Emits `cli`: clear interrupts.
        /// </summary>
        public void Cli()
        {
            Emit(0xFA);
        }

        /// <summary>
        /// Emits `sti`: set interrupts.
        /// </summary>
        public void Sti()
        {
            Emit(0xFB);
        }

        /// <summary>
        /// Emits `hlt`: halt.
        /// </summary>
        public void Hlt()
        {
            Emit(0xF4);
        }

        /// <summary>
        /// Emits `nop`.
        /// </summary>
        public void Nop()
        {
            Emit(0x90);
        }

        /// <summary>
        /// Emits `int3`: software breakpoint.
        /// </summary>
        public void Int3()
        {
            Emit(0xCC);
        }

        /// <summary>
        /// Emits `mov r32, r32` (`89 /r`).
        /// </summary>
        /// <param name="dest">The destination register (eax=0, ecx=1, edx=2, ebx=3, esp=4, ebp=5, esi=6, edi=7).</param>
        /// <param name="src">The source register, same numbering.</param>
        public void Mov32To32(int dest, int src)
        {
            Emit(0x89);
            Emit(Modrm(3, (byte)src, (byte)dest));
        }

        /// <summary>
        /// Emits `mov r32, r/m32` (`8B /r`).
        /// </summary>
        /// <param name="dest">The destination register.</param>
        /// <param name="src">The source register.</param>
        public void Mov32From32(int dest, int src)
        {
            Emit(0x8B);
            Emit(Modrm(3, (byte)dest, (byte)src));
        }

        /// <summary>
        /// Emits `mov r32, imm32` (`B8 + rd`).
        /// </summary>
        /// <param name="reg">The destination register (eax=0 ... edi=7).</param>
        /// <param name="imm">The 32-bit immediate.</param>
        public void Mov32Imm32(int reg, uint imm)
        {
            Emit((byte)(0xB8 + (reg & 7)));
            EmitU32(imm);
        }

        /// <summary>
        /// Emits `mov r64, imm64` (`REX.W B8 + rd`).
        /// </summary>
        /// <param name="reg">The destination register (rax=0 ... r15=15).</param>
        /// <param name="imm">The 64-bit immediate.</param>
        public void Mov64Imm64(int reg, ulong imm)
        {
            Emit((byte)(0x48 | ((reg & 8) != 0 ? 1 : 0)));
            Emit((byte)(0xB8 + (reg & 7)));
            _bytes.Add((byte)(imm & 0xFF));
            _bytes.Add((byte)((imm >> 8) & 0xFF));
            _bytes.Add((byte)((imm >> 16) & 0xFF));
            _bytes.Add((byte)((imm >> 24) & 0xFF));
            _bytes.Add((byte)((imm >> 32) & 0xFF));
            _bytes.Add((byte)((imm >> 40) & 0xFF));
            _bytes.Add((byte)((imm >> 48) & 0xFF));
            _bytes.Add((byte)((imm >> 56) & 0xFF));
        }

        /// <summary>
        /// Emits `or r/m32, imm32` (`81 /1 id`).
        /// </summary>
        /// <param name="reg">The destination register.</param>
        /// <param name="imm">The 32-bit immediate.</param>
        public void Or32Imm32(int reg, uint imm)
        {
            Emit(0x81);
            Emit(Modrm(3, 1, (byte)reg));
            EmitU32(imm);
        }

        /// <summary>
        /// Emits `add r/m32, imm32` (`81 /0 id`).
        /// </summary>
        /// <param name="reg">The destination register.</param>
        /// <param name="imm">The 32-bit immediate.</param>
        public void Add32Imm32(int reg, uint imm)
        {
            Emit(0x81);
            Emit(Modrm(3, 0, (byte)reg));
            EmitU32(imm);
        }

        /// <summary>
        /// Emits `mov r32, CRn` (`0F 20 /r`).
        /// </summary>
        /// <param name="dest">The destination general register.</param>
        /// <param name="cr">The control register number (CR0=0 ... CR7=7).</param>
        public void Mov32FromCr(int dest, int cr)
        {
            Emit(0x0F);
            Emit(0x20);
            Emit(Modrm(3, (byte)cr, (byte)dest));
        }

        /// <summary>
        /// Emits `mov CRn, r32` (`0F 22 /r`).
        /// </summary>
        /// <param name="cr">The control register number (CR0=0 ... CR7=7).</param>
        /// <param name="src">The source general register.</param>
        public void MovCr32(int cr, int src)
        {
            Emit(0x0F);
            Emit(0x22);
            Emit(Modrm(3, (byte)cr, (byte)src));
        }

        /// <summary>
        /// Emits `wrmsr` (`0F 30`).
        /// </summary>
        public void Wrmsr()
        {
            Emit(0x0F);
            Emit(0x30);
        }

        /// <summary>
        /// Emits `rdmsr` (`0F 32`).
        /// </summary>
        public void Rdmsr()
        {
            Emit(0x0F);
            Emit(0x32);
        }

        /// <summary>
        /// Emits `lgdt [reg]` (`0F 01 /2` with a register memory operand).
        /// </summary>
        /// <param name="reg">The register holding the GDT descriptor address (eax=0 ... edi=7).</param>
        public void LgdtReg(int reg)
        {
            Emit(0x0F);
            Emit(0x01);
            Emit(Modrm(0, 2, (byte)reg));
        }

        /// <summary>
        /// Emits `jmp ptr16:32` (`EA`): a far jump to a 32-bit offset and a 16-bit selector, with an Abs32
        /// linker fixup for the offset.
        /// </summary>
        /// <param name="offsetSymbol">The symbol whose linked address is the 32-bit offset.</param>
        /// <param name="selector">The 16-bit segment selector.</param>
        /// <exception cref="ArgumentException"><paramref name="offsetSymbol"/> is null or white space.</exception>
        public void FarJmp(string offsetSymbol, ushort selector)
        {
            Emit(0xEA);
            Abs32(offsetSymbol);
            EmitU16(selector);
        }

        /// <summary>
        /// Emits `jmp r/m32` (`FF /4`): an indirect near jump through a register.
        /// </summary>
        /// <param name="reg">The register holding the target address.</param>
        public void JmpReg32(int reg)
        {
            Emit(0xFF);
            Emit(Modrm(3, 4, (byte)reg));
        }

        /// <summary>
        /// Emits `call r/m32` (`FF /2`): an indirect near call through a register.
        /// </summary>
        /// <param name="reg">The register holding the call target address.</param>
        public void CallReg32(int reg)
        {
            Emit(0xFF);
            Emit(Modrm(3, 2, (byte)reg));
        }

        /// <summary>
        /// Emits `rep stosd` (`F3 AA`): fill memory at `es:edi` with `eax`, `ecx` times.
        /// </summary>
        public void RepStosd()
        {
            Emit(0xF3);
            Emit(0xAA);
        }

        /// <summary>
        /// Emits `stosd` (`AA`): store `eax` at `es:edi`.
        /// </summary>
        public void Stosd()
        {
            Emit(0xAA);
        }

        /// <summary>
        /// Emits `loop rel8` (`E2`): decrement `ecx` and jump if not zero.
        /// </summary>
        /// <param name="relative">The signed 8-bit offset from the next instruction.</param>
        public void LoopRel8(sbyte relative)
        {
            Emit(0xE2);
            Emit((byte)relative);
        }

        /// <summary>
        /// Emits `jmp rel8` (`EB`).
        /// </summary>
        /// <param name="relative">The signed 8-bit offset from the next instruction.</param>
        public void JmpRel8(sbyte relative)
        {
            Emit(0xEB);
            Emit((byte)relative);
        }

        /// <summary>
        /// Emits `mov sreg, r/m16` (`8E /r`): load a segment register from a general register.
        /// </summary>
        /// <param name="segReg">The segment register (es=0, ss=2, ds=3, fs=4, gs=7).</param>
        /// <param name="srcReg">The source general register (ax=0 ... di=7).</param>
        public void MovSeg16(int segReg, int srcReg)
        {
            Emit(0x8E);
            Emit(Modrm(3, (byte)segReg, (byte)srcReg));
        }

        private static string Required(string text, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("A value is required.", parameterName);
            }

            return text;
        }

        private static void ValidateLabelName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A label needs a non-empty name.", nameof(name));
            }
        }

        private void EmitU32At(int offset, uint value)
        {
            _bytes[offset] = (byte)(value & 0xFF);
            _bytes[offset + 1] = (byte)((value >> 8) & 0xFF);
            _bytes[offset + 2] = (byte)((value >> 16) & 0xFF);
            _bytes[offset + 3] = (byte)((value >> 24) & 0xFF);
        }

        private sealed class LabelReference
        {
            public LabelReference(int offset, string name)
            {
                Offset = offset;
                Name = name;
            }

            public int Offset { get; }

            public string Name { get; }
        }
    }
}
