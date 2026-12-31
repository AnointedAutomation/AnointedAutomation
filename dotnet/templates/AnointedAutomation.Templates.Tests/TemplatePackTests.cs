// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Sdk;

namespace AnointedAutomation.Templates.Tests
{
    /// <summary>
    /// Guards the AnointedAutomation.Templates pack. Versions 1.0.0 to 1.0.2 shipped no templates because .gitignore hid
    /// every .template.config/template.json. These tests pack the project for real and ask git what it ignores.
    /// </summary>
    public class TemplatePackTests : IClassFixture<PackedTemplatesFixture>
    {
        private readonly PackedTemplatesFixture _packed;

        /// <summary>Creates the tests over the packed template package.</summary>
        /// <param name="packed">The fixture holding the packed package.</param>
        public TemplatePackTests(PackedTemplatesFixture packed)
        {
            _packed = packed;
        }

        /// <summary>Checks that every template folder has a template file matching its folder and project names.</summary>
        [Fact]
        public void EveryContentFolder_HasTemplateJsonMatchingItsFolderNameAndProjectName()
        {
            string[] folders = Directory.GetDirectories(Path.Combine(TemplateRepoPaths.TemplatesProjectDirectory(), "content"));
            Assert.Equal(2, folders.Length);
            foreach (string folder in folders)
            {
                string shortName = Path.GetFileName(folder);
                string[] projects = Directory.GetFiles(folder, "*.csproj");
                Assert.Single(projects);
                string jsonPath = Path.Combine(folder, ".template.config", "template.json");
                Assert.True(File.Exists(jsonPath), jsonPath + " is missing.");
                using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(jsonPath)))
                {
                    Assert.Equal(shortName, doc.RootElement.GetProperty("shortName").GetString());
                    Assert.Equal(Path.GetFileNameWithoutExtension(projects[0]), doc.RootElement.GetProperty("sourceName").GetString());
                }
            }
        }

        /// <summary>Checks that the packed package holds a parsable template file with the expected names.</summary>
        /// <param name="shortName">The template short name.</param>
        /// <param name="sourceName">The project name the template replaces.</param>
        [Theory]
        [InlineData("anointed-razor", "AnointedRazorApp")]
        [InlineData("anointed-blazor", "AnointedBlazorApp")]
        public void PackedNupkg_ContainsParsableTemplateJsonWithExpectedNames(string shortName, string sourceName)
        {
            string entryName = "content/" + shortName + "/.template.config/template.json";
            using (ZipArchive archive = ZipFile.OpenRead(_packed.NupkgPath))
            {
                ZipArchiveEntry? entry = archive.GetEntry(entryName);
                if (entry == null)
                {
                    throw new XunitException(entryName + " is missing from " + Path.GetFileName(_packed.NupkgPath) + ".");
                }
                using (Stream stream = entry.Open())
                using (JsonDocument doc = JsonDocument.Parse(stream))
                {
                    Assert.Equal(shortName, doc.RootElement.GetProperty("shortName").GetString());
                    Assert.Equal(sourceName, doc.RootElement.GetProperty("sourceName").GetString());
                }
            }
        }

        /// <summary>Checks that git does not ignore the template file.</summary>
        /// <param name="shortName">The template short name.</param>
        [Theory]
        [InlineData("anointed-razor")]
        [InlineData("anointed-blazor")]
        public async Task TemplateJson_IsNotIgnoredByGit(string shortName)
        {
            string repoRoot = TemplateRepoPaths.RepositoryRoot();
            string relative = "dotnet/templates/AnointedAutomation.Templates/content/" + shortName + "/.template.config/template.json";
            ProcessResult result = await ProcessRunner.RunAsync("git", new[] { "check-ignore", "-q", "--", relative }, repoRoot);

            // git check-ignore exits 0 when the path is ignored, 1 when it is not, and 128 on a real error.
            Assert.True(result.ExitCode == 1, relative + " is ignored by git or git failed (exit " + result.ExitCode + "): " + result.Output);
        }
    }

    /// <summary>Runs dotnet pack once on the Templates project into a temporary folder and exposes the nupkg.</summary>
    public sealed class PackedTemplatesFixture : IAsyncLifetime
    {
        private string _outputDirectory = string.Empty;

        /// <summary>Gets the path of the packed package.</summary>
        public string NupkgPath { get; private set; } = string.Empty;

        /// <summary>Deletes the pack output folder.</summary>
        public Task DisposeAsync()
        {
            if (Directory.Exists(_outputDirectory))
            {
                Directory.Delete(_outputDirectory, true);
            }
            return Task.CompletedTask;
        }

        /// <summary>Packs the templates project into a temporary folder.</summary>
        public async Task InitializeAsync()
        {
            _outputDirectory = Path.Combine(Path.GetTempPath(), "anointed-templates-pack-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_outputDirectory);
            string project = Path.Combine(TemplateRepoPaths.TemplatesProjectDirectory(), "AnointedAutomation.Templates.csproj");
            ProcessResult result = await ProcessRunner.RunAsync(
                "dotnet",
                new[] { "pack", project, "--disable-build-servers", "--configuration", "Release", "--output", _outputDirectory, "--nologo" },
                TemplateRepoPaths.TemplatesProjectDirectory());
            Assert.True(result.ExitCode == 0, "dotnet pack failed (exit " + result.ExitCode + "): " + result.Output);

            string[] packages = Directory.GetFiles(_outputDirectory, "AnointedAutomation.Templates.*.nupkg");
            Assert.Single(packages);
            NupkgPath = packages[0];
        }
    }

    /// <summary>Locates the repository and the templates project from the test output folder.</summary>
    internal static class TemplateRepoPaths
    {
        private const string ProjectRelative = "dotnet/templates/AnointedAutomation.Templates/AnointedAutomation.Templates.csproj";

        /// <summary>Finds the repository root by walking up from the test binaries.</summary>
        /// <returns>The repository root path.</returns>
        public static string RepositoryRoot()
        {
            DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, ProjectRelative)))
            {
                dir = dir.Parent;
            }
            if (dir == null)
            {
                throw new InvalidOperationException(ProjectRelative + " not found above " + AppContext.BaseDirectory + ".");
            }
            return dir.FullName;
        }

        /// <summary>Gets the folder of the templates project.</summary>
        /// <returns>The folder path.</returns>
        public static string TemplatesProjectDirectory()
        {
            return Path.Combine(RepositoryRoot(), "dotnet", "templates", "AnointedAutomation.Templates");
        }
    }

    /// <summary>The exit code and output of a finished process.</summary>
    internal sealed class ProcessResult
    {
        /// <summary>Creates a process result.</summary>
        /// <param name="exitCode">The exit code.</param>
        /// <param name="output">The captured output.</param>
        public ProcessResult(int exitCode, string output)
        {
            ExitCode = exitCode;
            Output = output;
        }

        /// <summary>Gets the exit code.</summary>
        public int ExitCode { get; }

        /// <summary>Gets the captured output.</summary>
        public string Output { get; }
    }

    /// <summary>Runs external processes for the tests.</summary>
    internal static class ProcessRunner
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

        /// <summary>Runs a program and captures its standard output and error.</summary>
        /// <param name="fileName">The program to run.</param>
        /// <param name="arguments">The arguments.</param>
        /// <param name="workingDirectory">The folder to run it in.</param>
        /// <returns>The exit code and output.</returns>
        public static async Task<ProcessResult> RunAsync(string fileName, IEnumerable<string> arguments, string workingDirectory)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo(fileName)
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using (Process process = new Process { StartInfo = startInfo })
            {
                process.Start();
                using CancellationTokenSource timeout = new CancellationTokenSource(Timeout);
                // A child can inherit a pipe and keep it open after the direct process exits.
                StringBuilder output = new StringBuilder();
                StringBuilder error = new StringBuilder();
                Task stdout = DrainAsync(process.StandardOutput, output, timeout.Token);
                Task stderr = DrainAsync(process.StandardError, error, timeout.Token);
                try
                {
                    await process.WaitForExitAsync(timeout.Token);
                    await Task.WhenAll(stdout, stderr).WaitAsync(timeout.Token);
                    return new ProcessResult(process.ExitCode, output.ToString() + error.ToString());
                }
                catch (OperationCanceledException ex) when (timeout.IsCancellationRequested)
                {
                    string message = fileName + " exceeded " + Timeout + " while running or draining output.";
                    Trace.TraceError(message);
                    string shutdown = await StopAsync(process);
                    throw new XunitException(message + " " + shutdown + Environment.NewLine
                        + Snapshot(output) + Environment.NewLine + Snapshot(error), ex);
                }
            }
        }

        /// <summary>Appends everything a stream produces to a buffer.</summary>
        /// <param name="reader">The stream to read.</param>
        /// <param name="buffer">The buffer to fill, locked while appending.</param>
        /// <param name="token">Cancels the read.</param>
        private static async Task DrainAsync(StreamReader reader, StringBuilder buffer, CancellationToken token)
        {
            char[] chunk = new char[4096];
            int count;
            while ((count = await reader.ReadAsync(chunk.AsMemory(), token)) > 0)
            {
                lock (buffer)
                {
                    buffer.Append(chunk, 0, count);
                }
            }
        }

        /// <summary>Takes a locked copy of a buffer.</summary>
        /// <param name="buffer">The buffer.</param>
        /// <returns>The text so far.</returns>
        private static string Snapshot(StringBuilder buffer)
        {
            lock (buffer)
            {
                return buffer.ToString();
            }
        }

        /// <summary>Kills a process tree that has not exited and describes what happened.</summary>
        /// <param name="process">The process to stop.</param>
        /// <returns>A message saying how the process ended.</returns>
        private static async Task<string> StopAsync(Process process)
        {
            if (process.HasExited)
            {
                return "Process already exited.";
            }

            using CancellationTokenSource shutdown = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            try
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(shutdown.Token);
                return "Kill completed.";
            }
            catch (OperationCanceledException ex) when (shutdown.IsCancellationRequested)
            {
                Trace.TraceError("Shutdown timed out. {0}", ex);
                return "Kill did not complete within ten seconds. " + ex.Message;
            }
            catch (Exception ex) when (ex.GetType() == typeof(InvalidOperationException) || ex.GetType() == typeof(System.ComponentModel.Win32Exception) || ex.GetType() == typeof(AggregateException))
            {
                Trace.TraceError("Shutdown failed. {0}", ex);
                return "Kill failed. " + ex.Message;
            }
        }
    }
}
