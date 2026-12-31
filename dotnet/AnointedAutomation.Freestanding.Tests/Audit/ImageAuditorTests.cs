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
        /// Proves a minimal mapped image passes and the result is tied to the flat image digest.
        /// </summary>
        [Fact]
        public void MinimalFixtureImage_Pass_DigestMatchesBin()
        {
            string root = CreateTempDir();
            string elfPath = Path.Combine(root, "hello.elf");
            string binPath = Path.Combine(root, "hello.bin");
            string mapPath = Path.Combine(root, "hello.map");

            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            byte[] elf = TestElfBuilder.BuildSimple(code, new string[] { "entry" }, new ulong[] { 0x1000 }, new ulong[] { 4 });
            File.WriteAllBytes(elfPath, elf);
            File.WriteAllBytes(binPath, code);

            List<LinkMapObject> objects = new List<LinkMapObject>();
            objects.Add(new LinkMapObject("boot.o", "abcd", new string[] { "entry" }));
            List<LinkMapEntry> entries = new List<LinkMapEntry>();
            entries.Add(new LinkMapEntry("entry", 0x1000, 4, ".text", "object:boot.o"));
            LinkMapWriter.Write(mapPath, objects, entries);

            AuditResult result = ImageAuditor.Audit(elfPath, binPath, mapPath);

            Assert.Equal("pass", result.Verdict);
            Assert.Empty(result.Findings);
            Assert.Equal(ImageAuditor.ComputeSha256Hex(code), result.ImageSha256);
        }

        /// <summary>
        /// Proves a statically linked forbidden helper is reported even when the object allows it and no import table exists.
        /// </summary>
        [Fact]
        public void StaticallyLinkedForbiddenHelper_FailsAA2206()
        {
            string root = CreateTempDir();
            string elfPath = Path.Combine(root, "hello.elf");
            string binPath = Path.Combine(root, "hello.bin");
            string mapPath = Path.Combine(root, "hello.map");

            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90, 0xC3 };
            byte[] elf = TestElfBuilder.BuildSimple(code, new string[] { "entry", "__udivti3" }, new ulong[] { 0x1000, 0x1004 }, new ulong[] { 4, 1 });
            File.WriteAllBytes(elfPath, elf);
            File.WriteAllBytes(binPath, code);

            List<LinkMapObject> objects = new List<LinkMapObject>();
            objects.Add(new LinkMapObject("runtime.o", "abcd", new string[] { "entry", "__udivti3" }));
            List<LinkMapEntry> entries = new List<LinkMapEntry>();
            entries.Add(new LinkMapEntry("entry", 0x1000, 4, ".text", "object:runtime.o"));
            entries.Add(new LinkMapEntry("__udivti3", 0x1004, 1, ".text", "object:runtime.o"));
            LinkMapWriter.Write(mapPath, objects, entries);

            AuditResult result = ImageAuditor.Audit(elfPath, binPath, mapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.ForbiddenSymbol, StringComparison.Ordinal) && string.Equals(finding.Symbol, "__udivti3", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.DynamicSegmentOrSection, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves an object symbol not listed in the allowed-objects header fails with AA2205.
        /// </summary>
        [Fact]
        public void ObjectSymbolNotAllowed_AA2205()
        {
            string root = CreateTempDir();
            string elfPath = Path.Combine(root, "hello.elf");
            string binPath = Path.Combine(root, "hello.bin");
            string mapPath = Path.Combine(root, "hello.map");

            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            byte[] elf = TestElfBuilder.BuildSimple(code, new string[] { "entry" }, new ulong[] { 0x1000 }, new ulong[] { 4 });
            File.WriteAllBytes(elfPath, elf);
            File.WriteAllBytes(binPath, code);

            List<LinkMapObject> objects = new List<LinkMapObject>();
            objects.Add(new LinkMapObject("boot.o", "abcd", new string[] { "other" }));
            List<LinkMapEntry> entries = new List<LinkMapEntry>();
            entries.Add(new LinkMapEntry("entry", 0x1000, 4, ".text", "object:boot.o"));
            LinkMapWriter.Write(mapPath, objects, entries);

            AuditResult result = ImageAuditor.Audit(elfPath, binPath, mapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.ObjectSymbolNotAllowed, StringComparison.Ordinal) && string.Equals(finding.Symbol, "entry", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a PT_DYNAMIC program header is reported as AA2201.
        /// </summary>
        [Fact]
        public void DynamicSection_AA2201()
        {
            string root = CreateTempDir();
            string elfPath = Path.Combine(root, "hello.elf");
            string binPath = Path.Combine(root, "hello.bin");
            string mapPath = Path.Combine(root, "hello.map");

            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            byte[] elf = TestElfBuilder.BuildSimple(code, new string[] { "entry" }, new ulong[] { 0x1000 }, new ulong[] { 4 });
            // Patch PT_LOAD type to PT_DYNAMIC (2) at program header start (offset 64)
            elf[64] = 2;
            elf[65] = 0;
            elf[66] = 0;
            elf[67] = 0;
            File.WriteAllBytes(elfPath, elf);
            File.WriteAllBytes(binPath, code);

            List<LinkMapObject> objects = new List<LinkMapObject>();
            objects.Add(new LinkMapObject("boot.o", "abcd", new string[] { "entry" }));
            List<LinkMapEntry> entries = new List<LinkMapEntry>();
            entries.Add(new LinkMapEntry("entry", 0x1000, 4, ".text", "object:boot.o"));
            LinkMapWriter.Write(mapPath, objects, entries);

            AuditResult result = ImageAuditor.Audit(elfPath, binPath, mapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.DynamicSegmentOrSection, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves uncovered non-zero bytes in a loadable range are reported as AA2204.
        /// </summary>
        [Fact]
        public void UncoveredBytes_AA2204()
        {
            string root = CreateTempDir();
            string elfPath = Path.Combine(root, "hello.elf");
            string binPath = Path.Combine(root, "hello.bin");
            string mapPath = Path.Combine(root, "hello.map");

            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            byte[] elf = TestElfBuilder.BuildSimple(code, new string[] { "entry" }, new ulong[] { 0x1000 }, new ulong[] { 2 });
            File.WriteAllBytes(elfPath, elf);
            File.WriteAllBytes(binPath, code);

            List<LinkMapObject> objects = new List<LinkMapObject>();
            objects.Add(new LinkMapObject("boot.o", "abcd", new string[] { "entry" }));
            List<LinkMapEntry> entries = new List<LinkMapEntry>();
            entries.Add(new LinkMapEntry("entry", 0x1000, 2, ".text", "object:boot.o"));
            LinkMapWriter.Write(mapPath, objects, entries);

            AuditResult result = ImageAuditor.Audit(elfPath, binPath, mapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.UnmappedSymbolOrUncoveredBytes, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a flat image that differs from ELF loadable bytes fails with AA2207.
        /// </summary>
        [Fact]
        public void BinDiffers_AA2207()
        {
            string root = CreateTempDir();
            string elfPath = Path.Combine(root, "hello.elf");
            string binPath = Path.Combine(root, "hello.bin");
            string mapPath = Path.Combine(root, "hello.map");

            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            byte[] elf = TestElfBuilder.BuildSimple(code, new string[] { "entry" }, new ulong[] { 0x1000 }, new ulong[] { 4 });
            File.WriteAllBytes(elfPath, elf);
            File.WriteAllBytes(binPath, new byte[] { 0xC3, 0x90, 0x90, 0x91 });

            List<LinkMapObject> objects = new List<LinkMapObject>();
            objects.Add(new LinkMapObject("boot.o", "abcd", new string[] { "entry" }));
            List<LinkMapEntry> entries = new List<LinkMapEntry>();
            entries.Add(new LinkMapEntry("entry", 0x1000, 4, ".text", "object:boot.o"));
            LinkMapWriter.Write(mapPath, objects, entries);

            AuditResult result = ImageAuditor.Audit(elfPath, binPath, mapPath);

            Assert.Equal("fail", result.Verdict);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, AuditFindingIds.FlatImageDiffersFromElf, StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves the JSON result orders symbols by address.
        /// </summary>
        [Fact]
        public void ResultJson_SymbolsOrderedByAddress()
        {
            string root = CreateTempDir();
            string elfPath = Path.Combine(root, "hello.elf");
            string binPath = Path.Combine(root, "hello.bin");
            string mapPath = Path.Combine(root, "hello.map");

            byte[] code = new byte[] { 0xC3, 0xC3, 0x90, 0x90 };
            byte[] elf = TestElfBuilder.BuildSimple(code, new string[] { "b", "a" }, new ulong[] { 0x1001, 0x1000 }, new ulong[] { 1, 1 });
            File.WriteAllBytes(elfPath, elf);
            File.WriteAllBytes(binPath, code);

            List<LinkMapObject> objects = new List<LinkMapObject>();
            objects.Add(new LinkMapObject("boot.o", "abcd", new string[] { "a", "b" }));
            List<LinkMapEntry> entries = new List<LinkMapEntry>();
            entries.Add(new LinkMapEntry("b", 0x1001, 1, ".text", "object:boot.o"));
            entries.Add(new LinkMapEntry("a", 0x1000, 1, ".text", "object:boot.o"));
            LinkMapWriter.Write(mapPath, objects, entries);

            AuditResult result = ImageAuditor.Audit(elfPath, binPath, mapPath);
            string json = AuditResultWriter.ToJson(result);

            Assert.Equal("a", result.Symbols[0].Name);
            Assert.Equal("b", result.Symbols[1].Name);
            int aIndex = json.IndexOf("\"name\": \"a\"", StringComparison.Ordinal);
            int bIndex = json.IndexOf("\"name\": \"b\"", StringComparison.Ordinal);
            Assert.True(aIndex >= 0);
            Assert.True(bIndex > aIndex);
        }

        private static string CreateTempDir()
        {
            string root = Path.Combine(Path.GetTempPath(), "freestanding-audit-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }
    }
}
