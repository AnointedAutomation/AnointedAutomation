// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// Writes an ELF64 ET_EXEC image.
    /// </summary>
    internal static class ElfImageWriter
    {
        public static void Write(string path, ulong imageBase, ulong entryAddress, List<SectionLayout> sections, List<LinkSymbol> symbols)
        {
            if (path == null)
            {
                throw new ArgumentNullException("path");
            }

            List<SectionLayout> loadSections = new List<SectionLayout>();
            for (int i = 0; i < sections.Count; i++)
            {
                if (sections[i].Size > 0 || string.Equals(sections[i].Name, ".text", StringComparison.Ordinal))
                {
                    loadSections.Add(sections[i]);
                }
            }

            // Build section headers: null, .boot/.text/.rodata/.data/.bss (present), .symtab, .strtab, .shstrtab
            List<SectionLayout> fileSections = new List<SectionLayout>();
            for (int i = 0; i < sections.Count; i++)
            {
                if (sections[i].Size > 0 || string.Equals(sections[i].Name, ".bss", StringComparison.Ordinal))
                {
                    fileSections.Add(sections[i]);
                }
            }

            byte[] shstrtab = BuildShStrTab(fileSections);
            byte[] strtab;
            byte[] symtab = BuildSymTab(symbols, fileSections, out strtab);

            int ehSize = 64;
            int phSize = 56;
            int phCount = 0;
            for (int i = 0; i < sections.Count; i++)
            {
                if (sections[i].Size > 0 && !string.Equals(sections[i].Name, ".bss", StringComparison.Ordinal))
                {
                    phCount++;
                }
            }

            int fileOffset = ehSize + (phCount * phSize);
            // place section data
            for (int i = 0; i < sections.Count; i++)
            {
                SectionLayout section = sections[i];
                if (section.Size == 0 || string.Equals(section.Name, ".bss", StringComparison.Ordinal))
                {
                    section.FileOffset = 0;
                    continue;
                }

                fileOffset = Align(fileOffset, 16);
                section.FileOffset = (ulong)fileOffset;
                fileOffset += section.Size;
            }

            fileOffset = Align(fileOffset, 8);
            int symtabOffset = fileOffset;
            fileOffset += symtab.Length;
            int strtabOffset = fileOffset;
            fileOffset += strtab.Length;
            int shstrtabOffset = fileOffset;
            fileOffset += shstrtab.Length;

            int shOffset = Align(fileOffset, 8);
            int sectionHeaderCount = 1 + fileSections.Count + 3; // null + file sections + symtab + strtab + shstrtab
            using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                // ELF header
                writer.Write((byte)0x7F);
                writer.Write((byte)'E');
                writer.Write((byte)'L');
                writer.Write((byte)'F');
                writer.Write((byte)2); // 64-bit
                writer.Write((byte)1); // little endian
                writer.Write((byte)1); // version
                writer.Write((byte)0); // OSABI
                WriteBytes(writer, new byte[8]);
                WriteU16(writer, 2); // ET_EXEC
                WriteU16(writer, 62); // EM_X86_64
                WriteU32(writer, 1); // version
                WriteU64(writer, entryAddress); // entry
                WriteU64(writer, 64); // phoff
                WriteU64(writer, (ulong)shOffset); // shoff
                WriteU32(writer, 0); // flags
                WriteU16(writer, 64); // ehsize
                WriteU16(writer, 56); // phentsize
                WriteU16(writer, (ushort)phCount); // phnum
                WriteU16(writer, 64); // shentsize
                WriteU16(writer, (ushort)sectionHeaderCount); // shnum
                WriteU16(writer, (ushort)(1 + fileSections.Count + 2)); // shstrndx (last)

                // Program headers
                for (int i = 0; i < sections.Count; i++)
                {
                    SectionLayout section = sections[i];
                    if (section.Size == 0 || string.Equals(section.Name, ".bss", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    uint flags = 5; // PF_R|PF_X
                    if (string.Equals(section.Name, ".data", StringComparison.Ordinal))
                    {
                        flags = 6; // PF_R|PF_W
                    }
                    else if (string.Equals(section.Name, ".rodata", StringComparison.Ordinal))
                    {
                        flags = 4; // PF_R
                    }

                    WriteU32(writer, 1); // PT_LOAD
                    WriteU32(writer, flags);
                    WriteU64(writer, section.FileOffset);
                    WriteU64(writer, section.VirtualAddress);
                    WriteU64(writer, section.VirtualAddress);
                    WriteU64(writer, (ulong)section.Size);
                    WriteU64(writer, (ulong)section.Size);
                    WriteU64(writer, 0x1000);
                }

                // Section data
                int current = ehSize + (phCount * phSize);
                for (int i = 0; i < sections.Count; i++)
                {
                    SectionLayout section = sections[i];
                    if (section.Size == 0 || string.Equals(section.Name, ".bss", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    PadTo(writer, ref current, (int)section.FileOffset);
                    writer.Write(section.Bytes.ToArray());
                    current += section.Size;
                }

                PadTo(writer, ref current, symtabOffset);
                writer.Write(symtab);
                current += symtab.Length;
                PadTo(writer, ref current, strtabOffset);
                writer.Write(strtab);
                current += strtab.Length;
                PadTo(writer, ref current, shstrtabOffset);
                writer.Write(shstrtab);
                current += shstrtab.Length;
                PadTo(writer, ref current, shOffset);

                // section headers
                // null
                WriteSectionHeader(writer, new SectionHeaderValues(0, 0, 0, 0, 0, 0, 0, 0, 0, 0));

                Dictionary<string, ushort> sectionIndexByName = new Dictionary<string, ushort>(StringComparer.Ordinal);
                ushort shIndex = 1;
                for (int i = 0; i < fileSections.Count; i++)
                {
                    SectionLayout section = fileSections[i];
                    sectionIndexByName[section.Name] = shIndex;
                    uint type = string.Equals(section.Name, ".bss", StringComparison.Ordinal) ? 8u : 1u;
                    ulong flags = 2; // SHF_ALLOC
                    if (string.Equals(section.Name, ".text", StringComparison.Ordinal) || string.Equals(section.Name, ".boot", StringComparison.Ordinal))
                    {
                        flags = 6; // ALLOC|EXEC
                    }
                    else if (string.Equals(section.Name, ".data", StringComparison.Ordinal))
                    {
                        flags = 3; // ALLOC|WRITE
                    }

                    uint nameOffset = GetShStrOffset(shstrtab, section.Name);
                    WriteSectionHeader(writer, new SectionHeaderValues(nameOffset, type, flags, section.VirtualAddress, section.FileOffset, (ulong)section.Size, 0, 0, 16, 0));
                    shIndex++;
                }

                // symtab
                uint symtabName = GetShStrOffset(shstrtab, ".symtab");
                WriteSectionHeader(writer, new SectionHeaderValues(symtabName, 2, 0, 0, (ulong)symtabOffset, (ulong)symtab.Length, (uint)(shIndex + 1), 1, 8, 24));
                // strtab
                uint strtabName = GetShStrOffset(shstrtab, ".strtab");
                WriteSectionHeader(writer, new SectionHeaderValues(strtabName, 3, 0, 0, (ulong)strtabOffset, (ulong)strtab.Length, 0, 0, 1, 0));
                // shstrtab
                uint shstrtabName = GetShStrOffset(shstrtab, ".shstrtab");
                WriteSectionHeader(writer, new SectionHeaderValues(shstrtabName, 3, 0, 0, (ulong)shstrtabOffset, (ulong)shstrtab.Length, 0, 0, 1, 0));
            }
        }

        private static byte[] BuildSymTab(List<LinkSymbol> symbols, List<SectionLayout> fileSections, out byte[] strtab)
        {
            Dictionary<string, ushort> sectionIndexByName = new Dictionary<string, ushort>(StringComparer.Ordinal);
            ushort idx = 1;
            for (int i = 0; i < fileSections.Count; i++)
            {
                sectionIndexByName[fileSections[i].Name] = idx;
                idx++;
            }

            List<byte> str = new List<byte>();
            str.Add(0);
            List<byte> sym = new List<byte>();
            // null symbol
            AppendSym(sym, 0, 0, 0, 0, 0, 0);

            for (int i = 0; i < symbols.Count; i++)
            {
                LinkSymbol symbol = symbols[i];
                uint nameOff = (uint)str.Count;
                byte[] nameBytes = Encoding.ASCII.GetBytes(symbol.Name);
                str.AddRange(nameBytes);
                str.Add(0);
                ushort shndx;
                if (!sectionIndexByName.TryGetValue(symbol.Section, out shndx))
                {
                    shndx = 0;
                }

                AppendSym(sym, nameOff, 0x12, 0, shndx, symbol.Address, symbol.Size);
            }

            strtab = str.ToArray();
            return sym.ToArray();
        }

        private static void AppendSym(List<byte> sym, uint name, byte info, byte other, ushort shndx, ulong value, ulong size)
        {
            AppendU32(sym, name);
            sym.Add(info);
            sym.Add(other);
            AppendU16(sym, shndx);
            AppendU64(sym, value);
            AppendU64(sym, size);
        }

        private static byte[] BuildShStrTab(List<SectionLayout> sections)
        {
            List<byte> bytes = new List<byte>();
            bytes.Add(0);
            AddString(bytes, ".symtab");
            AddString(bytes, ".strtab");
            AddString(bytes, ".shstrtab");
            for (int i = 0; i < sections.Count; i++)
            {
                AddString(bytes, sections[i].Name);
            }

            return bytes.ToArray();
        }

        private static void AddString(List<byte> bytes, string value)
        {
            byte[] raw = Encoding.ASCII.GetBytes(value);
            bytes.AddRange(raw);
            bytes.Add(0);
        }

        private static uint GetShStrOffset(byte[] tab, string name)
        {
            byte[] needle = Encoding.ASCII.GetBytes(name);
            for (int i = 0; i <= tab.Length - needle.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (tab[i + j] != needle[j])
                    {
                        match = false;
                        break;
                    }
                }

                if (match && i + needle.Length < tab.Length && tab[i + needle.Length] == 0)
                {
                    return (uint)i;
                }
            }

            return 0;
        }

        private static void WriteSectionHeader(BinaryWriter writer, SectionHeaderValues values)
        {
            WriteU32(writer, values.Name);
            WriteU32(writer, values.Type);
            WriteU64(writer, values.Flags);
            WriteU64(writer, values.Addr);
            WriteU64(writer, values.Offset);
            WriteU64(writer, values.Size);
            WriteU32(writer, values.Link);
            WriteU32(writer, values.Info);
            WriteU64(writer, values.Addralign);
            WriteU64(writer, values.Entsize);
        }

        private sealed class SectionHeaderValues
        {
            public SectionHeaderValues(uint name, uint type, ulong flags, ulong addr, ulong offset, ulong size, uint link, uint info, ulong addralign, ulong entsize)
            {
                this.Name = name;
                this.Type = type;
                this.Flags = flags;
                this.Addr = addr;
                this.Offset = offset;
                this.Size = size;
                this.Link = link;
                this.Info = info;
                this.Addralign = addralign;
                this.Entsize = entsize;
            }

            public uint Name { get; }
            public uint Type { get; }
            public ulong Flags { get; }
            public ulong Addr { get; }
            public ulong Offset { get; }
            public ulong Size { get; }
            public uint Link { get; }
            public uint Info { get; }
            public ulong Addralign { get; }
            public ulong Entsize { get; }
        }

        private static void PadTo(BinaryWriter writer, ref int current, int target)
        {
            while (current < target)
            {
                writer.Write((byte)0);
                current++;
            }
        }

        private static int Align(int value, int alignment)
        {
            int mask = alignment - 1;
            return (value + mask) & ~mask;
        }

        private static void WriteBytes(BinaryWriter writer, byte[] bytes)
        {
            writer.Write(bytes);
        }

        private static void WriteU16(BinaryWriter writer, ushort value)
        {
            writer.Write((byte)(value & 0xFF));
            writer.Write((byte)((value >> 8) & 0xFF));
        }

        private static void WriteU32(BinaryWriter writer, uint value)
        {
            writer.Write((byte)(value & 0xFF));
            writer.Write((byte)((value >> 8) & 0xFF));
            writer.Write((byte)((value >> 16) & 0xFF));
            writer.Write((byte)((value >> 24) & 0xFF));
        }

        private static void WriteU64(BinaryWriter writer, ulong value)
        {
            for (int i = 0; i < 8; i++)
            {
                writer.Write((byte)((value >> (i * 8)) & 0xFF));
            }
        }

        internal static void AppendU16(List<byte> bytes, ushort value)
        {
            bytes.Add((byte)(value & 0xFF));
            bytes.Add((byte)((value >> 8) & 0xFF));
        }

        internal static void AppendU32(List<byte> bytes, uint value)
        {
            bytes.Add((byte)(value & 0xFF));
            bytes.Add((byte)((value >> 8) & 0xFF));
            bytes.Add((byte)((value >> 16) & 0xFF));
            bytes.Add((byte)((value >> 24) & 0xFF));
        }

        private static void AppendU64(List<byte> bytes, ulong value)
        {
            for (int i = 0; i < 8; i++)
            {
                bytes.Add((byte)((value >> (i * 8)) & 0xFF));
            }
        }
    }

    /// <summary>
    /// A mutable section layout used by writers.
    /// </summary>
    internal sealed class SectionLayout
    {
        public SectionLayout(string name, List<byte> bytes, ulong virtualAddress)
        {
            this.Name = name;
            this.Bytes = bytes;
            this.VirtualAddress = virtualAddress;
            this.FileOffset = 0;
        }

        public string Name { get; }
        public List<byte> Bytes { get; }
        public ulong VirtualAddress { get; set; }
        public ulong FileOffset { get; set; }
        public int Size { get { return this.Bytes.Count; } }

        public int Append(byte[] data)
        {
            int offset = this.Bytes.Count;
            if (data != null && data.Length > 0)
            {
                this.Bytes.AddRange(data);
            }

            return offset;
        }
    }
}
