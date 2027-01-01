// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Freestanding.Audit;
using AnointedAutomation.Freestanding.Linking;
using Xunit;

namespace AnointedAutomation.Freestanding.Tests.Audit
{
    /// <summary>
    /// Unit tests for the freestanding image auditor: pass/fail cases and digest-tied JSON output.
    /// </summary>
    public class ImageAuditorTests
    {
        /// <summary>
        /// Proves a flat image that differs from ELF loadable bytes fails with AA2207.
        /// </summary>
        [Fact]
        public void BinDiffers_AA2207()
        {
            var fixture = CreateFixture();
            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            byte[] differentBin = new byte[] { 0xC3, 0x90, 0x90, 0x91 };
            WriteImage(fixture, code, differentBin, new string[] { "entry_differs" }, new ulong[] { 0x1000 }, new ulong[] { 4 }, new string[] { "entry_differs" }, new LinkMapEntry("entry_differs", 0x1000, 4, ".text", "object:boot.o"));

            AuditResult result = ImageAuditor.Audit(fixture.ElfPath, fixture.BinPath, fixture.MapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.FlatImageDiffersFromElf, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a PT_DYNAMIC program header is reported as AA2201.
        /// </summary>
        [Fact]
        public void DynamicSection_AA2201()
        {
            var fixture = CreateFixture();
            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            WriteImage(fixture, code, code, new string[] { "entry_dynamic" }, new ulong[] { 0x1000 }, new ulong[] { 4 }, new string[] { "entry_dynamic" }, new LinkMapEntry("entry_dynamic", 0x1000, 4, ".text", "object:boot.o"));

            byte[] elf = File.ReadAllBytes(fixture.ElfPath);
            elf[64] = 2;
            elf[65] = 0;
            elf[66] = 0;
            elf[67] = 0;
            File.WriteAllBytes(fixture.ElfPath, elf);

            AuditResult result = ImageAuditor.Audit(fixture.ElfPath, fixture.BinPath, fixture.MapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.DynamicSegmentOrSection, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a minimal mapped image passes and the result is tied to the flat image digest.
        /// </summary>
        [Fact]
        public void MinimalFixtureImage_Pass_DigestMatchesBin()
        {
            var fixture = CreateFixture();
            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            WriteImage(fixture, code, code, new string[] { "entry_minimal" }, new ulong[] { 0x1000 }, new ulong[] { 4 }, new string[] { "entry_minimal" }, new LinkMapEntry("entry_minimal", 0x1000, 4, ".text", "object:boot.o"));

            AuditResult result = ImageAuditor.Audit(fixture.ElfPath, fixture.BinPath, fixture.MapPath);

            Assert.Equal("pass", result.Verdict);
            Assert.Empty(result.Findings);
            Assert.Equal(ImageAuditor.ComputeSha256Hex(code), result.ImageSha256);
        }

        /// <summary>
        /// Proves an object symbol not listed in the allowed-objects header fails with AA2205.
        /// </summary>
        [Fact]
        public void ObjectSymbolNotAllowed_AA2205()
        {
            var fixture = CreateFixture();
            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            WriteImage(fixture, code, code, new string[] { "entry_object" }, new ulong[] { 0x1000 }, new ulong[] { 4 }, new string[] { "other" }, new LinkMapEntry("entry_object", 0x1000, 4, ".text", "object:boot.o"));

            AuditResult result = ImageAuditor.Audit(fixture.ElfPath, fixture.BinPath, fixture.MapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.ObjectSymbolNotAllowed, StringComparison.Ordinal) && string.Equals(finding.Symbol, "entry_object", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves the JSON result orders symbols by address.
        /// </summary>
        [Fact]
        public void ResultJson_SymbolsOrderedByAddress()
        {
            var fixture = CreateFixture();
            byte[] code = new byte[] { 0xC3, 0xC3, 0x90, 0x90 };
            WriteImage(fixture, code, code, new string[] { "b_json", "a_json" }, new ulong[] { 0x1001, 0x1000 }, new ulong[] { 1, 1 }, new string[] { "a_json", "b_json" }, new LinkMapEntry("b_json", 0x1001, 1, ".text", "object:boot.o"), new LinkMapEntry("a_json", 0x1000, 1, ".text", "object:boot.o"));

            AuditResult result = ImageAuditor.Audit(fixture.ElfPath, fixture.BinPath, fixture.MapPath);
            string json = AuditResultWriter.ToJson(result);

            Assert.Equal("a_json", result.Symbols[0].Name);
            Assert.Equal("b_json", result.Symbols[1].Name);
            int aIndex = json.IndexOf("\"name\": \"a_json\"", StringComparison.Ordinal);
            int bIndex = json.IndexOf("\"name\": \"b_json\"", StringComparison.Ordinal);
            Assert.True(aIndex >= 0);
            Assert.True(bIndex > aIndex);
        }

        /// <summary>
        /// Proves a statically linked forbidden helper is reported even when the object allows it and no import table exists.
        /// </summary>
        [Fact]
        public void StaticallyLinkedForbiddenHelper_FailsAA2206()
        {
            var fixture = CreateFixture();
            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90, 0xC3 };
            WriteImage(fixture, code, code, new string[] { "entry_forbidden", "__udivti3" }, new ulong[] { 0x1000, 0x1004 }, new ulong[] { 4, 1 }, new string[] { "entry_forbidden", "__udivti3" }, new LinkMapEntry("entry_forbidden", 0x1000, 4, ".text", "object:runtime.o"), new LinkMapEntry("__udivti3", 0x1004, 1, ".text", "object:runtime.o"));

            AuditResult result = ImageAuditor.Audit(fixture.ElfPath, fixture.BinPath, fixture.MapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.ForbiddenSymbol, StringComparison.Ordinal) && string.Equals(finding.Symbol, "__udivti3", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.DynamicSegmentOrSection, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves uncovered non-zero bytes in a loadable range are reported as AA2204.
        /// </summary>
        [Fact]
        public void UncoveredBytes_AA2204()
        {
            var fixture = CreateFixture();
            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            WriteImage(fixture, code, code, new string[] { "entry_uncovered" }, new ulong[] { 0x1000 }, new ulong[] { 2 }, new string[] { "entry_uncovered" }, new LinkMapEntry("entry_uncovered", 0x1000, 2, ".text", "object:boot.o"));

            AuditResult result = ImageAuditor.Audit(fixture.ElfPath, fixture.BinPath, fixture.MapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.UnmappedSymbolOrUncoveredBytes, StringComparison.Ordinal));
        }

        private static (string ElfPath, string BinPath, string MapPath) CreateFixture()
        {
            string root = Path.Combine(Path.GetTempPath(), "freestanding-audit-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return (Path.Combine(root, "hello.elf"), Path.Combine(root, "hello.bin"), Path.Combine(root, "hello.map"));
        }

        private static void WriteImage(
            (string ElfPath, string BinPath, string MapPath) fixture,
            byte[] code,
            byte[] bin,
            string[] symbols,
            ulong[] addresses,
            ulong[] sizes,
            string[] allowed,
            params LinkMapEntry[] entries)
        {
            byte[] elf = TestElfBuilder.BuildSimple(code, symbols, addresses, sizes);
            File.WriteAllBytes(fixture.ElfPath, elf);
            File.WriteAllBytes(fixture.BinPath, bin);
            List<LinkMapObject> objects = new List<LinkMapObject>();
            objects.Add(new LinkMapObject("boot.o", "abcd", allowed));
            List<LinkMapEntry> mapEntries = new List<LinkMapEntry>(entries);
            LinkMapWriter.Write(fixture.MapPath, objects, mapEntries);
        }
    }
}