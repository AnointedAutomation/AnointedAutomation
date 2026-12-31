// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Freestanding.Audit;
using AnointedAutomation.Freestanding.Cli;
using AnointedAutomation.Freestanding.Linking;
using Xunit;

namespace AnointedAutomation.Freestanding.Tests.Audit
{
    /// <summary>
    /// Unit tests for the <c>anointed-freestanding</c> CLI.
    /// </summary>
    public class ProgramTests
    {
        /// <summary>
        /// Proves the audit command returns exit code 1 and writes findings when the image fails audit.
        /// </summary>
        [Fact]
        public void Audit_Fail_ExitCode1()
        {
            var fixture = CreateCliImage();
            StringWriter stdout = new StringWriter();
            StringWriter stderr = new StringWriter();
            int exitCode = CliApp.Run(new string[] { "audit", "--elf", fixture.ElfPath, "--bin", fixture.BinPath, "--map", fixture.MapPath, "--out", fixture.OutPath }, stdout, stderr);

            Assert.Equal(1, exitCode);
            Assert.Contains("AA2207", stderr.ToString());
            Assert.True(File.Exists(fixture.OutPath));
            string json = File.ReadAllText(fixture.OutPath);
            Assert.Contains("\"verdict\": \"fail\"", json);
        }

        private static (string ElfPath, string BinPath, string MapPath, string OutPath) CreateCliImage()
        {
            string root = Path.Combine(Path.GetTempPath(), "freestanding-cli-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string elfPath = Path.Combine(root, "cli.elf");
            string binPath = Path.Combine(root, "cli.bin");
            string mapPath = Path.Combine(root, "cli.map");
            string outPath = Path.Combine(root, "cli.audit.json");

            byte[] code = new byte[] { 0xC3, 0x90, 0x90, 0x90 };
            byte[] elf = TestElfBuilder.BuildSimple(code, new string[] { "entry_cli" }, new ulong[] { 0x1000 }, new ulong[] { 4 });
            File.WriteAllBytes(elfPath, elf);
            File.WriteAllBytes(binPath, new byte[] { 0xC3, 0x90, 0x90, 0x91 });

            List<LinkMapObject> objects = new List<LinkMapObject>();
            objects.Add(new LinkMapObject("boot.o", "abcd", new string[] { "entry_cli" }));
            List<LinkMapEntry> entries = new List<LinkMapEntry>();
            entries.Add(new LinkMapEntry("entry_cli", 0x1000, 4, ".text", "object:boot.o"));
            LinkMapWriter.Write(mapPath, objects, entries);

            return (elfPath, binPath, mapPath, outPath);
        }
    }
}