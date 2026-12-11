// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.Deliverability.Cli.Tests
{
    /// <summary>Covers #836: the command shape, its usage page and its exit codes.</summary>
    public class ProgramTests
    {
        /// <summary>Proves <c>--help</c> prints the usage to standard output and exits 0.</summary>
        [Fact]
        public void Main_Help_Returns0()
        {
            StringWriter output = new StringWriter();
            TextWriter originalOut = Console.Out;
            Console.SetOut(output);
            try
            {
                Assert.Equal(0, Program.Main(new[] { "--help" }));
            }
            finally
            {
                Console.SetOut(originalOut);
            }

            Assert.Contains("Usage: anointed-deliverability", output.ToString(), StringComparison.Ordinal);
        }

        /// <summary>Proves an unknown argument prints the usage to standard error and exits 2.</summary>
        [Fact]
        public void Main_UnknownArg_Returns2()
        {
            StringWriter error = new StringWriter();
            TextWriter originalError = Console.Error;
            Console.SetError(error);
            try
            {
                Assert.Equal(2, Program.Main(new[] { "--bogus" }));
            }
            finally
            {
                Console.SetError(originalError);
            }

            Assert.Contains("Usage: anointed-deliverability", error.ToString(), StringComparison.Ordinal);
        }

        /// <summary>Proves no arguments is a usage error, not a silent success.</summary>
        [Fact]
        public void Main_NoArgs_Returns2()
        {
            StringWriter error = new StringWriter();
            TextWriter originalError = Console.Error;
            Console.SetError(error);
            try
            {
                Assert.Equal(2, Program.Main(Array.Empty<string>()));
            }
            finally
            {
                Console.SetError(originalError);
            }

            Assert.Contains("Usage: anointed-deliverability", error.ToString(), StringComparison.Ordinal);
        }

        /// <summary>Proves a domain without any selector is a usage error, so DKIM is never guessed.</summary>
        [Fact]
        public void Main_DomainWithoutSelector_Returns2()
        {
            Assert.Equal(2, RunWithError("example.com", out string error));
            Assert.Contains("At least one --selector is required", error, StringComparison.Ordinal);
        }

        /// <summary>Proves an option with no value is a usage error instead of being read as the domain.</summary>
        [Fact]
        public void Main_SelectorWithoutValue_Returns2()
        {
            Assert.Equal(2, RunWithError(new[] { "example.com", "--selector" }, out string error));
            Assert.Contains("--selector needs a value.", error, StringComparison.Ordinal);
        }

        /// <summary>Proves a --fail-under value above 100 is rejected, because the score cannot reach it.</summary>
        [Fact]
        public void Main_BadFailUnder_Returns2()
        {
            Assert.Equal(2, RunWithError(new[] { "example.com", "--selector", "selector1", "--fail-under", "200" }, out string error));
            Assert.Contains("--fail-under must be a number from 0 to 100.", error, StringComparison.Ordinal);
        }

        /// <summary>Proves the help page names every option the tool accepts, so the command shape is discoverable.</summary>
        [Fact]
        public void Main_Help_ListsOptions()
        {
            StringWriter output = new StringWriter();
            TextWriter originalOut = Console.Out;
            Console.SetOut(output);
            try
            {
                Assert.Equal(0, Program.Main(new[] { "--help" }));
            }
            finally
            {
                Console.SetOut(originalOut);
            }

            string text = output.ToString();
            Assert.Contains("--json", text, StringComparison.Ordinal);
            Assert.Contains("--fail-under", text, StringComparison.Ordinal);
            Assert.Contains("--selector", text, StringComparison.Ordinal);
        }

        /// <summary>Runs the tool with the arguments and reads standard error.</summary>
        private static int RunWithError(string first, out string error)
        {
            return RunWithError(new[] { first }, out error);
        }

        /// <summary>Runs the tool with the arguments and reads standard error.</summary>
        private static int RunWithError(string[] args, out string error)
        {
            StringWriter writer = new StringWriter();
            TextWriter originalError = Console.Error;
            Console.SetError(writer);
            try
            {
                int code = Program.Main(args);
                error = writer.ToString();
                return code;
            }
            finally
            {
                Console.SetError(originalError);
            }
        }

        /// <summary>Proves a null argument array is rejected rather than dereferenced.</summary>
        [Fact]
        public void Main_NullArgs_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Program.Main(null!));
        }
    }
}
