// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.Utility.Tests
{
    public sealed class UtilityTests
    {
        [Fact]
        public void ExitCodesDistinguishBadArgumentsFromFailedChecks()
        {
            Assert.Equal(0, CommandLine.ExitCodes.Passed);
            Assert.Equal(1, CommandLine.ExitCodes.Failed);
            Assert.Equal(2, CommandLine.ExitCodes.UsageError);
        }

        [Fact]
        public void RegexExecutionReturnsTheOperationResult()
        {
            Assert.Equal(42, RegexExecution.Run(() => 42));
        }

        /// <summary>Proves a report file write creates a missing parent directory and writes the contents.</summary>
        [Fact]
        public void OutputFileCreatesTheDirectoryAndWritesTheText()
        {
            string root = Path.Combine(Path.GetTempPath(), "aa-output-" + Guid.NewGuid().ToString("N"));
            try
            {
                string path = Path.Combine(root, "nested", "report.json");

                CommandLine.OutputFile.Write(path, "contents");

                Assert.Equal("contents", File.ReadAllText(path));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves every SARIF writer names the same SARIF version.</summary>
        [Fact]
        public void ReportFormatsUseSarif21()
        {
            Assert.Equal("2.1.0", Reports.ReportFormats.SarifVersion);
        }
    }
}
