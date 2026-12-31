// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Freestanding.Tests.Linking
{
    /// <summary>
    /// Writes small ELF64 relocatable objects for linker tests.
    /// </summary>
    internal static class ElfObjectWriter
    {
        public static byte[] CreateObject(string sectionName, byte[] sectionData, string[] globalSymbols, ulong[] symbolValues, ushort[] symbolSections, uint[] relocationOffsets, uint[] relocationSymbolIndexes, uint[] relocationTypes, long[] relocationAddends)
        {
            List<byte> bytes = new List<byte>();
            // ELF header
            bytes.AddRange(new byte[] { 0x7F, (byte)'E', (byte)'L', (byte)'F', 2, 1, 1, 0 });
            while (bytes.Count < 16) bytes.Add(0);
            AppendU16(bytes, 1); // ET_REL
            AppendU16(bytes, 62); // EM_X86_64
            AppendU32(bytes, 1);
            AppendU64(bytes, 0);
            AppendU64(bytes, 0); // phoff
            AppendU64(bytes, 0); // shoff later
            AppendU32(bytes, 0);
            AppendU16(bytes, 64);
            AppendU16(bytes, 0);
            AppendU16(bytes, 0);
            AppendU16(bytes, 64);
            AppendU16(bytes, 0); // shnum later
            AppendU16(bytes, 0); // shstrndx later

            // section .text
            int textOffset = bytes.Count;
            bytes.AddRange(sectionData);

            // .symtab
            int symOffset = Align(bytes, 8);
            // null symbol
            AppendSymbol(bytes, 0, 0, 0, 0, 0);
            // section symbol for .text
            AppendSymbol(bytes, 0, 3, 1, 0, 0);
            for (int i = 0; i < globalSymbols.Length; i++)
            {
                uint nameOffset = 1; // placeholder, fixed below
                AppendSymbol(bytes, nameOffset, 0x10, symbolSections[i], symbolValues[i], 0);
            }
            int symSize = bytes.Count - symOffset;

            // .strtab
            int strOffset = bytes.Count;
            List<byte> strtab = new List<byte>();
            strtab.Add(0);
            List<uint> nameOffsets = new List<uint>();
            for (int i = 0; i < globalSymbols.Length; i++)
            {
                nameOffsets.Add((uint)strtab.Count);
                strtab.AddRange(Encoding.ASCII.GetBytes(globalSymbols[i]));
                strtab.Add(0);
            }
            bytes.AddRange(strtab);
            int strSize = strtab.Count;
            // patch symbol name offsets
            for (int i = 0; i < globalSymbols.Length; i++)
            {
                int entryOffset = symOffset + ((2 + i) * 24);
                PatchU32(bytes, entryOffset, nameOffsets[i]);
            }

            // .rela.text
            int relaOffset = Align(bytes, 8);
            for (int i = 0; i < relocationOffsets.Length; i++)
            {
                AppendU64(bytes, relocationOffsets[i]);
                ulong info = ((ulong)relocationSymbolIndexes[i] << 32) | relocationTypes[i];
                AppendU64(bytes, info);
                AppendI64(bytes, relocationAddends[i]);
            }
            int relaSize = bytes.Count - relaOffset;

            // .shstrtab
            int shstrOffset = bytes.Count;
            List<byte> shstr = new List<byte>();
            shstr.Add(0);
            uint textName = (uint)shstr.Count; AddStr(shstr, ".text");
            uint symName = (uint)shstr.Count; AddStr(shstr, ".symtab");
            uint strName = (uint)shstr.Count; AddStr(shstr, ".strtab");
            uint relaName = (uint)shstr.Count; AddStr(shstr, ".rela.text");
            uint shstrName = (uint)shstr.Count; AddStr(shstr, ".shstrtab");
            bytes.AddRange(shstr);
            int shstrSize = shstr.Count;

            int shoff = Align(bytes, 8);
            // null
            AppendSection(bytes, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            // .text
            AppendSection(bytes, textName, 1, 6, 0, (ulong)textOffset, (ulong)sectionData.Length, 0, 0, 16, 0);
            // .symtab
            AppendSection(bytes, symName, 2, 0, 0, (ulong)symOffset, (ulong)symSize, 3, 1, 8, 24);
            // .strtab
            AppendSection(bytes, strName, 3, 0, 0, (ulong)strOffset, (ulong)strSize, 0, 0, 1, 0);
            // .rela.text
            AppendSection(bytes, relaName, 4, 0, 0, (ulong)relaOffset, (ulong)relaSize, 2, 1, 8, 24);
            // .shstrtab
            AppendSection(bytes, shstrName, 3, 0, 0, (ulong)shstrOffset, (ulong)shstrSize, 0, 0, 1, 0);

            PatchU64(bytes, 40, (ulong)shoff);
            PatchU16(bytes, 60, 6);
            PatchU16(bytes, 62, 5);
            return bytes.ToArray();
        }

        private static void AddStr(List<byte> bytes, string value)
        {
            bytes.AddRange(Encoding.ASCII.GetBytes(value));
            bytes.Add(0);
        }

        private static int Align(List<byte> bytes, int align)
        {
            while ((bytes.Count % align) != 0) bytes.Add(0);
            return bytes.Count;
        }

        private static void AppendSection(List<byte> bytes, uint name, uint type, ulong flags, ulong addr, ulong offset, ulong size, uint link, uint info, ulong addralign, ulong entsize)
        {
            AppendU32(bytes, name); AppendU32(bytes, type); AppendU64(bytes, flags); AppendU64(bytes, addr); AppendU64(bytes, offset); AppendU64(bytes, size); AppendU32(bytes, link); AppendU32(bytes, info); AppendU64(bytes, addralign); AppendU64(bytes, entsize);
        }

        private static void AppendSymbol(List<byte> bytes, uint name, byte info, ushort shndx, ulong value, ulong size)
        {
            AppendU32(bytes, name);
            bytes.Add(info);
            bytes.Add(0);
            AppendU16(bytes, shndx);
            AppendU64(bytes, value);
            AppendU64(bytes, size);
        }

        private static void AppendU16(List<byte> bytes, ushort value) { bytes.Add((byte)(value & 0xFF)); bytes.Add((byte)((value >> 8) & 0xFF)); }
        private static void AppendU32(List<byte> bytes, uint value) { bytes.Add((byte)(value & 0xFF)); bytes.Add((byte)((value >> 8) & 0xFF)); bytes.Add((byte)((value >> 16) & 0xFF)); bytes.Add((byte)((value >> 24) & 0xFF)); }
        private static void AppendU64(List<byte> bytes, ulong value) { for (int i = 0; i < 8; i++) bytes.Add((byte)((value >> (i * 8)) & 0xFF)); }
        private static void AppendI64(List<byte> bytes, long value) { AppendU64(bytes, unchecked((ulong)value)); }
        private static void PatchU16(List<byte> bytes, int offset, ushort value) { bytes[offset] = (byte)(value & 0xFF); bytes[offset + 1] = (byte)((value >> 8) & 0xFF); }
        private static void PatchU32(List<byte> bytes, int offset, uint value) { bytes[offset] = (byte)(value & 0xFF); bytes[offset + 1] = (byte)((value >> 8) & 0xFF); bytes[offset + 2] = (byte)((value >> 16) & 0xFF); bytes[offset + 3] = (byte)((value >> 24) & 0xFF); }
        private static void PatchU64(List<byte> bytes, int offset, ulong value) { for (int i = 0; i < 8; i++) bytes[offset + i] = (byte)((value >> (i * 8)) & 0xFF); }
    }
}
