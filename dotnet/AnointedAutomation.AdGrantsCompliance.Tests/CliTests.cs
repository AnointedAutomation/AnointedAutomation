// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using AnointedAutomation.AdGrantsCompliance.Cli;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class CliTests
    {
        /// <summary>The fixture folder holds errors, so the gate exits 1 and prints the text report.</summary>
        [Fact]
        public void Cli_FixtureFolder_ExitsOneWithTheReport()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int code = AdGrantsCli.Run(new[] { "--dir", Fixtures.ExportDirectory }, output, error);

            Assert.Equal(1, code);
            Assert.Contains("Result: FAIL", output.ToString(), StringComparison.Ordinal);
            Assert.Contains("account-ctr", output.ToString(), StringComparison.Ordinal);
            Assert.Equal(string.Empty, error.ToString());
        }

        /// <summary>With --json the report parses and holds the counts.</summary>
        [Fact]
        public void Cli_Json_WritesParseableReport()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int code = AdGrantsCli.Run(new[] { "--dir", Fixtures.ExportDirectory, "--json" }, output, error);

            Assert.Equal(1, code);
            using (JsonDocument document = JsonDocument.Parse(output.ToString()))
            {
                Assert.False(document.RootElement.GetProperty("passed").GetBoolean());
                Assert.Equal(4, document.RootElement.GetProperty("counts").GetProperty("error").GetInt32());
            }
        }

        /// <summary>--fail-on none exits 0 even when the report holds errors, for a report-only run.</summary>
        [Fact]
        public void Cli_FailOnNone_ExitsZero()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int code = AdGrantsCli.Run(
                new[] { "--dir", Fixtures.ExportDirectory, "--fail-on", "none" },
                output,
                error);

            Assert.Equal(0, code);
            Assert.Contains("Result: FAIL", output.ToString(), StringComparison.Ordinal);
        }

        /// <summary>--fail-on warning exits 1 when only warnings exist, which the fixture account also has.</summary>
        [Fact]
        public void Cli_FailOnWarning_ExitsOne()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int code = AdGrantsCli.Run(
                new[] { "--dir", Fixtures.ExportDirectory, "--fail-on", "warning" },
                output,
                error);

            Assert.Equal(1, code);
        }

        /// <summary>A missing folder is exit 2 through the entry point, not a crash with a stack trace.</summary>
        [Fact]
        public void Cli_MissingFolder_ExitsTwo()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();
            string missing = Path.Combine(Path.GetTempPath(), "adgrants-no-such-folder");

            int code = Program.Run(new[] { "--dir", missing }, output, error);

            Assert.Equal(2, code);
        }

        /// <summary>A folder that cannot be read as a file is exit 2, because the export is unreadable.</summary>
        [Fact]
        public void Cli_ExportPathIsNotAFile_ExitsTwo()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();
            string folder = Path.Combine(Path.GetTempPath(), "adgrants-read-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string[] names =
                {
                    "campaigns.csv",
                    "ad-groups.csv",
                    "ads.csv",
                    "keywords.csv",
                    "locations.csv",
                    "sitelinks.csv",
                };
                for (int i = 0; i < names.Length; i++)
                {
                    File.Copy(Path.Combine(Fixtures.ExportDirectory, names[i]), Path.Combine(folder, names[i]));
                }

                // A directory named performance.csv cannot be read as a file; the tool must report it, not crash.
                Directory.CreateDirectory(Path.Combine(folder, "performance.csv"));

                int code = Program.Run(new[] { "--dir", folder }, output, error);

                Assert.Equal(2, code);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        /// <summary>--help writes the usage and exits 0.</summary>
        [Fact]
        public void Cli_Help_ExitsZero()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int code = AdGrantsCli.Run(new[] { "--help" }, output, error);

            Assert.Equal(0, code);
            Assert.Contains("--fail-on", output.ToString(), StringComparison.Ordinal);
        }

        /// <summary>An unknown argument is invalid input: exit 2 with the usage.</summary>
        [Fact]
        public void Cli_UnknownArgument_ExitsTwo()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int code = AdGrantsCli.Run(new[] { "--verbose" }, output, error);

            Assert.Equal(2, code);
            Assert.Contains("--verbose", error.ToString(), StringComparison.Ordinal);
        }
    }
}
