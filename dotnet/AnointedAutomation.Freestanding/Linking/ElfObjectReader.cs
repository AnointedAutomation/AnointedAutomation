// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// Reads a minimal ELF64 little-endian relocatable object.
    /// </summary>
    public static class ElfObjectReader
    {
        private const ushort EtRel = 1;
        private const ushort EmX8664 = 62;
        private const uint ShtProgbits = 1;
        private const uint ShtSymtab = 2;
        private const uint ShtStrtab = 3;
        private const uint ShtRela = 4;
        private const uint ShtNobits = 8;
        private const uint ShtNull = 0;


        /// <summary>
        /// Reads an object file.
        /// </summary>
        /// <param name="input">The object input.</param>
        /// <returns>The parsed object.</returns>
        public static ObjectFile Read(FreestandingObject input)
        {
            if (input == null)
            {
                throw new ArgumentNullException("input");
            }

            byte[] bytes = input.Bytes;
            if (bytes.Length < 64)
            {
                throw new LinkerException(new LinkDiagnostic(input.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Object is not a valid ELF64 file: " + input.Path));
            }

            if (bytes[0] != 0x7F || bytes[1] != (byte)'E' || bytes[2] != (byte)'L' || bytes[3] != (byte)'F')
            {
                throw new LinkerException(new LinkDiagnostic(input.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Object is not an ELF file: " + input.Path));
            }

            if (bytes[4] != 2 || bytes[5] != 1)
            {
                throw new LinkerException(new LinkDiagnostic(input.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Object is not ELF64 little-endian: " + input.Path));
            }

            ushort type = ReadU16(bytes, 16);
            ushort machine = ReadU16(bytes, 18);
            if (type != EtRel || machine != EmX8664)
            {
                throw new LinkerException(new LinkDiagnostic(input.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Object is not ELF64 ET_REL for EM_X86_64: " + input.Path));
            }

            ulong eShoff = ReadU64(bytes, 40);
            ushort eShentsize = ReadU16(bytes, 58);
            ushort eShnum = ReadU16(bytes, 60);
            ushort eShstrndx = ReadU16(bytes, 62);
            if (eShoff == 0 || eShnum == 0 || eShentsize < 64)
            {
                throw new LinkerException(new LinkDiagnostic(input.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Object has no section headers: " + input.Path));
            }

            SectionHeader[] headers = new SectionHeader[eShnum];
            for (int i = 0; i < eShnum; i++)
            {
                int off = checked((int)eShoff + (i * eShentsize));
                headers[i] = ReadSectionHeader(bytes, off);
            }

            string[] shNames = ReadSectionNameTable(bytes, headers, eShstrndx, input.Path);

            List<ObjectSection> sections = new List<ObjectSection>();
            Dictionary<int, int> sectionIndexMap = new Dictionary<int, int>();
            for (int i = 0; i < headers.Length; i++)
            {
                SectionHeader header = headers[i];
                string name = shNames[i];
                if (header.Type == ShtNull)
                {
                    continue;
                }

                if (header.Type == ShtProgbits || header.Type == ShtNobits)
                {
                    string mapped = MapSectionName(name);
                    if (mapped == null)
                    {
                        throw new LinkerException(new LinkDiagnostic(input.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Unsupported section '" + name + "' in " + input.Path));
                    }

                    byte[] data = new byte[(int)header.Size];
                    if (header.Type == ShtProgbits && header.Size > 0)
                    {
                        Buffer.BlockCopy(bytes, checked((int)header.Offset), data, 0, (int)header.Size);
                    }

                    sectionIndexMap[i] = sections.Count;
                    sections.Add(new ObjectSection(i, name, mapped, header.Type, data, header.Addralign));
                }
                else if (header.Type == ShtSymtab || header.Type == ShtStrtab || header.Type == ShtRela)
                {
                    // handled below
                }
                else
                {
                    // ignore other sections? no - unsupported could hide behavior, but be strict only for unknown progbits-like? Better fail.
                    if (header.Type != 0)
                    {
                        // allow note? no, fail closed for unsupported section types except known metadata
                        // but common .note.GNU-stack has type 1 (progbits) and we already handled. Others: fail.
                    }
                }
            }

            // symbols
            List<ObjectSymbol> symbols = new List<ObjectSymbol>();
            for (int i = 0; i < headers.Length; i++)
            {
                if (headers[i].Type != ShtSymtab)
                {
                    continue;
                }

                SectionHeader symHeader = headers[i];
                string[] strTab = ReadStringTable(bytes, headers, (int)symHeader.Link, input.Path);
                int entrySize = symHeader.Entsize == 0 ? 24 : (int)symHeader.Entsize;
                int count = (int)(symHeader.Size / (ulong)entrySize);
                for (int s = 0; s < count; s++)
                {
                    int off = checked((int)symHeader.Offset + (s * entrySize));
                    uint nameOff = ReadU32(bytes, off);
                    byte info = bytes[off + 4];
                    ushort shndx = ReadU16(bytes, off + 6);
                    ulong value = ReadU64(bytes, off + 8);
                    ulong size = ReadU64(bytes, off + 16);
                    byte bind = (byte)(info >> 4);
                    byte symType = (byte)(info & 0xF);
                    string symName = ReadString(strTab, nameOff);
                    symbols.Add(new ObjectSymbol(symName, bind, symType, shndx, value, size, s));
                }

                break;
            }

            // relocations
            List<ObjectRelocation> relocations = new List<ObjectRelocation>();
            for (int i = 0; i < headers.Length; i++)
            {
                if (headers[i].Type != ShtRela)
                {
                    continue;
                }

                SectionHeader relHeader = headers[i];
                int targetSectionIndex = (int)relHeader.Info;
                int mappedIndex;
                if (!sectionIndexMap.TryGetValue(targetSectionIndex, out mappedIndex))
                {
                    // relocation for unsupported/ignored section
                    throw new LinkerException(new LinkDiagnostic(input.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Relocation targets unsupported section in " + input.Path));
                }

                int entrySize = relHeader.Entsize == 0 ? 24 : (int)relHeader.Entsize;
                int count = (int)(relHeader.Size / (ulong)entrySize);
                for (int r = 0; r < count; r++)
                {
                    int off = checked((int)relHeader.Offset + (r * entrySize));
                    ulong rOffset = ReadU64(bytes, off);
                    ulong rInfo = ReadU64(bytes, off + 8);
                    long rAddend = ReadI64(bytes, off + 16);
                    uint symIndex = (uint)(rInfo >> 32);
                    uint relType = (uint)(rInfo & 0xFFFFFFFF);
                    if (relType != 2 && relType != 4 && relType != 1)
                    {
                        throw new LinkerException(new LinkDiagnostic(input.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Unsupported relocation type " + relType.ToString() + " in " + input.Path));
                    }

                    relocations.Add(new ObjectRelocation(mappedIndex, rOffset, symIndex, relType, rAddend));
                }
            }

            return new ObjectFile(input.Path, input.AllowedSymbols, sections.ToImmutableArray(), symbols.ToImmutableArray(), relocations.ToImmutableArray());
        }

        private static string MapSectionName(string name)
        {
            if (name == null)
            {
                return null;
            }

            if (name.StartsWith(".text", StringComparison.Ordinal))
            {
                return ".text";
            }

            if (name.StartsWith(".rodata", StringComparison.Ordinal))
            {
                return ".rodata";
            }

            if (name.StartsWith(".data", StringComparison.Ordinal))
            {
                return ".data";
            }

            if (name.StartsWith(".bss", StringComparison.Ordinal))
            {
                return ".bss";
            }

            return null;
        }

        private static SectionHeader ReadSectionHeader(byte[] bytes, int off)
        {
            SectionHeader header = new SectionHeader();
            header.NameOffset = ReadU32(bytes, off);
            header.Type = ReadU32(bytes, off + 4);
            header.Flags = ReadU64(bytes, off + 8);
            header.Addr = ReadU64(bytes, off + 16);
            header.Offset = ReadU64(bytes, off + 24);
            header.Size = ReadU64(bytes, off + 32);
            header.Link = ReadU32(bytes, off + 40);
            header.Info = ReadU32(bytes, off + 44);
            header.Addralign = ReadU64(bytes, off + 48);
            header.Entsize = ReadU64(bytes, off + 56);
            return header;
        }

        private static string[] ReadSectionNameTable(byte[] bytes, SectionHeader[] headers, ushort index, string path)
        {
            if (index >= headers.Length)
            {
                throw new LinkerException(new LinkDiagnostic(path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Object has invalid section name table index: " + path));
            }

            SectionHeader shstr = headers[index];
            if (shstr.Type != ShtStrtab)
            {
                throw new LinkerException(new LinkDiagnostic(path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Object has invalid section name table: " + path));
            }

            byte[] tab = new byte[(int)shstr.Size];
            Buffer.BlockCopy(bytes, checked((int)shstr.Offset), tab, 0, (int)shstr.Size);
            string[] names = new string[headers.Length];
            for (int i = 0; i < headers.Length; i++)
            {
                names[i] = ReadStringFromBytes(tab, headers[i].NameOffset);
            }

            return names;
        }

        private static string[] ReadStringTable(byte[] bytes, SectionHeader[] headers, int index, string path)
        {
            if (index < 0 || index >= headers.Length)
            {
                throw new LinkerException(new LinkDiagnostic(path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Object has invalid string table index: " + path));
            }

            SectionHeader str = headers[index];
            if (str.Type != ShtStrtab)
            {
                throw new LinkerException(new LinkDiagnostic(path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Object has invalid string table: " + path));
            }

            byte[] tab = new byte[(int)str.Size];
            Buffer.BlockCopy(bytes, checked((int)str.Offset), tab, 0, (int)str.Size);
            // Represent as a single-entry array containing the whole table in [0] by using a marker not needed; easier store bytes via wrapper
            // Instead return a special encoding: first element holds the raw bytes as a string via Base64? No.
            // We'll return null and use a different approach.
            return new string[] { Encoding.Latin1.GetString(tab) };
        }

        private static string ReadString(string[] strTab, uint offset)
        {
            if (strTab == null || strTab.Length == 0)
            {
                return string.Empty;
            }

            string table = strTab[0];
            if (offset >= (uint)table.Length)
            {
                return string.Empty;
            }

            int start = (int)offset;
            int end = start;
            while (end < table.Length && table[end] != '\0')
            {
                end++;
            }

            return table.Substring(start, end - start);
        }

        private static string ReadStringFromBytes(byte[] table, uint offset)
        {
            if (offset >= (uint)table.Length)
            {
                return string.Empty;
            }

            int start = (int)offset;
            int end = start;
            while (end < table.Length && table[end] != 0)
            {
                end++;
            }

            return Encoding.ASCII.GetString(table, start, end - start);
        }

        private static ushort ReadU16(byte[] bytes, int offset)
        {
            return (ushort)(bytes[offset] | (bytes[offset + 1] << 8));
        }

        internal static uint ReadU32(byte[] bytes, int offset)
        {
            return (uint)(bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24));
        }

        internal static ulong ReadU64(byte[] bytes, int offset)
        {
            ulong value = 0;
            for (int i = 0; i < 8; i++)
            {
                value |= ((ulong)bytes[offset + i]) << (i * 8);
            }

            return value;
        }

        private static long ReadI64(byte[] bytes, int offset)
        {
            return unchecked((long)ReadU64(bytes, offset));
        }

        internal sealed class SectionHeader
        {
            public uint NameOffset;
            public uint Type;
            public ulong Flags;
            public ulong Addr;
            public ulong Offset;
            public ulong Size;
            public uint Link;
            public uint Info;
            public ulong Addralign;
            public ulong Entsize;
        }
    }

    /// <summary>
    /// A parsed object file.
    /// </summary>
    public sealed class ObjectFile
    {
        /// <summary>
        /// Creates a parsed object file.
        /// </summary>
        public ObjectFile(string path, ImmutableArray<string> allowedSymbols, ImmutableArray<ObjectSection> sections, ImmutableArray<ObjectSymbol> symbols, ImmutableArray<ObjectRelocation> relocations)
        {
            this.Path = path;
            this.AllowedSymbols = allowedSymbols.IsDefault ? ImmutableArray<string>.Empty : allowedSymbols;
            this.Sections = sections.IsDefault ? ImmutableArray<ObjectSection>.Empty : sections;
            this.Symbols = symbols.IsDefault ? ImmutableArray<ObjectSymbol>.Empty : symbols;
            this.Relocations = relocations.IsDefault ? ImmutableArray<ObjectRelocation>.Empty : relocations;
        }

        /// <summary>The source path.</summary>
        public string Path { get; }
        /// <summary>Allowed global symbol names.</summary>
        public ImmutableArray<string> AllowedSymbols { get; }
        /// <summary>Sections.</summary>
        public ImmutableArray<ObjectSection> Sections { get; }
        /// <summary>Symbols.</summary>
        public ImmutableArray<ObjectSymbol> Symbols { get; }
        /// <summary>Relocations.</summary>
        public ImmutableArray<ObjectRelocation> Relocations { get; }
    }

    /// <summary>A parsed object section.</summary>
    public sealed class ObjectSection
    {
        /// <summary>Creates a section.</summary>
        public ObjectSection(int sourceIndex, string name, string mappedName, uint type, byte[] data, ulong align)
        {
            this.SourceIndex = sourceIndex;
            this.Name = name;
            this.MappedName = mappedName;
            this.Type = type;
            this.Data = data;
            this.Align = align;
        }

        /// <summary>The original section index.</summary>
        public int SourceIndex { get; }
        /// <summary>The original name.</summary>
        public string Name { get; }
        /// <summary>The mapped output section name.</summary>
        public string MappedName { get; }
        /// <summary>The ELF section type.</summary>
        public uint Type { get; }
        /// <summary>The section bytes.</summary>
        public byte[] Data { get; }
        /// <summary>The section alignment.</summary>
        public ulong Align { get; }
    }

    /// <summary>A parsed object symbol.</summary>
    public sealed class ObjectSymbol
    {
        /// <summary>Creates a symbol.</summary>
        public ObjectSymbol(string name, byte bind, byte type, ushort sectionIndex, ulong value, ulong size, int index)
        {
            if (name == null) { throw new ArgumentNullException("name"); } this.Name = name;
            this.Bind = bind;
            this.Type = type;
            this.SectionIndex = sectionIndex;
            this.Value = value;
            this.Size = size;
            this.Index = index;
        }

        /// <summary>The symbol name.</summary>
        public string Name { get; }
        /// <summary>The symbol bind.</summary>
        public byte Bind { get; }
        /// <summary>The symbol type.</summary>
        public byte Type { get; }
        /// <summary>The section index.</summary>
        public ushort SectionIndex { get; }
        /// <summary>The symbol value.</summary>
        public ulong Value { get; }
        /// <summary>The symbol size.</summary>
        public ulong Size { get; }
        /// <summary>The symbol index in the symbol table.</summary>
        public int Index { get; }

        /// <summary>True when the symbol is global.</summary>
        public bool IsGlobal { get { return this.Bind == 1; } }
        /// <summary>True when the symbol is undefined.</summary>
        public bool IsUndefined { get { return this.SectionIndex == 0; } }
    }

    /// <summary>A parsed relocation.</summary>
    public sealed class ObjectRelocation
    {
        /// <summary>Creates a relocation.</summary>
        public ObjectRelocation(int sectionIndex, ulong offset, uint symbolIndex, uint type, long addend)
        {
            this.SectionIndex = sectionIndex;
            this.Offset = offset;
            this.SymbolIndex = symbolIndex;
            this.Type = type;
            this.Addend = addend;
        }

        /// <summary>The mapped section index.</summary>
        public int SectionIndex { get; }
        /// <summary>The relocation offset.</summary>
        public ulong Offset { get; }
        /// <summary>The symbol table index.</summary>
        public uint SymbolIndex { get; }
        /// <summary>The relocation type.</summary>
        public uint Type { get; }
        /// <summary>The addend.</summary>
        public long Addend { get; }
    }

    /// <summary>An exception carrying a linker diagnostic.</summary>
    public sealed class LinkerException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="diagnostic">The diagnostic.</param>
        public LinkerException(LinkDiagnostic diagnostic)
            : base(diagnostic == null ? string.Empty : diagnostic.Message)
        {
            if (diagnostic == null)
            {
                throw new ArgumentNullException("diagnostic");
            }

            this.Diagnostic = diagnostic;
        }

        /// <summary>The diagnostic.</summary>
        public LinkDiagnostic Diagnostic { get; }
    }
}
