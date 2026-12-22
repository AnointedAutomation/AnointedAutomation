// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Analyzers.Cli;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Unit tests for the CLI run loop and its filters: exit codes, stream output, rule and severity selection, glob
    /// matching and relative paths.
    /// </summary>
    public class CliRunTests
    {
        private const string ProjectFile =
            "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n  </PropertyGroup>\n</Project>\n";

        private const string ThreeBreakSource = @"namespace Sample
{
    public class Check
    {
        private int Count;

        public int Run()
        {
            var value = 1;
            return value + Count;
        }

        public bool Same(string text)
        {
            return text == ""a"";
        }
    }
}
";

        private const string TwoBreakSource = @"namespace Sample
{
    public class Check
    {
        private int Count;

        public int Run()
        {
            var value = 1;
            return value + Count;
        }
    }
}
";

        private const string TwoFindingSource = @"namespace Sample
{
    public static class Check
    {
        public static bool Same(string value)
        {
            return value == ""a"";
        }
    }
}
";

        /// <summary>
        /// Proves that IsExcluded accepts a matching glob out of several and that no match leaves the finding in.
        /// </summary>
        [Fact]
        public void ExcludeFilter_ReturnsTrueOnFirstMatch()
        {
            List<string> patterns = new List<string> { "src/ignored/**", "*.g.cs" };

            Assert.True(AnalyzerRunner.IsExcluded("src/ignored/File.cs", patterns));
            Assert.True(AnalyzerRunner.IsExcluded("src/Generated.g.cs", patterns));
            Assert.False(AnalyzerRunner.IsExcluded("src/Kept.cs", patterns));
        }

        /// <summary>
        /// Proves that exclude globs match the file name without a slash, one path segment with *, and any depth with
        /// **, and do not match an unrelated path.
        /// </summary>
        [Fact]
        public void GlobFilter_MatchesFileNamesSegmentsAndDepth()
        {
            Assert.False(AnalyzerRunner.MatchesGlob("src/generated/Code.cs", "*.g.cs"));
            Assert.True(AnalyzerRunner.MatchesGlob("src/Code.g.cs", "*.g.cs"));
            Assert.True(AnalyzerRunner.MatchesGlob("src/generated/Code.cs", "src/generated/*.cs"));
            Assert.True(AnalyzerRunner.MatchesGlob("src/a/b/Code.cs", "**/b/*.cs"));
            Assert.True(AnalyzerRunner.MatchesGlob("Code.cs", "**/Code.cs"));
            Assert.True(AnalyzerRunner.MatchesGlob("src/a1/Code.cs", "src/a?/Code.cs"));
            Assert.False(AnalyzerRunner.MatchesGlob("src/generated/Code.cs", "src/other/*.cs"));
        }

        /// <summary>
        /// Proves that a path is written relative to the base directory with forward slashes.
        /// </summary>
        [Fact]
        public void RelativePath_ReturnsForwardSlashRelativePath()
        {
            string baseDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "repo-root");
            string filePath = System.IO.Path.Combine(baseDirectory, "src", "sub", "File.cs");

            Assert.Equal("src/sub/File.cs", AnalyzerRunner.RelativePath(filePath, baseDirectory));
            Assert.Equal(string.Empty, AnalyzerRunner.RelativePath(string.Empty, baseDirectory));
        }

        /// <summary>
        /// Proves that rule selection with no --rules includes AA0001 to AA0007 plus AA9000, and with --rules includes
        /// only the listed ids.
        /// </summary>
        [Fact]
        public void RuleSelection_UsesKnownRulesOrTheGivenList()
        {
            Assert.True(AnalyzerRunner.IsSelected("AA0001", Array.Empty<string>()));
            Assert.True(AnalyzerRunner.IsSelected("AA0007", Array.Empty<string>()));
            Assert.True(AnalyzerRunner.IsSelected("AA9000", Array.Empty<string>()));
            Assert.False(AnalyzerRunner.IsSelected("AA0008", Array.Empty<string>()));
            Assert.True(AnalyzerRunner.IsSelected("AA0002", new List<string> { "AA0002" }));
            Assert.False(AnalyzerRunner.IsSelected("AA0001", new List<string> { "AA0002" }));
        }

        /// <summary>
        /// Proves that --write-baseline exits 0, the same findings against the baseline exit 0, and a third finding
        /// then exits 1 with only the new finding listed.
        /// </summary>
        [Fact]
        public async Task Run_BaselineGate_ExitsZeroThenOneWithOnlyNewFinding()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string projectPath = WriteProject(directory, "Sample", TwoBreakSource);
            string baselinePath = System.IO.Path.Combine(directory.Path, "baseline.json");
            string reportPath = System.IO.Path.Combine(directory.Path, "new-findings.json");
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();

            int writeCode = await AnalyzeCli.RunAsync(
                new[] { projectPath, "--write-baseline", baselinePath },
                output,
                error,
                CancellationToken.None);

            Assert.Equal(AnalyzeCli.Success, writeCode);
            Assert.True(File.Exists(baselinePath));
            Assert.Equal(string.Empty, error.ToString());

            using StringWriter sameOutput = new StringWriter();
            using StringWriter sameError = new StringWriter();
            int sameCode = await AnalyzeCli.RunAsync(
                new[] { projectPath, "--baseline", baselinePath },
                sameOutput,
                sameError,
                CancellationToken.None);

            Assert.Equal(AnalyzeCli.Success, sameCode);
            Assert.Equal(string.Empty, sameError.ToString());

            directory.WriteFile("Sample/Sample.cs", ThreeBreakSource);
            using StringWriter newOutput = new StringWriter();
            using StringWriter newError = new StringWriter();
            int newCode = await AnalyzeCli.RunAsync(
                new[] { projectPath, "--baseline", baselinePath, "--json", reportPath },
                newOutput,
                newError,
                CancellationToken.None);

            Assert.Equal(AnalyzeCli.Findings, newCode);
            Assert.Equal(string.Empty, newError.ToString());
            Assert.Contains("New findings (not in the baseline):", newOutput.ToString(), StringComparison.Ordinal);
            Assert.Contains("AA0002  1 findings in 1 files", newOutput.ToString(), StringComparison.Ordinal);
            using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(reportPath));
            JsonElement[] findings = document.RootElement.EnumerateArray().ToArray();
            JsonElement finding = Assert.Single(findings);
            Assert.Equal("AA0002", finding.GetProperty("ruleId").GetString());
        }

        /// <summary>
        /// Proves that --help writes the usage text to standard output, writes nothing to standard error and exits 0.
        /// </summary>
        [Fact]
        public async Task Run_Help_WritesUsageAndSucceeds()
        {
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();

            int exitCode = await AnalyzeCli.RunAsync(new[] { "--help" }, output, error, CancellationToken.None);

            Assert.Equal(AnalyzeCli.Success, exitCode);
            Assert.Contains("usage: anointed-analyze", output.ToString(), StringComparison.Ordinal);
            Assert.Equal(string.Empty, error.ToString());
        }

        /// <summary>
        /// Proves that a usage error writes the message and usage text to standard error and exits 2.
        /// </summary>
        [Fact]
        public async Task Run_NoArguments_WritesErrorAndReturnsUsage()
        {
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();

            int exitCode = await AnalyzeCli.RunAsync(Array.Empty<string>(), output, error, CancellationToken.None);

            Assert.Equal(AnalyzeCli.Usage, exitCode);
            Assert.Equal(string.Empty, output.ToString());
            Assert.Contains("No path was given", error.ToString(), StringComparison.Ordinal);
            Assert.Contains("usage: anointed-analyze", error.ToString(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that a project that fails to load is logged and the run exits 3 when it is the only project.
        /// </summary>
        [Fact]
        public async Task Run_OnlyUnloadableProject_ExitsLoading()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string projectPath = directory.WriteFile(
                "Bad/Bad.csproj",
                "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n  </PropertyGroup>\n");
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();

            int exitCode = await AnalyzeCli.RunAsync(
                new[] { projectPath },
                output,
                error,
                CancellationToken.None);

            Assert.Equal(AnalyzeCli.Loading, exitCode);
            Assert.Contains("warning: skipping project", error.ToString(), StringComparison.Ordinal);
            Assert.Contains("Bad.csproj", error.ToString(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that --rules AA0007 reports exactly the one AA0007 finding of a two-break project.
        /// </summary>
        [Fact]
        public async Task Run_OnlyAA0007_FindsOne()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string projectPath = WriteProject(directory, "Sample", TwoBreakSource);
            string reportPath = System.IO.Path.Combine(directory.Path, "findings.json");
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();

            int exitCode = await AnalyzeCli.RunAsync(
                new[] { projectPath, "--rules", "AA0007", "--json", reportPath },
                output,
                error,
                CancellationToken.None);

            Assert.Equal(AnalyzeCli.Findings, exitCode);
            Assert.Equal(string.Empty, error.ToString());
            using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(reportPath));
            JsonElement[] findings = document.RootElement.EnumerateArray().ToArray();
            JsonElement finding = Assert.Single(findings);
            Assert.Equal("AA0007", finding.GetProperty("ruleId").GetString());
        }

        /// <summary>
        /// Proves that the CLI refuses null arguments and streams instead of hiding them.
        /// </summary>
        [Fact]
        public async Task Run_RejectsNullArguments()
        {
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();

            await Assert.ThrowsAsync<ArgumentNullException>(() => AnalyzeCli.RunAsync(null!, output, error, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() => AnalyzeCli.RunAsync(Array.Empty<string>(), null!, error, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() => AnalyzeCli.RunAsync(Array.Empty<string>(), output, null!, CancellationToken.None));
        }

        /// <summary>
        /// Proves that a full run over a small project finds an AA0002 violation, writes the JSON report and exits 1.
        /// </summary>
        [Fact]
        public async Task Run_SmallProject_FindsAA0002AndWritesJson()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string projectPath = WriteProject(directory, "Sample", TwoFindingSource);
            string reportPath = System.IO.Path.Combine(directory.Path, "findings.json");
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();

            int exitCode = await AnalyzeCli.RunAsync(
                new[] { projectPath, "--rules", "AA0002", "--json", reportPath },
                output,
                error,
                CancellationToken.None);

            Assert.Equal(AnalyzeCli.Findings, exitCode);
            Assert.Equal(string.Empty, error.ToString());
            Assert.True(File.Exists(reportPath));
            using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(reportPath));
            JsonElement[] findings = document.RootElement.EnumerateArray().ToArray();
            JsonElement finding = Assert.Single(findings);
            Assert.Equal("AA0002", finding.GetProperty("ruleId").GetString());
            Assert.Equal("warning", finding.GetProperty("severity").GetString());
            Assert.Equal("Sample.cs", finding.GetProperty("path").GetString());
        }

        /// <summary>
        /// Proves that an unloadable project in a solution is logged to standard error and skipped, while the valid
        /// project still reports its finding.
        /// </summary>
        [Fact]
        public async Task Run_SolutionWithUnloadableProject_LogsAndSkipsIt()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string solutionPath = WriteSolutionWithBrokenProject(directory);
            string reportPath = System.IO.Path.Combine(directory.Path, "findings.json");
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();

            int exitCode = await AnalyzeCli.RunAsync(
                new[] { solutionPath, "--json", reportPath },
                output,
                error,
                CancellationToken.None);

            Assert.Equal(AnalyzeCli.Findings, exitCode);
            Assert.Contains("warning: skipping project", error.ToString(), StringComparison.Ordinal);
            Assert.Contains("Bad.csproj", error.ToString(), StringComparison.Ordinal);
            using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(reportPath));
            JsonElement[] findings = document.RootElement.EnumerateArray().ToArray();
            JsonElement finding = Assert.Single(findings);
            Assert.Equal("AA0002", finding.GetProperty("ruleId").GetString());
        }

        /// <summary>
        /// Proves that a project with one AA0001 and one AA0007 break reports exactly those two findings.
        /// </summary>
        [Fact]
        public async Task Run_TwoBreaks_FindsAA0001AndAA0007()
        {
            using CliTempDirectory directory = new CliTempDirectory();
            string projectPath = WriteProject(directory, "Sample", TwoBreakSource);
            string reportPath = System.IO.Path.Combine(directory.Path, "findings.json");
            using StringWriter output = new StringWriter();
            using StringWriter error = new StringWriter();

            int exitCode = await AnalyzeCli.RunAsync(
                new[] { projectPath, "--json", reportPath },
                output,
                error,
                CancellationToken.None);

            Assert.Equal(AnalyzeCli.Findings, exitCode);
            Assert.Equal(string.Empty, error.ToString());
            using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(reportPath));
            List<string> ruleIds = document.RootElement.EnumerateArray()
                .Select(finding => finding.GetProperty("ruleId").GetString()!)
                .OrderBy(ruleId => ruleId, StringComparer.Ordinal)
                .ToList();
            Assert.Equal(new List<string> { "AA0001", "AA0007" }, ruleIds);
        }

        /// <summary>
        /// Proves that severity filtering hides warnings in error-only mode and keeps both in warning mode.
        /// </summary>
        [Fact]
        public void SeverityFilter_MapsWarningAndError()
        {
            Assert.True(AnalyzerRunner.IsSeverity("warning", "warning"));
            Assert.True(AnalyzerRunner.IsSeverity("error", "warning"));
            Assert.False(AnalyzerRunner.IsSeverity("info", "warning"));
            Assert.True(AnalyzerRunner.IsSeverity("error", "error"));
            Assert.False(AnalyzerRunner.IsSeverity("warning", "error"));
        }

        private static string WriteProject(CliTempDirectory directory, string name, string source)
        {
            string projectPath = directory.WriteFile(name + "/" + name + ".csproj", ProjectFile);
            directory.WriteFile(name + "/" + name + ".cs", source);
            return projectPath;
        }

        private static string WriteSolutionWithBrokenProject(CliTempDirectory directory)
        {
            WriteProject(directory, "Good", TwoFindingSource);
            directory.WriteFile(
                "Bad/Bad.csproj",
                "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n  </PropertyGroup>\n");
            string solution = "Microsoft Visual Studio Solution File, Format Version 12.00\n"
                + "# Visual Studio Version 17\n"
                + "Project(\"{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}\") = \"Good\", \"Good\\Good.csproj\", \"{11111111-1111-1111-1111-111111111111}\"\n"
                + "EndProject\n"
                + "Project(\"{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}\") = \"Bad\", \"Bad\\Bad.csproj\", \"{22222222-2222-2222-2222-222222222222}\"\n"
                + "EndProject\n"
                + "Global\n"
                + "EndGlobal\n";
            return directory.WriteFile("Sample.sln", solution);
        }
    }
}
