// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using AnointedAutomation.A11yAudit.Cli;
using Xunit;

namespace AnointedAutomation.A11yAudit.Cli.Tests
{
    /// <summary>
    /// Covers #849: the command-line stub. Help and version answer, and any call that would audit reports the missing
    /// implementation and returns the invalid-arguments exit code, so CI never reads a stub as a passing audit.
    /// </summary>
    public class ProgramTests
    {
        /// <summary>Proves <c>--help</c> prints the usage on the output and returns 0.</summary>
        [Fact]
        public void Help_PrintsUsageAndReturnsZero()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "--help" }, output, error);

            Assert.Equal(0, exitCode);
            Assert.Contains("Usage: anointed-a11y-audit", output.ToString());
            Assert.Equal(string.Empty, error.ToString());
        }

        /// <summary>Proves <c>-h</c> is the same request as <c>--help</c>, so the short form is not an argument error.</summary>
        [Fact]
        public void ShortHelp_IsHelp()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(new[] { "-h" }, output, new StringWriter());

            Assert.Equal(0, exitCode);
            Assert.Contains("Usage: anointed-a11y-audit", output.ToString());
        }

        /// <summary>Proves <c>--version</c> prints a dotted version and returns 0, so a pipeline can record it.</summary>
        [Fact]
        public void Version_PrintsTheVersionAndReturnsZero()
        {
            StringWriter output = new StringWriter();

            int exitCode = Program.Run(new[] { "--version" }, output, new StringWriter());

            Assert.Equal(0, exitCode);
            Assert.Matches("^[0-9]+\\.[0-9]+\\.[0-9]+$", output.ToString().Trim());
        }

        /// <summary>Proves a call that would audit returns 2 and says the audit is not implemented, never a pass.</summary>
        [Fact]
        public void AuditArgs_ReturnTwoAndReportTheStub()
        {
            StringWriter error = new StringWriter();

            int exitCode = Program.Run(new[] { "https://example.com/" }, new StringWriter(), error);

            Assert.Equal(2, exitCode);
            Assert.Contains(Program.NotImplementedMessage, error.ToString());
        }

        /// <summary>Proves no argument is refused with the same code, so an empty pipeline call is not a pass.</summary>
        [Fact]
        public void NoArguments_ReturnTwo()
        {
            int exitCode = Program.Main(Array.Empty<string>());

            Assert.Equal(2, exitCode);
        }

        /// <summary>Proves a null argument list is refused instead of read, so a caller error is not hidden.</summary>
        [Fact]
        public void NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => Program.Run(null!, new StringWriter(), new StringWriter()));
        }
    }
}
