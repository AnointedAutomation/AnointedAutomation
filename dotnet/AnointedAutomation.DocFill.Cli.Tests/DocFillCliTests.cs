// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// Covers the exit codes and output of the scan and fill commands.
    /// </summary>
    public class DocFillCliTests
    {
        private const string Documented = "/// <summary>A class.</summary>\npublic class First\n{\n"
            + "    public int A() => 1;\n\n    public int B() => 2;\n}\n";

        /// <summary>
        /// Proves a refused answer fails that file only, and the other file is still written.
        /// </summary>
        [Fact]
        public async Task Apply_InvalidReplyForOneFile_Returns4_OtherFilesWritten()
        {
            Dictionary<string, string> sources = new Dictionary<string, string>
            {
                ["Bad.cs"] = "public class Bad { }",
                ["Good.cs"] = "public class Good { }"
            };
            using (TempProject project = await TempProject.Create(sources, 10))
            {
                FakeStructuredLanguageModel model = new FakeStructuredLanguageModel(prompt => Task.FromResult(
                    prompt.Contains("docId: T:Bad", StringComparison.Ordinal)
                        ? "{\"members\":[]}"
                        : FakeStructuredLanguageModel.Reply(prompt)));

                int code = await Fill(project, "--apply", model, TextReader.Null);

                Assert.Equal(4, code);
                Assert.Equal(sources["Bad.cs"], await File.ReadAllTextAsync(project.Source("Bad.cs")));
                Assert.Contains(
                    "Text for summary.",
                    await File.ReadAllTextAsync(project.Source("Good.cs")),
                    StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves applying everything leaves no finding and exits 0.
        /// </summary>
        [Fact]
        public async Task Apply_RescanClean_Returns0()
        {
            using (TempProject project = await TempProject.Create(
                new Dictionary<string, string> { ["First.cs"] = Documented },
                10))
            {
                int code = await Fill(project, "--apply", new FakeStructuredLanguageModel(), TextReader.Null);

                Assert.Equal(0, code);
                Assert.Contains(
                    "/// <returns>Text for returns.</returns>",
                    await File.ReadAllTextAsync(project.Source("First.cs")),
                    StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves apply after a preview uses the cached answers.
        /// </summary>
        [Fact]
        public async Task DryRunThenApply_SecondRunMakesZeroCalls()
        {
            using (TempProject project = await TempProject.Create(
                new Dictionary<string, string> { ["First.cs"] = Documented },
                10))
            {
                await Fill(project, "--dry-run", new FakeStructuredLanguageModel(), TextReader.Null);
                FakeStructuredLanguageModel second = new FakeStructuredLanguageModel();

                int code = await Fill(project, "--apply", second, TextReader.Null);

                Assert.Equal(0, code);
                Assert.Empty(second.Prompts);
            }
        }

        /// <summary>
        /// Proves a dry run writes the preview and no source.
        /// </summary>
        [Fact]
        public async Task DryRun_WritesPreview_SourceUnchanged()
        {
            using (TempProject project = await TempProject.Create(
                new Dictionary<string, string> { ["First.cs"] = Documented },
                10))
            {
                int code = await Fill(project, "--dry-run", new FakeStructuredLanguageModel(), TextReader.Null);

                Assert.Equal(0, code);
                Assert.Equal(Documented, await File.ReadAllTextAsync(project.Source("First.cs")));
                Assert.Contains(
                    "### M:First.A",
                    await File.ReadAllTextAsync(project.PreviewPath),
                    StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves a missing key exits 2 before a model exists.
        /// </summary>
        [Fact]
        public async Task Fill_MissingApiKey_Returns2BeforeAnyCall()
        {
            FakeStructuredLanguageModel model = new FakeStructuredLanguageModel();
            int created = 0;

            int code = await DocFillCli.Run(
                new[] { "fill", "Any.sln", "--config", "none.json", "--apply" },
                new StringWriter(),
                TextReader.Null,
                name => null,
                options =>
                {
                    created++;
                    return model;
                },
                CancellationToken.None);

            Assert.Equal(2, code);
            Assert.Equal(0, created);
        }

        /// <summary>
        /// Proves fill without exactly one mode prints the usage and exits 2.
        /// </summary>
        [Fact]
        public async Task Fill_NoModeFlag_Returns2()
        {
            StringWriter output = new StringWriter();

            int code = await DocFillCli.Run(
                new[] { "fill", "Any.sln", "--config", "none.json" },
                output,
                TextReader.Null,
                CancellationToken.None);

            Assert.Equal(2, code);
            Assert.Contains("Usage:", output.ToString(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves interactive mode writes what was accepted and nothing else.
        /// </summary>
        [Fact]
        public async Task Interactive_AcceptFirstSkipSecond_WritesOnlyFirst()
        {
            using (TempProject project = await TempProject.Create(
                new Dictionary<string, string> { ["First.cs"] = Documented },
                10))
            {
                await Fill(project, "--interactive", new FakeStructuredLanguageModel(), new StringReader("y\nn\n"));

                string written = await File.ReadAllTextAsync(project.Source("First.cs"));
                int first = written.IndexOf("public int A()", StringComparison.Ordinal);
                Assert.Contains("Text for summary.", written.Substring(0, first), StringComparison.Ordinal);
                Assert.DoesNotContain("Text for", written.Substring(first), StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves anything but a scan of one path prints the usage and exits 2.
        /// </summary>
        [Fact]
        public async Task Run_UnknownCommand_Returns2()
        {
            StringWriter output = new StringWriter();

            int code = await DocFillCli.Run(new[] { "erase" }, output, TextReader.Null, CancellationToken.None);

            Assert.Equal(2, code);
            Assert.Contains("Usage:", output.ToString(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves items are printed one per line with a total, and the exit code is 1.
        /// </summary>
        [Fact]
        public async Task Scan_Items_Returns1()
        {
            StringWriter output = new StringWriter();

            int code = await DocFillCli.Run(
                new[] { "scan", Fixtures.SampleProject() },
                output,
                TextReader.Null,
                CancellationToken.None);

            Assert.Equal(1, code);
            Assert.Contains(
                "Undocumented.cs:5  T:SampleProject.Undocumented  needs: summary",
                output.ToString(),
                StringComparison.Ordinal);
            Assert.Contains("Total: 4", output.ToString(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a path that does not exist exits 2 and logs an error naming it.
        /// </summary>
        [Fact]
        public async Task Scan_MissingPath_Returns2AndLogs()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".csproj");
            List<LogMessage> seen = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.Message != null && e.Log.Message.Contains(path, StringComparison.Ordinal))
                {
                    lock (seen)
                    {
                        seen.Add(e.Log);
                    }
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                int code = await DocFillCli.Run(
                    new[] { "scan", path },
                    new StringWriter(),
                    TextReader.Null,
                    CancellationToken.None);

                Assert.Equal(2, code);
                Assert.Equal(MessageType.Error, Assert.Single(seen).messageType);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }
        }

        /// <summary>
        /// Proves a project with nothing missing exits 0.
        /// </summary>
        [Fact]
        public async Task Scan_NoItems_Returns0()
        {
            using (TempProject project = await TempProject.Create(new Dictionary<string, string>(), 1))
            {
                StringWriter output = new StringWriter();

                int code = await DocFillCli.Run(
                    new[] { "scan", project.ProjectPath },
                    output,
                    TextReader.Null,
                    CancellationToken.None);

                Assert.Equal(0, code);
                Assert.Contains("Total: 0", output.ToString(), StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Runs fill over a temporary project with a fake model.
        /// </summary>
        /// <param name="project">The project.</param>
        /// <param name="mode">The mode flag.</param>
        /// <param name="model">The model to ask.</param>
        /// <param name="input">The answers of an interactive run.</param>
        /// <returns>The exit code.</returns>
        private static Task<int> Fill(TempProject project, string mode, FakeStructuredLanguageModel model, TextReader input)
        {
            return DocFillCli.Run(
                new[] { "fill", project.ProjectPath, "--config", project.ConfigPath, mode },
                new StringWriter(),
                input,
                name => "key",
                options => model,
                CancellationToken.None);
        }
    }
}
