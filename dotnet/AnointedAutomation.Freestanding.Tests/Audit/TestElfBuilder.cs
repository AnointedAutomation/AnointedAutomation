// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Freestanding.Tests.Audit
{
    /// <summary>
    /// Builds minimal ELF64 little-endian images for audit tests.
    /// </summary>
    internal static class TestElfBuilder
    {
        /// <summary>
        /// Builds a minimal ELF64 ET_EXEC image with one PT_LOAD segment and provided sections/symbols.
        /// </summary>
        /// <param name="loadAddress">The load virtual address.</param>
        /// <param name="loadData">The loadable bytes.</param>
        /// <param name="sectionNames">The section names.</param>
        /// <param name="sectionTypes">The section types.</param>
        /// <param name="sectionAddresses">The section addresses.</param>
        /// <param name="sectionOffsets">The section file offsets (placeholders, filled for loadable sections only when 0).</param>
        /// <param name="sectionSizes">The section sizes.</param>
        /// <param name="symbolNames">The symbol names.</param>
        /// <param name="symbolValues">The symbol values.</param>
        /// <param name="symbolSizes">The symbol sizes.</param>
        /// <param name="symbolSectionIndexes">The symbol section indexes.</param>
        /// <returns>The ELF bytes.</returns>
        internal static byte[] Build(
            ulong loadAddress,
            byte[] loadData,
            string[] sectionNames,
            uint[] sectionTypes,
            ulong[] sectionAddresses,
            ulong[] sectionOffsets,
            ulong[] sectionSizes,
            string[] symbolNames,
            ulong[] symbolValues,
            ulong[] symbolSizes,
            ushort[] symbolSectionIndexes)
        {
            if (loadData == null)
            {
                throw new ArgumentNullException(nameof(loadData));
            }

            List<byte> bytes = new List<byte>();
            WriteElfHeader(bytes, loadAddress);
            int loadOffset = AppendLoadSegment(bytes, loadAddress, loadData);

            List<string> allNames = new List<string>() { string.Empty, ".shstrtab", ".strtab", ".symtab" };
            for (int i = 0; i < sectionNames.Length; i++)
            {
                allNames.Add(sectionNames[i]);
            }

            byte[] shstrtab = BuildStringTable(allNames, out Dictionary<string, uint> shNameOffsets);

            List<string> symNames = new List<string>() { string.Empty };
            for (int i = 0; i < symbolNames.Length; i++)
            {
                symNames.Add(symbolNames[i]);
            }

            byte[] strtab = BuildStringTable(symNames, out Dictionary<string, uint> symNameOffsets);

            int symOffset = bytes.Count;
            AppendSym(bytes, 0, 0, 0, 0, 0);
            for (int i = 0; i < symbolNames.Length; i++)
            {
                uint nameOff = symNameOffsets[symbolNames[i]];
                AppendSym(bytes, nameOff, 0, symbolSectionIndexes[i], symbolValues[i], symbolSizes[i]);
            }

            int symSize = bytes.Count - symOffset;

            int strtabOffset = bytes.Count;
            for (int i = 0; i < strtab.Length; i++)
            {
                bytes.Add(strtab[i]);
            }

            int shstrtabOffset = bytes.Count;
            for (int i = 0; i < shstrtab.Length; i++)
            {
                bytes.Add(shstrtab[i]);
            }

            int shoff = AppendSectionHeaders(
                bytes,
                shNameOffsets,
                shstrtab,
                strtab,
                sectionNames,
                sectionTypes,
                sectionAddresses,
                sectionOffsets,
                sectionSizes,
                loadOffset,
                symOffset,
                symSize,
                strtabOffset,
                shstrtabOffset);

            ushort shnum = (ushort)(4 + sectionNames.Length);
            WriteUInt64(bytes, 40, (ulong)shoff);
            WriteUInt16(bytes, 60, shnum);
            WriteUInt16(bytes, 62, 1); // shstrndx
            return bytes.ToArray();
        }

        /// <summary>
        /// Builds a minimal loadable ELF with one .text section and symbols.
        /// </summary>
        internal static byte[] BuildSimple(byte[] loadData, string[] symbolNames, ulong[] symbolValues, ulong[] symbolSizes)
        {
            ushort[] indexes = new ushort[symbolNames.Length];
            for (int i = 0; i < indexes.Length; i++)
            {
                indexes[i] = 4;
            }

            return Build(
                0x1000,
                loadData,
                new string[] { ".text" },
                new uint[] { 1 },
                new ulong[] { 0x1000 },
                new ulong[] { 0 },
                new ulong[] { (ulong)loadData.Length },
                symbolNames,
                symbolValues,
                symbolSizes,
                indexes);
        }

        private static int AppendLoadSegment(List<byte> bytes, ulong loadAddress, byte[] loadData)
        {
            int phStart = bytes.Count;
            for (int i = 0; i < 56; i++)
            {
                bytes.Add(0);
            }

            int loadOffset = bytes.Count;
            for (int i = 0; i < loadData.Length; i++)
            {
                bytes.Add(loadData[i]);
            }

            WriteUInt32(bytes, phStart, 1); // PT_LOAD
            WriteUInt32(bytes, phStart + 4, 5); // PF_R|PF_X
            WriteUInt64(bytes, phStart + 8, (ulong)loadOffset);
            WriteUInt64(bytes, phStart + 16, loadAddress);
            WriteUInt64(bytes, phStart + 24, loadAddress);
            WriteUInt64(bytes, phStart + 32, (ulong)loadData.Length);
            WriteUInt64(bytes, phStart + 40, (ulong)loadData.Length);
            WriteUInt64(bytes, phStart + 48, 0x1000);

            return loadOffset;
        }

        private static void AppendSection(List<byte> bytes, uint name, uint type, ulong flags, ulong addr, ulong offset, ulong size, uint link, uint info, ulong addralign, ulong entsize)
        {
            WriteUInt32Append(bytes, name);
            WriteUInt32Append(bytes, type);
            WriteUInt64Append(bytes, flags);
            WriteUInt64Append(bytes, addr);
            WriteUInt64Append(bytes, offset);
            WriteUInt64Append(bytes, size);
            WriteUInt32Append(bytes, link);
            WriteUInt32Append(bytes, info);
            WriteUInt64Append(bytes, addralign);
            WriteUInt64Append(bytes, entsize);
        }

        private static int AppendSectionHeaders(
            List<byte> bytes,
            Dictionary<string, uint> shNameOffsets,
            byte[] shstrtab,
            byte[] strtab,
            string[] sectionNames,
            uint[] sectionTypes,
            ulong[] sectionAddresses,
            ulong[] sectionOffsets,
            ulong[] sectionSizes,
            int loadOffset,
            int symOffset,
            int symSize,
            int strtabOffset,
            int shstrtabOffset)
        {
            int shoff = bytes.Count;
            // null
            AppendSection(bytes, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            // .shstrtab index 1
            AppendSection(bytes, shNameOffsets[".shstrtab"], 3, 0, 0, (ulong)shstrtabOffset, (ulong)shstrtab.Length, 0, 0, 1, 0);
            // .strtab index 2
            AppendSection(bytes, shNameOffsets[".strtab"], 3, 0, 0, (ulong)strtabOffset, (ulong)strtab.Length, 0, 0, 1, 0);
            // .symtab index 3, link to strtab (2)
            AppendSection(bytes, shNameOffsets[".symtab"], 2, 0, 0, (ulong)symOffset, (ulong)symSize, 2, 0, 8, 24);

            for (int i = 0; i < sectionNames.Length; i++)
            {
                uint nameOff = shNameOffsets[sectionNames[i]];
                ulong offset = sectionOffsets[i];
                if (offset == 0 && sectionSizes[i] > 0 && sectionTypes[i] == 1)
                {
                    offset = (ulong)loadOffset;
                }

                AppendSection(bytes, nameOff, sectionTypes[i], 0, sectionAddresses[i], offset, sectionSizes[i], 0, 0, 1, 0);
            }

            return shoff;
        }

        private static void AppendSym(List<byte> bytes, uint name, byte info, ushort shndx, ulong value, ulong size)
        {
            WriteUInt32Append(bytes, name);
            bytes.Add(info);
            bytes.Add(0);
            WriteUInt16Append(bytes, shndx);
            WriteUInt64Append(bytes, value);
            WriteUInt64Append(bytes, size);
        }

        private static byte[] BuildStringTable(List<string> names, out Dictionary<string, uint> offsets)
        {
            Dictionary<string, uint> map = new Dictionary<string, uint>(StringComparer.Ordinal);
            List<byte> bytes = new List<byte>();
            for (int i = 0; i < names.Count; i++)
            {
                string name = names[i];
                if (map.ContainsKey(name))
                {
                    continue;
                }

                map[name] = (uint)bytes.Count;
                byte[] nameBytes = Encoding.ASCII.GetBytes(name);
                for (int j = 0; j < nameBytes.Length; j++)
                {
                    bytes.Add(nameBytes[j]);
                }

                bytes.Add(0);
            }

            offsets = map;
            return bytes.ToArray();
        }

        private static void WriteElfHeader(List<byte> bytes, ulong loadAddress)
        {
            for (int i = 0; i < 64; i++)
            {
                bytes.Add(0);
            }

            // ELF header
            bytes[0] = 0x7F;
            bytes[1] = (byte)'E';
            bytes[2] = (byte)'L';
            bytes[3] = (byte)'F';
            bytes[4] = 2;
            bytes[5] = 1;
            bytes[6] = 1;
            WriteUInt16(bytes, 16, 2); // ET_EXEC
            WriteUInt16(bytes, 18, 0x3E);
            WriteUInt32(bytes, 20, 1);
            WriteUInt64(bytes, 24, loadAddress);
            WriteUInt64(bytes, 32, 64); // phoff
            WriteUInt16(bytes, 52, 64); // ehsize
            WriteUInt16(bytes, 54, 56); // phentsize
            WriteUInt16(bytes, 56, 1); // phnum
            WriteUInt16(bytes, 58, 64); // shentsize
        }

        private static void WriteUInt16(List<byte> bytes, int offset, ushort value)
        {
            bytes[offset] = (byte)(value & 0xFF);
            bytes[offset + 1] = (byte)((value >> 8) & 0xFF);
        }

        private static void WriteUInt16Append(List<byte> bytes, ushort value)
        {
            bytes.Add((byte)(value & 0xFF));
            bytes.Add((byte)((value >> 8) & 0xFF));
        }

        private static void WriteUInt32(List<byte> bytes, int offset, uint value)
        {
            bytes[offset] = (byte)(value & 0xFF);
            bytes[offset + 1] = (byte)((value >> 8) & 0xFF);
            bytes[offset + 2] = (byte)((value >> 16) & 0xFF);
            bytes[offset + 3] = (byte)((value >> 24) & 0xFF);
        }

        private static void WriteUInt32Append(List<byte> bytes, uint value)
        {
            bytes.Add((byte)(value & 0xFF));
            bytes.Add((byte)((value >> 8) & 0xFF));
            bytes.Add((byte)((value >> 16) & 0xFF));
            bytes.Add((byte)((value >> 24) & 0xFF));
        }

        private static void WriteUInt64(List<byte> bytes, int offset, ulong value)
        {
            for (int i = 0; i < 8; i++)
            {
                bytes[offset + i] = (byte)((value >> (8 * i)) & 0xFF);
            }
        }

        private static void WriteUInt64Append(List<byte> bytes, ulong value)
        {
            for (int i = 0; i < 8; i++)
            {
                bytes.Add((byte)((value >> (8 * i)) & 0xFF));
            }
        }
    }
}