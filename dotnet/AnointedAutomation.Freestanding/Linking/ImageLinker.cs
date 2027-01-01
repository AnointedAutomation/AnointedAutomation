// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using AnointedAutomation.Freestanding.CodeGen;

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// Links generated code and approved objects into a freestanding image.
    /// </summary>
    public static class ImageLinker
    {
        private const ulong PageSize = 4096;

        /// <summary>
        /// Links a request into ELF, BIN, MAP and JSON outputs.
        /// </summary>
        /// <param name="request">The link request.</param>
        /// <returns>The link result.</returns>
        public static LinkResult Link(LinkRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException("request");
            }

            List<LinkDiagnostic> diagnostics = new List<LinkDiagnostic>();
            List<LinkSymbol> symbols = new List<LinkSymbol>();
            try
            {
                LinkInternal(request, diagnostics, symbols);
            }
            catch (LinkerException ex)
            {
                diagnostics.Add(ex.Diagnostic);
            }

            if (diagnostics.Count > 0)
            {
                return new LinkResult(diagnostics.ToImmutableArray(), symbols.ToImmutableArray(), string.Empty, string.Empty, string.Empty, string.Empty);
            }

            string elfPath = Path.Combine(request.OutputDirectory, request.OutputName + ".elf");
            string binPath = Path.Combine(request.OutputDirectory, request.OutputName + ".bin");
            string mapPath = Path.Combine(request.OutputDirectory, request.OutputName + ".map");
            string jsonPath = Path.Combine(request.OutputDirectory, request.OutputName + ".symbols.json");
            return new LinkResult(diagnostics.ToImmutableArray(), symbols.ToImmutableArray(), elfPath, binPath, mapPath, jsonPath);
        }

        private static void LinkInternal(LinkRequest request, List<LinkDiagnostic> diagnostics, List<LinkSymbol> symbolsOut)
        {
            if (request.CodeGenResult.Errors.Length > 0)
            {
                for (int i = 0; i < request.CodeGenResult.Errors.Length; i++)
                {
                    CodeGenError error = request.CodeGenResult.Errors[i];
                    diagnostics.Add(new LinkDiagnostic(string.Empty, 0, 0, "AA2000", "Code generation failed for " + error.Operation + " at " + error.Location + ": " + error.Message));
                }

                return;
            }

            List<SectionLayout> sections = new List<SectionLayout>();
            SectionLayout boot = new SectionLayout(".boot", new List<byte>(), 0);
            SectionLayout text = new SectionLayout(".text", new List<byte>(), 0);
            SectionLayout rodata = new SectionLayout(".rodata", new List<byte>(), 0);
            SectionLayout data = new SectionLayout(".data", new List<byte>(), 0);
            SectionLayout bss = new SectionLayout(".bss", new List<byte>(), 0);
            sections.Add(boot);
            sections.Add(text);
            sections.Add(rodata);
            sections.Add(data);
            sections.Add(bss);

            Dictionary<string, SymbolDef> defined = new Dictionary<string, SymbolDef>(StringComparer.Ordinal);
            List<RelocationRef> relocations = new List<RelocationRef>();

            if (request.StartupStub != null)
            {
                string startupProvenance = "startup:" + request.StartupStub.Name;
                AddBlob(boot, request.StartupStub.Bytes, startupProvenance, defined, symbolsOut, request.StartupStub.Name);
                for (int i = 0; i < request.StartupStub.Symbols.Length; i++)
                {
                    StartupSymbol symbol = request.StartupStub.Symbols[i];
                    DefineSymbol(defined, symbolsOut, symbol.Name, boot.Name, symbol.Offset, 0, startupProvenance);
                }

                for (int i = 0; i < request.StartupStub.CallFixups.Length; i++)
                {
                    CallFixup fixup = request.StartupStub.CallFixups[i];
                    relocations.Add(new RelocationRef(boot.Name, 0, fixup.Offset, fixup.TargetSymbol, 2, -4, startupProvenance));
                }
            }

            for (int i = 0; i < request.CodeGenResult.Functions.Length; i++)
            {
                CompiledFunction function = request.CodeGenResult.Functions[i];
                string provenance = "csharp:" + function.Name;
                int localOffset = AddBlob(text, function.Code, provenance, defined, symbolsOut, function.Name);
                for (int j = 0; j < function.CallFixups.Length; j++)
                {
                    CallFixup fixup = function.CallFixups[j];
                    relocations.Add(new RelocationRef(text.Name, localOffset, fixup.Offset, fixup.TargetSymbol, 2, -4, provenance));
                }

                for (int j = 0; j < function.DataFixups.Length; j++)
                {
                    DataFixup fixup = function.DataFixups[j];
                    relocations.Add(new RelocationRef(text.Name, localOffset, fixup.Offset, fixup.TargetSymbol, 1, 0, provenance));
                }
            }

            for (int i = 0; i < request.CodeGenResult.Data.Length; i++)
            {
                StaticDataItem item = request.CodeGenResult.Data[i];
                AddBlob(data, item.InitialBytes, "csharp:" + item.Name, defined, symbolsOut, item.Name);
            }

            for (int i = 0; i < request.Objects.Length; i++)
            {
                ObjectFile obj = ElfObjectReader.Read(request.Objects[i]);
                LinkContext context = new LinkContext(text, rodata, data, bss, defined, symbolsOut, relocations);
                AddObject(obj, context);
            }

            ulong address = request.ImageBase;
            for (int i = 0; i < sections.Count; i++)
            {
                SectionLayout section = sections[i];
                section.VirtualAddress = AlignUp(address, PageSize);
                address = section.VirtualAddress + (ulong)section.Size;
            }

            Dictionary<string, ulong> symbolAddresses = new Dictionary<string, ulong>(StringComparer.Ordinal);
            for (int i = 0; i < symbolsOut.Count; i++)
            {
                LinkSymbol sym = symbolsOut[i];
                SymbolDef def = defined[sym.Name];
                SectionLayout sec = FindSection(sections, def.SectionName);
                ulong finalAddress = sec.VirtualAddress + (ulong)def.Offset;
                symbolsOut[i] = new LinkSymbol(sym.Name, finalAddress, sym.Size, sym.Section, sym.Provenance);
                symbolAddresses[sym.Name] = finalAddress;
            }

            if (!symbolAddresses.ContainsKey(request.EntrySymbol))
            {
                throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.EntryMissing, "Entry symbol '" + request.EntrySymbol + "' was not found."));
            }

            for (int i = 0; i < relocations.Count; i++)
            {
                RelocationRef rel = relocations[i];
                ulong targetAddress;
                if (!symbolAddresses.TryGetValue(rel.TargetSymbol, out targetAddress))
                {
                    throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.UnresolvedSymbol, "Unresolved symbol '" + rel.TargetSymbol + "' referenced by " + rel.Provenance + "."));
                }

                SectionLayout section = FindSection(sections, rel.SectionName);
                int patchOffset = rel.SymbolOffset + rel.FixupOffset;
                ulong placeAddress = section.VirtualAddress + (ulong)patchOffset;
                ApplyRelocation(section.Bytes, patchOffset, rel.Type, rel.Addend, targetAddress, placeAddress, rel.TargetSymbol);
            }

            ulong entryAddress = symbolAddresses[request.EntrySymbol];
            Directory.CreateDirectory(request.OutputDirectory);
            string elfPath = Path.Combine(request.OutputDirectory, request.OutputName + ".elf");
            string binPath = Path.Combine(request.OutputDirectory, request.OutputName + ".bin");
            string mapPath = Path.Combine(request.OutputDirectory, request.OutputName + ".map");
            string jsonPath = Path.Combine(request.OutputDirectory, request.OutputName + ".symbols.json");

            ElfImageWriter.Write(elfPath, request.ImageBase, entryAddress, sections, symbolsOut);
            FlatImageWriter.Write(binPath, request.ImageBase, sections);
            LinkMapWriter.WriteMap(mapPath, symbolsOut);
            LinkMapWriter.WriteJson(jsonPath, symbolsOut);
        }

        private static void AddObject(ObjectFile obj, LinkContext context)
        {
            Dictionary<int, Placement> placements = new Dictionary<int, Placement>();
            for (int i = 0; i < obj.Sections.Length; i++)
            {
                ObjectSection section = obj.Sections[i];
                SectionLayout target = FindSectionByName(section.MappedName, context.Text, context.Rodata, context.Data, context.Bss);
                int offset = target.Append(section.Data);
                placements[i] = new Placement(target.Name, offset);
            }

            Dictionary<int, SymbolLocation> symbolLocations = new Dictionary<int, SymbolLocation>();
            for (int i = 0; i < obj.Symbols.Length; i++)
            {
                ObjectSymbol symbol = obj.Symbols[i];
                if (symbol.IsUndefined)
                {
                    continue;
                }

                int sectionIndex = FindSectionIndexBySource(obj, symbol.SectionIndex);
                if (sectionIndex < 0)
                {
                    continue;
                }

                Placement placement = placements[sectionIndex];
                int finalOffset = placement.Offset + checked((int)symbol.Value);
                symbolLocations[symbol.Index] = new SymbolLocation(placement.SectionName, finalOffset, symbol.Name, symbol.IsGlobal);

                if (!symbol.IsGlobal)
                {
                    continue;
                }

                if (string.Equals(symbol.Name, string.Empty, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!IsAllowed(obj, symbol.Name))
                {
                    throw new LinkerException(new LinkDiagnostic(obj.Path, 1, 1, LinkDiagnosticIds.SymbolNotAllowed, "Object symbol '" + symbol.Name + "' is not in AllowedSymbols for " + obj.Path + "."));
                }

                DefineSymbol(context.Defined, context.SymbolsOut, symbol.Name, placement.SectionName, finalOffset, symbol.Size, "object:" + Path.GetFileName(obj.Path));
            }

            for (int i = 0; i < obj.Relocations.Length; i++)
            {
                ObjectRelocation rel = obj.Relocations[i];
                Placement placement = placements[rel.SectionIndex];
                ObjectSymbol sym = FindSymbolByIndex(obj, (int)rel.SymbolIndex);
                if (sym == null)
                {
                    throw new LinkerException(new LinkDiagnostic(obj.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Relocation references missing symbol in " + obj.Path + "."));
                }

                string targetName;
                if (sym.IsUndefined || sym.IsGlobal)
                {
                    targetName = sym.Name;
                }
                else
                {
                    SymbolLocation loc;
                    if (symbolLocations.TryGetValue(sym.Index, out loc))
                    {
                        targetName = "__local__" + Path.GetFileName(obj.Path) + "__" + sym.Index.ToString(CultureInfo.InvariantCulture);
                        if (!context.Defined.ContainsKey(targetName))
                        {
                            DefineSymbol(context.Defined, context.SymbolsOut, targetName, loc.SectionName, loc.Offset, 0, "object:" + Path.GetFileName(obj.Path));
                        }
                    }
                    else
                    {
                        throw new LinkerException(new LinkDiagnostic(obj.Path, 1, 1, LinkDiagnosticIds.UnsupportedObject, "Local relocation symbol could not be resolved in " + obj.Path + "."));
                    }
                }

                int addend = checked((int)rel.Addend);
                context.Relocations.Add(new RelocationRef(placement.SectionName, placement.Offset, checked((int)rel.Offset), targetName, rel.Type, addend, "object:" + Path.GetFileName(obj.Path)));
            }
        }

        private static bool IsAllowed(ObjectFile obj, string symbolName)
        {
            for (int i = 0; i < obj.AllowedSymbols.Length; i++)
            {
                if (string.Equals(obj.AllowedSymbols[i], symbolName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static ObjectSymbol FindSymbolByIndex(ObjectFile obj, int index)
        {
            for (int i = 0; i < obj.Symbols.Length; i++)
            {
                if (obj.Symbols[i].Index == index)
                {
                    return obj.Symbols[i];
                }
            }

            return null;
        }

        private static int FindSectionIndexBySource(ObjectFile obj, ushort sourceIndex)
        {
            for (int i = 0; i < obj.Sections.Length; i++)
            {
                if (obj.Sections[i].SourceIndex == sourceIndex)
                {
                    return i;
                }
            }

            return -1;
        }

        private static SectionLayout FindSectionByName(string name, SectionLayout text, SectionLayout rodata, SectionLayout data, SectionLayout bss)
        {
            if (string.Equals(name, ".text", StringComparison.Ordinal))
            {
                return text;
            }

            if (string.Equals(name, ".rodata", StringComparison.Ordinal))
            {
                return rodata;
            }

            if (string.Equals(name, ".data", StringComparison.Ordinal))
            {
                return data;
            }

            if (string.Equals(name, ".bss", StringComparison.Ordinal))
            {
                return bss;
            }

            throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.UnsupportedObject, "Unsupported mapped section '" + name + "'."));
        }

        private static SectionLayout FindSection(List<SectionLayout> sections, string name)
        {
            for (int i = 0; i < sections.Count; i++)
            {
                if (string.Equals(sections[i].Name, name, StringComparison.Ordinal))
                {
                    return sections[i];
                }
            }

            throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.UnsupportedObject, "Unknown section '" + name + "'."));
        }

        private static int AddBlob(SectionLayout section, byte[] bytes, string provenance, Dictionary<string, SymbolDef> defined, List<LinkSymbol> symbolsOut, string definedName)
        {
            int offset = section.Append(bytes);
            if (definedName != null)
            {
                DefineSymbol(defined, symbolsOut, definedName, section.Name, offset, (ulong)bytes.Length, provenance);
            }

            return offset;
        }

        private static void DefineSymbol(Dictionary<string, SymbolDef> defined, List<LinkSymbol> symbolsOut, string name, string sectionName, int offset, ulong size, string provenance)
        {
            if (defined.ContainsKey(name))
            {
                throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.DuplicateSymbol, "Duplicate symbol '" + name + "'."));
            }

            defined[name] = new SymbolDef(name, sectionName, offset, size, provenance);
            symbolsOut.Add(new LinkSymbol(name, 0, size, sectionName, provenance));
        }

        private static void ApplyRelocation(List<byte> bytes, int patchOffset, uint type, long addend, ulong targetAddress, ulong placeAddress, string symbolName)
        {
            if (patchOffset < 0 || patchOffset + 4 > bytes.Count)
            {
                throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.UnsupportedObject, "Relocation offset out of range for symbol '" + symbolName + "'."));
            }

            if (type == 2 || type == 4)
            {
                long value = unchecked((long)targetAddress + addend - (long)placeAddress);
                if (value < int.MinValue || value > int.MaxValue)
                {
                    throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.RelocationOverflow, "Relocation overflow for symbol '" + symbolName + "'."));
                }

                WriteI32(bytes, patchOffset, (int)value);
                return;
            }

            if (type == 1)
            {
                if (patchOffset + 8 > bytes.Count)
                {
                    throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.UnsupportedObject, "Relocation offset out of range for symbol '" + symbolName + "'."));
                }

                ulong value = unchecked(targetAddress + (ulong)addend);
                WriteU64(bytes, patchOffset, value);
                return;
            }

            throw new LinkerException(new LinkDiagnostic(string.Empty, 0, 0, LinkDiagnosticIds.UnsupportedObject, "Unsupported relocation type " + type.ToString(CultureInfo.InvariantCulture) + "."));
        }

        private static void WriteI32(List<byte> bytes, int offset, int value)
        {
            bytes[offset] = (byte)(value & 0xFF);
            bytes[offset + 1] = (byte)((value >> 8) & 0xFF);
            bytes[offset + 2] = (byte)((value >> 16) & 0xFF);
            bytes[offset + 3] = (byte)((value >> 24) & 0xFF);
        }

        private static void WriteU64(List<byte> bytes, int offset, ulong value)
        {
            for (int i = 0; i < 8; i++)
            {
                bytes[offset + i] = (byte)((value >> (i * 8)) & 0xFF);
            }
        }

        private static ulong AlignUp(ulong value, ulong alignment)
        {
            ulong mask = alignment - 1;
            return (value + mask) & ~mask;
        }

        private sealed class LinkContext
        {
            public LinkContext(SectionLayout text, SectionLayout rodata, SectionLayout data, SectionLayout bss, Dictionary<string, SymbolDef> defined, List<LinkSymbol> symbolsOut, List<RelocationRef> relocations)
            {
                this.Text = text;
                this.Rodata = rodata;
                this.Data = data;
                this.Bss = bss;
                this.Defined = defined;
                this.SymbolsOut = symbolsOut;
                this.Relocations = relocations;
            }

            public SectionLayout Text { get; }
            public SectionLayout Rodata { get; }
            public SectionLayout Data { get; }
            public SectionLayout Bss { get; }
            public Dictionary<string, SymbolDef> Defined { get; }
            public List<LinkSymbol> SymbolsOut { get; }
            public List<RelocationRef> Relocations { get; }
        }

        private sealed class Placement
        {
            public Placement(string sectionName, int offset)
            {
                this.SectionName = sectionName;
                this.Offset = offset;
            }

            public string SectionName { get; }
            public int Offset { get; }
        }

        private sealed class RelocationRef
        {
            public RelocationRef(string sectionName, int symbolOffset, int fixupOffset, string targetSymbol, uint type, long addend, string provenance)
            {
                this.SectionName = sectionName;
                this.SymbolOffset = symbolOffset;
                this.FixupOffset = fixupOffset;
                this.TargetSymbol = targetSymbol;
                this.Type = type;
                this.Addend = addend;
                this.Provenance = provenance;
            }

            public string SectionName { get; }
            public int SymbolOffset { get; }
            public int FixupOffset { get; }
            public string TargetSymbol { get; }
            public uint Type { get; }
            public long Addend { get; }
            public string Provenance { get; }
        }

        private sealed class SymbolDef
        {
            public SymbolDef(string name, string sectionName, int offset, ulong size, string provenance)
            {
                this.Name = name;
                this.SectionName = sectionName;
                this.Offset = offset;
                this.Size = size;
                this.Provenance = provenance;
            }

            public string Name { get; }
            public string SectionName { get; }
            public int Offset { get; }
            public ulong Size { get; }
            public string Provenance { get; }
        }

        private sealed class SymbolLocation
        {
            public SymbolLocation(string sectionName, int offset, string name, bool isGlobal)
            {
                this.SectionName = sectionName;
                this.Offset = offset;
                this.Name = name;
                this.IsGlobal = isGlobal;
            }

            public string SectionName { get; }
            public int Offset { get; }
            public string Name { get; }
            public bool IsGlobal { get; }
        }
    }
}
