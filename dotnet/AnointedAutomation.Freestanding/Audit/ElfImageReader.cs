// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// Reads the ELF structures needed by the freestanding image auditor.
    /// </summary>
    public static class ElfImageReader
    {
        private const uint PtDynamic = 2;
        private const uint PtInterp = 3;
        private const uint PtLoad = 1;
        private const uint ShtDynamic = 6;
        private const uint ShtDynsym = 11;
        private const uint ShtRel = 9;
        private const uint ShtRela = 4;
        private const uint ShtSymtab = 2;

        /// <summary>ELF PT_DYNAMIC segment type.</summary>
        public static uint ProgramTypeDynamic
        {
            get { return PtDynamic; }
        }

        /// <summary>ELF PT_INTERP segment type.</summary>
        public static uint ProgramTypeInterp
        {
            get { return PtInterp; }
        }

        /// <summary>ELF PT_LOAD segment type.</summary>
        public static uint ProgramTypeLoad
        {
            get { return PtLoad; }
        }

        /// <summary>ELF SHT_DYNAMIC section type.</summary>
        public static uint SectionTypeDynamic
        {
            get { return ShtDynamic; }
        }

        /// <summary>ELF SHT_DYNSYM section type.</summary>
        public static uint SectionTypeDynsym
        {
            get { return ShtDynsym; }
        }

        /// <summary>ELF SHT_REL section type.</summary>
        public static uint SectionTypeRel
        {
            get { return ShtRel; }
        }

        /// <summary>ELF SHT_RELA section type.</summary>
        public static uint SectionTypeRela
        {
            get { return ShtRela; }
        }

        /// <summary>
        /// Reads an ELF image from disk.
        /// </summary>
        /// <param name="elfPath">The ELF path.</param>
        /// <returns>The parsed image.</returns>
        /// <exception cref="ArgumentNullException">Thrown when elfPath is null.</exception>
        /// <exception cref="ArgumentException">Thrown when elfPath is empty or the ELF is malformed.</exception>
        public static ElfImage Read(string elfPath)
        {
            if (elfPath == null)
            {
                throw new ArgumentNullException(nameof(elfPath));
            }

            if (string.Equals(elfPath, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The ELF path must not be empty.", nameof(elfPath));
            }

            byte[] bytes = File.ReadAllBytes(elfPath);
            return Read(bytes);
        }

        /// <summary>
        /// Reads an ELF image from bytes.
        /// </summary>
        /// <param name="bytes">The ELF bytes.</param>
        /// <returns>The parsed image.</returns>
        /// <exception cref="ArgumentNullException">Thrown when bytes is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the ELF is malformed.</exception>
        public static ElfImage Read(byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            ValidateHeader(bytes);
            ushort type = ReadUInt16(bytes, 16);
            if (type != 2 && type != 3)
            {
                throw new ArgumentException("The ELF type is not supported: " + type.ToString(CultureInfo.InvariantCulture) + ".", nameof(bytes));
            }

            ulong entry = ReadUInt64(bytes, 24);
            ulong phOff = ReadUInt64(bytes, 32);
            ulong shOff = ReadUInt64(bytes, 40);
            ushort phEntSize = ReadUInt16(bytes, 54);
            ushort phNum = ReadUInt16(bytes, 56);
            ushort shEntSize = ReadUInt16(bytes, 58);
            ushort shNum = ReadUInt16(bytes, 60);
            ushort shStrNdx = ReadUInt16(bytes, 62);

            IReadOnlyList<ElfProgramHeader> programHeaders = ReadProgramHeaders(bytes, phOff, phEntSize, phNum);
            IReadOnlyList<ElfSection> sections = ReadSections(bytes, shOff, shEntSize, shNum, shStrNdx);
            IReadOnlyList<ElfSymbol> symbols = ReadSymbols(bytes, sections);
            return new ElfImage(bytes, entry, programHeaders, sections, symbols);
        }

        private static byte[] ReadBytes(byte[] bytes, ulong offset, ulong size)
        {
            if (size == 0)
            {
                return Array.Empty<byte>();
            }

            byte[] result = new byte[size];
            Buffer.BlockCopy(bytes, checked((int)offset), result, 0, checked((int)size));
            return result;
        }

        private static IReadOnlyList<ElfProgramHeader> ReadProgramHeaders(byte[] bytes, ulong phOff, ushort phEntSize, ushort phNum)
        {
            List<ElfProgramHeader> headers = new List<ElfProgramHeader>(phNum);
            for (int i = 0; i < phNum; i++)
            {
                ulong offset = phOff + ((ulong)i * phEntSize);
                uint type = ReadUInt32(bytes, checked((int)offset));
                uint flags = ReadUInt32(bytes, checked((int)offset + 4));
                ulong segOffset = ReadUInt64(bytes, checked((int)offset + 8));
                ulong vaddr = ReadUInt64(bytes, checked((int)offset + 16));
                ulong filesz = ReadUInt64(bytes, checked((int)offset + 32));
                ulong memsz = ReadUInt64(bytes, checked((int)offset + 40));
                headers.Add(new ElfProgramHeader(type, flags, segOffset, vaddr, filesz, memsz));
            }

            return headers;
        }

        private static byte[] ReadSectionNameTable(byte[] bytes, ulong shOff, ushort shEntSize, ushort shNum, ushort shStrNdx)
        {
            if (shStrNdx >= shNum)
            {
                return Array.Empty<byte>();
            }

            ulong offset = shOff + ((ulong)shStrNdx * shEntSize);
            ulong secOffset = ReadUInt64(bytes, checked((int)offset + 24));
            ulong size = ReadUInt64(bytes, checked((int)offset + 32));
            return ReadBytes(bytes, secOffset, size);
        }

        private static IReadOnlyList<ElfSection> ReadSections(byte[] bytes, ulong shOff, ushort shEntSize, ushort shNum, ushort shStrNdx)
        {
            List<ElfSection> sections = new List<ElfSection>(shNum);
            byte[] nameTable = ReadSectionNameTable(bytes, shOff, shEntSize, shNum, shStrNdx);
            for (int i = 0; i < shNum; i++)
            {
                ulong offset = shOff + ((ulong)i * shEntSize);
                uint nameOffset = ReadUInt32(bytes, checked((int)offset));
                uint type = ReadUInt32(bytes, checked((int)offset + 4));
                ulong flags = ReadUInt64(bytes, checked((int)offset + 8));
                ulong addr = ReadUInt64(bytes, checked((int)offset + 16));
                ulong secOffset = ReadUInt64(bytes, checked((int)offset + 24));
                ulong size = ReadUInt64(bytes, checked((int)offset + 32));
                string name = ReadString(nameTable, nameOffset);
                sections.Add(new ElfSection(name, type, addr, secOffset, size, flags));
            }

            return sections;
        }

        private static string ReadString(byte[] table, uint offset)
        {
            if (offset >= (uint)table.Length)
            {
                return string.Empty;
            }

            int start = (int)offset;
            int end = start;
            while (end < table.Length && table[end] != 0)
            {
                end = end + 1;
            }

            return Encoding.ASCII.GetString(table, start, end - start);
        }

        private static IReadOnlyList<ElfSymbol> ReadSymbols(byte[] bytes, IReadOnlyList<ElfSection> sections)
        {
            ElfSection? symtab = null;
            ElfSection? strtab = null;
            for (int i = 0; i < sections.Count; i++)
            {
                ElfSection section = sections[i];
                if (section.Type == ShtSymtab && string.Equals(section.Name, ".symtab", StringComparison.Ordinal))
                {
                    symtab = section;
                }

                if (string.Equals(section.Name, ".strtab", StringComparison.Ordinal))
                {
                    strtab = section;
                }
            }

            List<ElfSymbol> symbols = new List<ElfSymbol>();
            if (symtab == null || strtab == null)
            {
                return symbols;
            }

            byte[] stringTable = ReadBytes(bytes, strtab.Offset, strtab.Size);
            int entrySize = 24;
            int count = (int)(symtab.Size / (ulong)entrySize);
            for (int i = 0; i < count; i++)
            {
                int offset = checked((int)symtab.Offset + (i * entrySize));
                uint nameOffset = ReadUInt32(bytes, offset);
                byte info = bytes[offset + 4];
                ushort shndx = ReadUInt16(bytes, offset + 6);
                ulong value = ReadUInt64(bytes, offset + 8);
                ulong size = ReadUInt64(bytes, offset + 16);
                byte binding = (byte)(info >> 4);
                byte type = (byte)(info & 0xF);
                string name = ReadString(stringTable, nameOffset);
                symbols.Add(new ElfSymbol(name, value, size, shndx, binding, type));
            }

            return symbols;
        }

        private static ushort ReadUInt16(byte[] bytes, int offset)
        {
            return (ushort)(bytes[offset] | (bytes[offset + 1] << 8));
        }

        private static uint ReadUInt32(byte[] bytes, int offset)
        {
            return (uint)(bytes[offset]
                | (bytes[offset + 1] << 8)
                | (bytes[offset + 2] << 16)
                | (bytes[offset + 3] << 24));
        }

        private static ulong ReadUInt64(byte[] bytes, int offset)
        {
            ulong value = 0;
            for (int i = 0; i < 8; i++)
            {
                value = value | ((ulong)bytes[offset + i] << (8 * i));
            }

            return value;
        }

        private static void ValidateHeader(byte[] bytes)
        {
            if (bytes.Length < 64)
            {
                throw new ArgumentException("The ELF header is too small.", nameof(bytes));
            }

            if (bytes[0] != 0x7F || bytes[1] != (byte)'E' || bytes[2] != (byte)'L' || bytes[3] != (byte)'F')
            {
                throw new ArgumentException("The ELF magic is missing.", nameof(bytes));
            }

            if (bytes[4] != 2)
            {
                throw new ArgumentException("Only ELF64 is supported.", nameof(bytes));
            }

            if (bytes[5] != 1)
            {
                throw new ArgumentException("Only little-endian ELF is supported.", nameof(bytes));
            }
        }
    }
}
