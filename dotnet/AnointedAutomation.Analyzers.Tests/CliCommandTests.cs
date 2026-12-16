// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Analyzers.Cli;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Unit tests for the CLI argument parser: it accepts a valid command, reads every option, and rejects every bad
    /// call with a clear message and no guessed path.
    /// </summary>
    public class CliCommandTests
    {
        /// <summary>
        /// Proves that --help succeeds and marks the command for help, even with no path.
        /// </summary>
        [Fact]
        public void Parse_Help_MarksHelp()
        {
            bool result = AnalyzeCommand.TryParse(new[] { "--help" }, out AnalyzeCommand? command, out string? error);

            Assert.True(result);
            Assert.Null(error);
            Assert.NotNull(command);
            Assert.True(command.Help);
        }

        /// <summary>
        /// Proves that no arguments is a usage error that names the missing path.
        /// </summary>
        [Fact]
        public void Parse_NoArguments_ReportsMissingPath()
        {
            bool result = AnalyzeCommand.TryParse(Array.Empty<string>(), out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("No path was given", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that a null argument array is refused like a missing path.
        /// </summary>
        [Fact]
        public void Parse_NullArguments_ReportsMissingPath()
        {
            bool result = AnalyzeCommand.TryParse(null!, out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("No path was given", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that one valid path with every option is read into the command, with severity normalized to lower case.
        /// </summary>
        [Fact]
        public void Parse_FullCommand_ReadsEveryOption()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string path = directory.WriteFile("demo.csproj", string.Empty);
            string[] args =
            {
                path,
                "--rules", "AA0001,AA0007",
                "--severity", "ERROR",
                "--baseline", "baseline.json",
                "--write-baseline", "written-baseline.json",
                "--json", "findings.json",
                "--sarif", "findings.sarif",
                "--exclude", "**/generated/**",
                "--exclude", "*.g.cs"
            };

            bool result = AnalyzeCommand.TryParse(args, out AnalyzeCommand? command, out string? error);

            Assert.True(result);
            Assert.Null(error);
            AnalyzeCommand parsed = command!;
            Assert.Equal(path, parsed.Path);
            Assert.Equal(new List<string> { "AA0001", "AA0007" }, parsed.Rules);
            Assert.Equal("error", parsed.Severity);
            Assert.Equal("baseline.json", parsed.BaselinePath);
            Assert.Equal("written-baseline.json", parsed.WriteBaselinePath);
            Assert.Equal("findings.json", parsed.JsonPath);
            Assert.Equal("findings.sarif", parsed.SarifPath);
            Assert.Equal(new List<string> { "**/generated/**", "*.g.cs" }, parsed.ExcludePatterns);
        }

        /// <summary>
        /// Proves that a second path is refused instead of silently choosing one.
        /// </summary>
        [Fact]
        public void Parse_TwoPaths_ReportsError()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string first = directory.WriteFile("one.csproj", string.Empty);
            string second = directory.WriteFile("two.csproj", string.Empty);

            bool result = AnalyzeCommand.TryParse(new[] { first, second }, out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("Only one path may be given", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that an option without its value is refused.
        /// </summary>
        [Fact]
        public void Parse_MissingOptionValue_ReportsError()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string path = directory.WriteFile("demo.csproj", string.Empty);

            bool result = AnalyzeCommand.TryParse(new[] { path, "--json" }, out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("Option --json needs a value", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that an unknown option is refused with its name.
        /// </summary>
        [Fact]
        public void Parse_UnknownOption_ReportsError()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string path = directory.WriteFile("demo.csproj", string.Empty);

            bool result = AnalyzeCommand.TryParse(new[] { path, "--bogus", "value" }, out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("Unknown option '--bogus'", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that a rule id outside AA0001 to AA0007 is refused.
        /// </summary>
        [Fact]
        public void Parse_UnknownRule_ReportsError()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string path = directory.WriteFile("demo.csproj", string.Empty);

            bool result = AnalyzeCommand.TryParse(new[] { path, "--rules", "AA0008" }, out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("Unknown rule 'AA0008'", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that an empty entry in the rule list is refused.
        /// </summary>
        [Fact]
        public void Parse_EmptyRuleEntry_ReportsError()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string path = directory.WriteFile("demo.csproj", string.Empty);

            bool result = AnalyzeCommand.TryParse(new[] { path, "--rules", "AA0001," }, out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("--rules contains an empty rule id", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that a severity other than warning or error is refused.
        /// </summary>
        [Fact]
        public void Parse_UnknownSeverity_ReportsError()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string path = directory.WriteFile("demo.csproj", string.Empty);

            bool result = AnalyzeCommand.TryParse(new[] { path, "--severity", "info" }, out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("Unknown severity 'info'", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that a path that does not exist is refused.
        /// </summary>
        [Fact]
        public void Parse_MissingPathFile_ReportsError()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string path = System.IO.Path.Combine(directory.Path, "missing.sln");

            bool result = AnalyzeCommand.TryParse(new[] { path }, out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("The path does not exist", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that an unsupported file extension is refused.
        /// </summary>
        [Fact]
        public void Parse_UnsupportedExtension_ReportsError()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string path = directory.WriteFile("notes.txt", string.Empty);

            bool result = AnalyzeCommand.TryParse(new[] { path }, out AnalyzeCommand? command, out string? error);

            Assert.False(result);
            Assert.Null(command);
            Assert.Contains("Unsupported path", error!, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that every supported extension is accepted.
        /// </summary>
        [Theory]
        [InlineData("demo.sln")]
        [InlineData("demo.slnx")]
        [InlineData("demo.csproj")]
        public void Parse_SupportedExtension_Accepted(string name)
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string path = directory.WriteFile(name, string.Empty);

            bool result = AnalyzeCommand.TryParse(new[] { path }, out AnalyzeCommand? command, out string? error);

            Assert.True(result);
            Assert.Null(error);
            Assert.Equal(path, command!.Path);
        }
    }
}
