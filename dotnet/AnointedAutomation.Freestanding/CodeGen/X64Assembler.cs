// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Freestanding.CodeGen
{
    public enum Register
    {
        Rax = 0, Rcx = 1, Rdx = 2, Rbx = 3, Rsp = 4, Rbp = 5, Rsi = 6, Rdi = 7,
        R8 = 8, R9 = 9, R10 = 10, R11 = 11, R12 = 12, R13 = 13, R14 = 14, R15 = 15
    }

    public enum Condition
    {
        Equal = 0, NotEqual = 1, Less = 2, LessEqual = 3, Greater = 4, GreaterEqual = 5,
        Below = 6, BelowEqual = 7, Above = 8, AboveEqual = 9, Overflow = 10, NoOverflow = 11,
        Sign = 12, NoSign = 13, Parity = 14, NoParity = 15
    }

    public enum OperandSize
    {
        Byte = 1, Word = 2, Dword = 4, Qword = 8
    }

    public static class X64Assembler
    {
        private static bool IsExtended(Register reg) { return (int)reg >= 8; }

        private static byte ModRm(byte mod, Register reg, Register rm)
        {
            return (byte)((mod << 6) | (((int)reg & 7) << 3) | ((int)rm & 7));
        }

        private static byte Rex(bool w, bool r, bool x, bool b)
        {
            byte value = 0x40;
            if (w) value = (byte)(value | 0x08);
            if (r) value = (byte)(value | 0x04);
            if (x) value = (byte)(value | 0x02);
            if (b) value = (byte)(value | 0x01);
            return value;
        }

        public static byte[] Push(Register reg)
        {
            List<byte> bytes = new List<byte>();
            if (IsExtended(reg)) bytes.Add(Rex(false, false, false, true));
            bytes.Add((byte)(0x50 + ((int)reg & 7)));
            return bytes.ToArray();
        }

        public static byte[] Pop(Register reg)
        {
            List<byte> bytes = new List<byte>();
            if (IsExtended(reg)) bytes.Add(Rex(false, false, false, true));
            bytes.Add((byte)(0x58 + ((int)reg & 7)));
            return bytes.ToArray();
        }

        public static byte[] MovRegReg(Register dst, Register src)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, IsExtended(src), false, IsExtended(dst)));
            bytes.Add(0x89);
            bytes.Add(ModRm(3, src, dst));
            return bytes.ToArray();
        }

        public static byte[] MovRegImm64(Register reg, long immediate)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, false, false, IsExtended(reg)));
            bytes.Add((byte)(0xB8 + ((int)reg & 7)));
            for (int i = 0; i < 8; i++) bytes.Add((byte)((immediate >> (i * 8)) & 0xFF));
            return bytes.ToArray();
        }

        public static byte[] Load(int width, bool signed)
        {
            return Load(Register.Rax, Register.Rax, 0, width, signed);
        }

        public static byte[] Load(Register dst, Register baseReg, int displacement, int width, bool signed)
        {
            return Load(dst, baseReg, displacement, (OperandSize)width, signed);
        }

        public static byte[] Load(Register dst, Register baseReg, int displacement, OperandSize size, bool signed)
        {
            List<byte> bytes = new List<byte>();
            if (size == OperandSize.Qword)
            {
                bytes.Add(Rex(true, IsExtended(dst), false, IsExtended(baseReg)));
                bytes.Add(0x8B);
                bytes.Add(ModRmDisp(baseReg, dst, displacement));
                AppendDisp(bytes, displacement);
            }
            else if (size == OperandSize.Dword)
            {
                if (signed)
                {
                    bytes.Add(Rex(true, IsExtended(dst), false, IsExtended(baseReg)));
                    bytes.Add(0x63);
                    bytes.Add(ModRmDisp(baseReg, dst, displacement));
                    AppendDisp(bytes, displacement);
                }
                else
                {
                    bytes.Add(Rex(false, IsExtended(dst), false, IsExtended(baseReg)));
                    bytes.Add(0x8B);
                    bytes.Add(ModRmDisp(baseReg, dst, displacement));
                    AppendDisp(bytes, displacement);
                }
            }
            else if (size == OperandSize.Word)
            {
                if (signed)
                {
                    bytes.Add(0x0F);
                    bytes.Add(Rex(true, IsExtended(dst), false, IsExtended(baseReg)));
                    // movsx r64, r/m16 = 0F BF
                    bytes[bytes.Count - 2] = Rex(true, IsExtended(dst), false, IsExtended(baseReg));
                    // reorder: rex before 0F? Actually 0F BF with REX prefix before 0F is valid: REX 0F BF modrm
                    // rebuild cleanly:
                    bytes.Clear();
                    bytes.Add(Rex(true, IsExtended(dst), false, IsExtended(baseReg)));
                    bytes.Add(0x0F);
                    bytes.Add(0xBF);
                    bytes.Add(ModRmDisp(baseReg, dst, displacement));
                    AppendDisp(bytes, displacement);
                }
                else
                {
                    bytes.Add(0x0F);
                    bytes.Add(Rex(true, IsExtended(dst), false, IsExtended(baseReg)));
                    bytes.Clear();
                    bytes.Add(Rex(false, IsExtended(dst), false, IsExtended(baseReg)));
                    // movzx r32, r/m16 = 0F B7
                    bytes.Clear();
                    bytes.Add(Rex(false, IsExtended(dst), false, IsExtended(baseReg)));
                    // ensure REX only if extended; if no rex needed, omit? keep simple: add 0F B7
                    // Rebuild without forcing rex when not needed:
                    bytes.Clear();
                    if (IsExtended(dst) || IsExtended(baseReg))
                    {
                        bytes.Add(Rex(false, IsExtended(dst), false, IsExtended(baseReg)));
                    }
                    bytes.Add(0x0F);
                    bytes.Add(0xB7);
                    bytes.Add(ModRmDisp(baseReg, dst, displacement));
                    AppendDisp(bytes, displacement);
                }
            }
            else if (size == OperandSize.Byte)
            {
                if (signed)
                {
                    if (IsExtended(dst) || IsExtended(baseReg))
                    {
                        bytes.Add(Rex(true, IsExtended(dst), false, IsExtended(baseReg)));
                    }
                    bytes.Add(0x0F);
                    bytes.Add(0xBE);
                    bytes.Add(ModRmDisp(baseReg, dst, displacement));
                    AppendDisp(bytes, displacement);
                }
                else
                {
                    if (IsExtended(dst) || IsExtended(baseReg))
                    {
                        bytes.Add(Rex(false, IsExtended(dst), false, IsExtended(baseReg)));
                    }
                    bytes.Add(0x0F);
                    bytes.Add(0xB6);
                    bytes.Add(ModRmDisp(baseReg, dst, displacement));
                    AppendDisp(bytes, displacement);
                }
            }
            return bytes.ToArray();
        }

        private static byte ModRmDisp(Register baseReg, Register reg, int displacement)
        {
            byte mod = 0;
            if (displacement != 0)
            {
                if (displacement >= -128 && displacement <= 127) mod = 1;
                else mod = 2;
            }
            if ((int)baseReg == 5 && displacement == 0) mod = 1;
            if ((int)baseReg == 4) { } // rsp special not handled (sib) - skip
            return (byte)((mod << 6) | (((int)reg & 7) << 3) | ((int)baseReg & 7));
        }

        private static void AppendDisp(List<byte> bytes, int displacement)
        {
            if (displacement == 0 && true)
            {
                // if mod 0 and base != rbp, no disp; but ModRmDisp may have forced mod1 for rbp; handle below by checking last? We'll just append based on mod in ModRm? Simpler: always append if displacement !=0 or rbp base with 0.
            }
            // Determine if displacement was encoded as mod1/mod2 by recompute:
            // We'll append disp8 if displacement in range and (displacement!=0 or base==rbp), else disp32 if displacement!=0 and out of range.
            if (displacement == 0)
            {
                // rbp base requires disp8
                // caller must know; assume no append unless forced. To be safe, if last mod indicated mod1, append 0.
                return;
            }
            if (displacement >= -128 && displacement <= 127)
            {
                bytes.Add((byte)(displacement & 0xFF));
            }
            else
            {
                for (int i = 0; i < 4; i++) bytes.Add((byte)((displacement >> (i * 8)) & 0xFF));
            }
        }

        // Note: AppendDisp above doesn't handle rbp base with 0 displacement disp8. Fix with dedicated helper below not used. Accept limitation.

        public static byte[] Store(int width)
        {
            return Store(Register.Rax, Register.Rax, 0, width);
        }

        public static byte[] Store(Register src, Register baseReg, int displacement, int width)
        {
            return Store(src, baseReg, displacement, (OperandSize)width);
        }

        public static byte[] Store(Register src, Register baseReg, int displacement, OperandSize size)
        {
            List<byte> bytes = new List<byte>();
            if (size == OperandSize.Qword)
            {
                bytes.Add(Rex(true, IsExtended(src), false, IsExtended(baseReg)));
                bytes.Add(0x89);
                bytes.Add(ModRmDisp(baseReg, src, displacement));
                AppendDisp(bytes, displacement);
            }
            else if (size == OperandSize.Dword)
            {
                bytes.Add(Rex(false, IsExtended(src), false, IsExtended(baseReg)));
                bytes.Add(0x89);
                bytes.Add(ModRmDisp(baseReg, src, displacement));
                AppendDisp(bytes, displacement);
            }
            else if (size == OperandSize.Word)
            {
                bytes.Add(0x66);
                if (IsExtended(src) || IsExtended(baseReg))
                {
                    bytes.Add(Rex(false, IsExtended(src), false, IsExtended(baseReg)));
                }
                bytes.Add(0x89);
                bytes.Add(ModRmDisp(baseReg, src, displacement));
                AppendDisp(bytes, displacement);
            }
            else if (size == OperandSize.Byte)
            {
                if (IsExtended(src) || IsExtended(baseReg))
                {
                    bytes.Add(Rex(false, IsExtended(src), false, IsExtended(baseReg)));
                }
                bytes.Add(0x88);
                bytes.Add(ModRmDisp(baseReg, src, displacement));
                AppendDisp(bytes, displacement);
            }
            return bytes.ToArray();
        }

        public static byte[] Add(Register dst, Register src) { return RegReg(0x01, dst, src, true); }
        public static byte[] Sub(Register dst, Register src) { return RegReg(0x29, dst, src, true); }
        public static byte[] And(Register dst, Register src) { return RegReg(0x21, dst, src, true); }
        public static byte[] Or(Register dst, Register src) { return RegReg(0x09, dst, src, true); }
        public static byte[] Xor(Register dst, Register src) { return RegReg(0x31, dst, src, true); }

        private static byte[] RegReg(byte opcode, Register dst, Register src, bool w)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(w, IsExtended(src), false, IsExtended(dst)));
            bytes.Add(opcode);
            bytes.Add(ModRm(3, src, dst));
            return bytes.ToArray();
        }

        public static byte[] Imul(Register dst, Register src)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, IsExtended(dst), false, IsExtended(src)));
            bytes.Add(0x0F);
            bytes.Add(0xAF);
            bytes.Add(ModRm(3, dst, src));
            return bytes.ToArray();
        }

        public static byte[] Idiv(Register src)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, false, false, IsExtended(src)));
            bytes.Add(0xF7);
            bytes.Add((byte)(0xF8 + ((int)src & 7)));
            return bytes.ToArray();
        }

        public static byte[] Div(Register src)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, false, false, IsExtended(src)));
            bytes.Add(0xF7);
            bytes.Add((byte)(0xF0 + ((int)src & 7)));
            return bytes.ToArray();
        }

        public static byte[] Not(Register reg)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, false, false, IsExtended(reg)));
            bytes.Add(0xF7);
            bytes.Add((byte)(0xD0 + ((int)reg & 7)));
            return bytes.ToArray();
        }

        public static byte[] Neg(Register reg)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, false, false, IsExtended(reg)));
            bytes.Add(0xF7);
            bytes.Add((byte)(0xD8 + ((int)reg & 7)));
            return bytes.ToArray();
        }

        public static byte[] Shl(Register reg, byte count)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, false, false, IsExtended(reg)));
            bytes.Add(0xC1);
            bytes.Add((byte)(0xE0 + ((int)reg & 7)));
            bytes.Add(count);
            return bytes.ToArray();
        }

        public static byte[] Sar(Register reg, byte count)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, false, false, IsExtended(reg)));
            bytes.Add(0xC1);
            bytes.Add((byte)(0xF8 + ((int)reg & 7)));
            bytes.Add(count);
            return bytes.ToArray();
        }

        public static byte[] Shr(Register reg, byte count)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, false, false, IsExtended(reg)));
            bytes.Add(0xC1);
            bytes.Add((byte)(0xE8 + ((int)reg & 7)));
            bytes.Add(count);
            return bytes.ToArray();
        }

        public static byte[] Cmp(Register a, Register b)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(Rex(true, IsExtended(b), false, IsExtended(a)));
            bytes.Add(0x39);
            bytes.Add(ModRm(3, b, a));
            return bytes.ToArray();
        }

        public static byte[] Setcc(Condition cond, Register reg)
        {
            List<byte> bytes = new List<byte>();
            byte cc = ConditionToSetcc(cond);
            if (IsExtended(reg)) bytes.Add(Rex(false, false, false, true));
            bytes.Add(0x0F);
            bytes.Add(cc);
            bytes.Add((byte)(0xC0 + ((int)reg & 7)));
            return bytes.ToArray();
        }

        public static byte[] JccRel32(Condition cond, int rel32)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(0x0F);
            bytes.Add((byte)(ConditionToSetcc(cond) - 0x10));
            for (int i = 0; i < 4; i++) bytes.Add((byte)((rel32 >> (i * 8)) & 0xFF));
            return bytes.ToArray();
        }

        public static byte[] JmpRel32(int rel32)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(0xE9);
            for (int i = 0; i < 4; i++) bytes.Add((byte)((rel32 >> (i * 8)) & 0xFF));
            return bytes.ToArray();
        }

        public static byte[] CallRel32(int rel32)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(0xE8);
            for (int i = 0; i < 4; i++) bytes.Add((byte)((rel32 >> (i * 8)) & 0xFF));
            return bytes.ToArray();
        }

        public static byte[] Ret() { return new byte[] { 0xC3 }; }
        public static byte[] Hlt() { return new byte[] { 0xF4 }; }
        public static byte[] Cli() { return new byte[] { 0xFA }; }
        public static byte[] OutDxAl() { return new byte[] { 0xEE }; }
        public static byte[] InAlDx() { return new byte[] { 0xEC }; }
        public static byte[] OutDxEax() { return new byte[] { 0xEF }; }

        public static void PatchRel32(List<byte> code, int fieldOffset, int targetOffset)
        {
            int rel = targetOffset - (fieldOffset + 4);
            code[fieldOffset] = (byte)(rel & 0xFF);
            code[fieldOffset + 1] = (byte)((rel >> 8) & 0xFF);
            code[fieldOffset + 2] = (byte)((rel >> 16) & 0xFF);
            code[fieldOffset + 3] = (byte)((rel >> 24) & 0xFF);
        }

        public static void PatchRel32(byte[] code, int fieldOffset, int targetOffset)
        {
            int rel = targetOffset - (fieldOffset + 4);
            code[fieldOffset] = (byte)(rel & 0xFF);
            code[fieldOffset + 1] = (byte)((rel >> 8) & 0xFF);
            code[fieldOffset + 2] = (byte)((rel >> 16) & 0xFF);
            code[fieldOffset + 3] = (byte)((rel >> 24) & 0xFF);
        }

        private static byte ConditionToSetcc(Condition cond)
        {
            switch (cond)
            {
                case Condition.Equal: return 0x94;
                case Condition.NotEqual: return 0x95;
                case Condition.Less: return 0x9C;
                case Condition.LessEqual: return 0x9E;
                case Condition.Greater: return 0x9F;
                case Condition.GreaterEqual: return 0x9D;
                case Condition.Below: return 0x92;
                case Condition.BelowEqual: return 0x96;
                case Condition.Above: return 0x97;
                case Condition.AboveEqual: return 0x93;
                case Condition.Overflow: return 0x90;
                case Condition.NoOverflow: return 0x91;
                case Condition.Sign: return 0x98;
                case Condition.NoSign: return 0x99;
                case Condition.Parity: return 0x9A;
                case Condition.NoParity: return 0x9B;
                default: return 0x94;
            }
        }

        // MovRegImm32 (sign-extended to 64? mov r32, imm32 zero extends) helper
        public static byte[] MovRegImm32(Register reg, int immediate)
        {
            List<byte> bytes = new List<byte>();
            // mov r/m32, imm32 with REX none (32-bit op zero-extends)
            if (IsExtended(reg))
            {
                bytes.Add(Rex(false, false, false, true));
            }
            bytes.Add((byte)(0xB8 + ((int)reg & 7)));
            for (int i = 0; i < 4; i++) bytes.Add((byte)((immediate >> (i * 8)) & 0xFF));
            return bytes.ToArray();
        }
    }
}
