// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// Audits a linked freestanding image before stripping.
    /// </summary>
    public static class ImageAuditor
    {
        private const string TheSymbolPrefix = "The symbol '";

        /// <summary>
        /// Audits an ELF image, its flat binary and its link map.
        /// </summary>
        /// <param name="elfPath">The path to the pre-strip ELF.</param>
        /// <param name="binPath">The path to the flat binary.</param>
        /// <param name="mapPath">The path to the link map.</param>
        /// <returns>The audit result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an argument is empty.</exception>
        public static AuditResult Audit(string elfPath, string binPath, string mapPath)
        {
            if (elfPath == null)
            {
                throw new ArgumentNullException(nameof(elfPath));
            }

            if (string.Equals(elfPath, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The ELF path must not be empty.", nameof(elfPath));
            }

            if (binPath == null)
            {
                throw new ArgumentNullException(nameof(binPath));
            }

            if (string.Equals(binPath, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The bin path must not be empty.", nameof(binPath));
            }

            if (mapPath == null)
            {
                throw new ArgumentNullException(nameof(mapPath));
            }

            if (string.Equals(mapPath, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The map path must not be empty.", nameof(mapPath));
            }

            byte[] elfBytes = File.ReadAllBytes(elfPath);
            byte[] binBytes = File.ReadAllBytes(binPath);
            ElfImage image = ElfImageReader.Read(elfBytes);
            LinkMap map = LinkMapReader.Read(mapPath);

            List<AuditFinding> findings = new List<AuditFinding>();
            CheckProgramHeaders(image, findings);
            CheckSections(image, findings);
            CheckUndefinedSymbols(image, findings);
            CheckSymbolCoverage(image, map, findings);
            CheckAllowedObjects(map, findings);
            CheckForbiddenSymbols(map, findings);
            CheckFlatImage(image, binBytes, findings);

            List<LinkMapEntry> symbols = new List<LinkMapEntry>(map.Entries);
            symbols.Sort(CompareEntries);
            string verdict = findings.Count == 0 ? "pass" : "fail";
            return new AuditResult(
                ComputeSha256Hex(binBytes),
                ComputeSha256Hex(elfBytes),
                verdict,
                symbols,
                map.Objects,
                findings);
        }

        /// <summary>
        /// Computes the SHA-256 hex digest for bytes.
        /// </summary>
        /// <param name="bytes">The bytes.</param>
        /// <returns>The lowercase hex digest.</returns>
        /// <exception cref="ArgumentNullException">Thrown when bytes is null.</exception>
        public static string ComputeSha256Hex(byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            byte[] hash = SHA256.HashData(bytes);
            StringBuilder builder = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
            {
                builder.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        private static void CheckAllowedObjects(LinkMap map, List<AuditFinding> findings)
        {
            Dictionary<string, LinkMapObject> byFile = new Dictionary<string, LinkMapObject>(StringComparer.Ordinal);
            for (int i = 0; i < map.Objects.Count; i++)
            {
                LinkMapObject obj = map.Objects[i];
                if (!byFile.ContainsKey(obj.File))
                {
                    byFile.Add(obj.File, obj);
                }
            }

            for (int i = 0; i < map.Entries.Count; i++)
            {
                LinkMapEntry entry = map.Entries[i];
                if (!entry.Provenance.StartsWith("object:", StringComparison.Ordinal))
                {
                    continue;
                }

                string file = entry.Provenance.Substring("object:".Length);
                LinkMapObject? obj;
                bool found = byFile.TryGetValue(file, out obj);
                if (!found || obj == null)
                {
                    findings.Add(new AuditFinding(AuditFindingIds.ObjectSymbolNotAllowed, TheSymbolPrefix + entry.Name + "' comes from object '" + file + "' which is not listed in allowed-objects.", entry.Name));
                    continue;
                }

                if (!ContainsString(obj.AllowedSymbols, entry.Name))
                {
                    findings.Add(new AuditFinding(AuditFindingIds.ObjectSymbolNotAllowed, TheSymbolPrefix + entry.Name + "' is not allowed for object '" + file + "'.", entry.Name));
                }
            }
        }

        private static void CheckFlatImage(ElfImage image, byte[] binBytes, List<AuditFinding> findings)
        {
            byte[] expected = ExtractFlatImage(image);
            if (expected.Length != binBytes.Length)
            {
                findings.Add(new AuditFinding(AuditFindingIds.FlatImageDiffersFromElf, "The flat image length differs from the ELF loadable bytes.", string.Empty));
                return;
            }

            for (int i = 0; i < expected.Length; i++)
            {
                if (expected[i] != binBytes[i])
                {
                    findings.Add(new AuditFinding(AuditFindingIds.FlatImageDiffersFromElf, "The flat image differs from the ELF loadable bytes at offset " + i.ToString(CultureInfo.InvariantCulture) + ".", string.Empty));
                    return;
                }
            }
        }

        private static void CheckForbiddenSymbols(LinkMap map, List<AuditFinding> findings)
        {
            for (int i = 0; i < map.Entries.Count; i++)
            {
                LinkMapEntry entry = map.Entries[i];
                if (ForbiddenSymbols.IsForbidden(entry.Name))
                {
                    findings.Add(new AuditFinding(AuditFindingIds.ForbiddenSymbol, TheSymbolPrefix + entry.Name + "' is forbidden.", entry.Name));
                }
            }
        }

        private static void CheckLoadableCoverage(ElfImage image, LinkMap map, List<AuditFinding> findings)
        {
            List<ElfProgramHeader> loads = new List<ElfProgramHeader>();
            for (int i = 0; i < image.ProgramHeaders.Count; i++)
            {
                ElfProgramHeader header = image.ProgramHeaders[i];
                if (header.Type == ElfImageReader.ProgramTypeLoad)
                {
                    loads.Add(header);
                }
            }

            for (int i = 0; i < loads.Count; i++)
            {
                CheckLoadSegmentCoverage(image, loads[i], map, findings);
            }
        }

        private static void CheckLoadSegmentCoverage(ElfImage image, ElfProgramHeader load, LinkMap map, List<AuditFinding> findings)
        {
            ulong start = load.VirtualAddress;
            ulong end = load.VirtualAddress + load.FileSize;
            ulong cursor = start;
            List<LinkMapEntry> covering = EntriesCoveringRange(map, start, end);
            covering.Sort(CompareEntries);
            for (int i = 0; i < covering.Count; i++)
            {
                LinkMapEntry entry = covering[i];
                if (entry.Address > cursor && !RangeIsZero(image.Bytes, load, cursor, entry.Address))
                {
                    findings.Add(new AuditFinding(AuditFindingIds.UnmappedSymbolOrUncoveredBytes, "Uncovered non-zero bytes found at 0x" + cursor.ToString("x", CultureInfo.InvariantCulture) + ".", string.Empty));
                    return;
                }

                ulong entryEnd = entry.Address + entry.Size;
                if (entryEnd > cursor)
                {
                    cursor = entryEnd;
                }
            }

            if (cursor < end && !RangeIsZero(image.Bytes, load, cursor, end))
            {
                findings.Add(new AuditFinding(AuditFindingIds.UnmappedSymbolOrUncoveredBytes, "Uncovered non-zero bytes found at 0x" + cursor.ToString("x", CultureInfo.InvariantCulture) + ".", string.Empty));
            }
        }

        private static void CheckProgramHeaders(ElfImage image, List<AuditFinding> findings)
        {
            for (int i = 0; i < image.ProgramHeaders.Count; i++)
            {
                ElfProgramHeader header = image.ProgramHeaders[i];
                if (header.Type == ElfImageReader.ProgramTypeInterp)
                {
                    findings.Add(new AuditFinding(AuditFindingIds.DynamicSegmentOrSection, "The image contains a PT_INTERP segment.", string.Empty));
                }

                if (header.Type == ElfImageReader.ProgramTypeDynamic)
                {
                    findings.Add(new AuditFinding(AuditFindingIds.DynamicSegmentOrSection, "The image contains a PT_DYNAMIC segment.", string.Empty));
                }
            }
        }

        private static void CheckSectionName(ElfSection section, List<AuditFinding> findings)
        {
            if (string.Equals(section.Name, ".interp", StringComparison.Ordinal))
            {
                findings.Add(new AuditFinding(AuditFindingIds.DynamicSegmentOrSection, "The image contains an .interp section.", string.Empty));
            }

            if (string.Equals(section.Name, ".dynamic", StringComparison.Ordinal))
            {
                findings.Add(new AuditFinding(AuditFindingIds.DynamicSegmentOrSection, "The image contains a .dynamic section.", section.Name));
            }

            if (string.Equals(section.Name, ".dynsym", StringComparison.Ordinal))
            {
                findings.Add(new AuditFinding(AuditFindingIds.DynamicSegmentOrSection, "The image contains a .dynsym section.", section.Name));
            }

            if (section.Name.StartsWith(".rela", StringComparison.Ordinal) || section.Name.StartsWith(".rel", StringComparison.Ordinal))
            {
                findings.Add(new AuditFinding(AuditFindingIds.RelocationSection, "The image contains a relocation section.", section.Name));
            }
        }

        private static void CheckSections(ElfImage image, List<AuditFinding> findings)
        {
            for (int i = 0; i < image.Sections.Count; i++)
            {
                ElfSection section = image.Sections[i];
                CheckSectionName(section, findings);
                CheckSectionType(section, findings);
            }
        }

        private static void CheckSectionType(ElfSection section, List<AuditFinding> findings)
        {
            if (section.Type == ElfImageReader.SectionTypeDynamic)
            {
                findings.Add(new AuditFinding(AuditFindingIds.DynamicSegmentOrSection, "The image contains a .dynamic section.", section.Name));
            }

            if (section.Type == ElfImageReader.SectionTypeDynsym)
            {
                findings.Add(new AuditFinding(AuditFindingIds.DynamicSegmentOrSection, "The image contains a .dynsym section.", section.Name));
            }

            if (section.Type == ElfImageReader.SectionTypeRela || section.Type == ElfImageReader.SectionTypeRel)
            {
                findings.Add(new AuditFinding(AuditFindingIds.RelocationSection, "The image contains a relocation section.", section.Name));
            }
        }

        private static void CheckSymbolCoverage(ElfImage image, LinkMap map, List<AuditFinding> findings)
        {
            Dictionary<string, LinkMapEntry> byName = new Dictionary<string, LinkMapEntry>(StringComparer.Ordinal);
            for (int i = 0; i < map.Entries.Count; i++)
            {
                LinkMapEntry entry = map.Entries[i];
                if (!byName.ContainsKey(entry.Name))
                {
                    byName.Add(entry.Name, entry);
                }
            }

            for (int i = 0; i < image.Symbols.Count; i++)
            {
                ElfSymbol symbol = image.Symbols[i];
                if (string.Equals(symbol.Name, string.Empty, StringComparison.Ordinal))
                {
                    continue;
                }

                if (symbol.SectionIndex == 0)
                {
                    continue;
                }

                if (!byName.ContainsKey(symbol.Name))
                {
                    findings.Add(new AuditFinding(AuditFindingIds.UnmappedSymbolOrUncoveredBytes, TheSymbolPrefix + symbol.Name + "' is not present in the link map.", symbol.Name));
                }
            }

            CheckLoadableCoverage(image, map, findings);
        }

        private static void CheckUndefinedSymbols(ElfImage image, List<AuditFinding> findings)
        {
            for (int i = 0; i < image.Symbols.Count; i++)
            {
                ElfSymbol symbol = image.Symbols[i];
                if (symbol.SectionIndex == 0 && !string.Equals(symbol.Name, string.Empty, StringComparison.Ordinal))
                {
                    findings.Add(new AuditFinding(AuditFindingIds.UndefinedSymbol, "The image contains an undefined symbol '" + symbol.Name + "'.", symbol.Name));
                }
            }
        }

        private static int CompareEntries(LinkMapEntry left, LinkMapEntry right)
        {
            int byAddress = left.Address.CompareTo(right.Address);
            if (byAddress != 0)
            {
                return byAddress;
            }

            int byName = string.CompareOrdinal(left.Name, right.Name);
            if (byName != 0)
            {
                return byName;
            }

            return string.CompareOrdinal(left.Section, right.Section);
        }

        private static bool ContainsString(IReadOnlyList<string> values, string value)
        {
            if (values.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < values.Count; i++)
            {
                if (string.Equals(values[i], value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static List<LinkMapEntry> EntriesCoveringRange(LinkMap map, ulong start, ulong end)
        {
            List<LinkMapEntry> result = new List<LinkMapEntry>();
            for (int i = 0; i < map.Entries.Count; i++)
            {
                LinkMapEntry entry = map.Entries[i];
                ulong entryEnd = entry.Address + entry.Size;
                if (entryEnd <= start)
                {
                    continue;
                }

                if (entry.Address >= end)
                {
                    continue;
                }

                result.Add(entry);
            }

            return result;
        }

        private static byte[] ExtractFlatImage(ElfImage image)
        {
            ulong min = ulong.MaxValue;
            ulong max = 0;
            for (int i = 0; i < image.ProgramHeaders.Count; i++)
            {
                ElfProgramHeader header = image.ProgramHeaders[i];
                if (header.Type != ElfImageReader.ProgramTypeLoad)
                {
                    continue;
                }

                if (header.VirtualAddress < min)
                {
                    min = header.VirtualAddress;
                }

                ulong end = header.VirtualAddress + header.FileSize;
                if (end > max)
                {
                    max = end;
                }
            }

            if (max <= min)
            {
                return Array.Empty<byte>();
            }

            int length = checked((int)(max - min));
            byte[] result = new byte[length];
            for (int i = 0; i < image.ProgramHeaders.Count; i++)
            {
                ElfProgramHeader header = image.ProgramHeaders[i];
                if (header.Type != ElfImageReader.ProgramTypeLoad)
                {
                    continue;
                }

                int destination = checked((int)(header.VirtualAddress - min));
                int source = checked((int)header.Offset);
                int count = checked((int)header.FileSize);
                Buffer.BlockCopy(image.Bytes, source, result, destination, count);
            }

            return result;
        }

        private static bool RangeIsZero(byte[] bytes, ElfProgramHeader load, ulong rangeStart, ulong rangeEnd)
        {
            ulong offset = load.Offset + (rangeStart - load.VirtualAddress);
            ulong length = rangeEnd - rangeStart;
            for (ulong i = 0; i < length; i++)
            {
                int index = checked((int)(offset + i));
                if (index < 0 || index >= bytes.Length)
                {
                    return false;
                }

                if (bytes[index] != 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
