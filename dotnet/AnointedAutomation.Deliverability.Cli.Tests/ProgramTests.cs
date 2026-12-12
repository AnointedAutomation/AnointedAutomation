// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Deliverability.Cli.Tests
{
    /// <summary>Covers #844: the command shape of the entry point, its usage page and its exit codes.</summary>
    public class ProgramTests
    {
        /// <summary>Proves <c>--help</c> prints the usage to standard output and exits 0.</summary>
        [Fact]
        public async Task Main_Help_Returns0()
        {
            StringWriter output = new StringWriter();
            TextWriter originalOut = Console.Out;
            Console.SetOut(output);
            int exitCode;
            try
            {
                exitCode = await Program.Main(new[] { "--help" });
            }
            finally
            {
                Console.SetOut(originalOut);
            }

            Assert.Equal(0, exitCode);
            Assert.Contains("Usage: anointed-deliverability", output.ToString(), StringComparison.Ordinal);
        }

        /// <summary>Proves an unknown argument prints the usage to standard error and exits 2.</summary>
        [Fact]
        public async Task Main_UnknownArg_Returns2()
        {
            StringWriter error = new StringWriter();
            TextWriter originalError = Console.Error;
            Console.SetError(error);
            int exitCode;
            try
            {
                exitCode = await Program.Main(new[] { "--bogus" });
            }
            finally
            {
                Console.SetError(originalError);
            }

            Assert.Equal(2, exitCode);
            Assert.Contains("Usage: anointed-deliverability", error.ToString(), StringComparison.Ordinal);
        }

        /// <summary>Proves no arguments is a usage error, not a silent success.</summary>
        [Fact]
        public async Task Main_NoArgs_Returns2()
        {
            StringWriter error = new StringWriter();
            TextWriter originalError = Console.Error;
            Console.SetError(error);
            int exitCode;
            try
            {
                exitCode = await Program.Main(Array.Empty<string>());
            }
            finally
            {
                Console.SetError(originalError);
            }

            Assert.Equal(2, exitCode);
            Assert.Contains("Usage: anointed-deliverability", error.ToString(), StringComparison.Ordinal);
        }

        /// <summary>Proves a null argument array is rejected rather than dereferenced.</summary>
        [Fact]
        public async Task Main_NullArgs_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Program.Main(null!));
        }
    }
}
