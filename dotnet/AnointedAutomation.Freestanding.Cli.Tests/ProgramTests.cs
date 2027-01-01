// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.Freestanding.Cli.Tests
{
    /// <summary>
    /// Proves the CLI exit codes and canonical diagnostics.
    /// </summary>
    public class ProgramTests
    {
        /// <summary>
        /// Assumption: a validation/link error returns exit code 1 and emits a canonical diagnostic line. Grounded: AC "AA2101/AA2102..." and task test name. Bounded: missing entry case. Would be wrong if failures exited 0 or printed non-canonical text.
        /// </summary>
        [Fact]
        public void Build_ValidationError_ExitCode1_CanonicalLine()
        {
            string dir = Path.Combine(Path.GetTempPath(), "freestanding-cli-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string source = Path.Combine(dir, "Entry.cs");
            File.WriteAllText(source, "public static class E { public static int Main() { return 0; } }");
            string rsp = Path.Combine(dir, "build.rsp");
            File.WriteAllText(rsp, "source=" + source + "\nimage-base=0x100000\nentry=Missing()\noutput-dir=" + Path.Combine(dir, "out") + "\noutput-name=image\n");

            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();
            int code = Program.Run(new string[] { "build", "@" + rsp }, output, error);

            Assert.Equal(1, code);
            string err = error.ToString();
            Assert.Contains("error AA2101:", err);
        }
    }
}
