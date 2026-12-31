// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// A restored project in the temporary folder, with a fill configuration beside it.
    /// </summary>
    internal sealed class TempProject : IDisposable
    {
        private readonly string root;

        /// <summary>
        /// Initializes a new instance of the <see cref="TempProject"/> class.
        /// </summary>
        /// <param name="root">The project folder.</param>
        private TempProject(string root)
        {
            this.root = root;
        }

        /// <summary>
        /// Gets the configuration file.
        /// </summary>
        public string ConfigPath => Path.Combine(root, "docfill.json");

        /// <summary>
        /// Gets the preview the configuration names.
        /// </summary>
        public string PreviewPath => Path.Combine(root, "preview.md");

        /// <summary>
        /// Gets the project file.
        /// </summary>
        public string ProjectPath => Path.Combine(root, "Temp.csproj");

        /// <summary>
        /// Writes and restores a project.
        /// </summary>
        /// <param name="sources">The content of each source file by file name.</param>
        /// <param name="maxCallsPerRun">The call limit of the configuration.</param>
        /// <returns>The project.</returns>
        public static async Task<TempProject> Create(IReadOnlyDictionary<string, string> sources, int maxCallsPerRun)
        {
            TempProject project = new TempProject(DocItems.TemporaryFolder());

            // An empty props file keeps any props above the temp folder out of the load.
            await File.WriteAllTextAsync(Path.Combine(project.root, "Directory.Build.props"), "<Project />");
            await File.WriteAllTextAsync(
                project.ProjectPath,
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
            foreach (KeyValuePair<string, string> source in sources)
            {
                await File.WriteAllTextAsync(project.Source(source.Key), source.Value);
            }

            await File.WriteAllTextAsync(
                project.ConfigPath,
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    model = "fake",
                    maxTokens = 1000,
                    timeoutSeconds = 30,
                    maxAttempts = 1,
                    retryBaseDelayMilliseconds = 1,
                    maxCallsPerRun,
                    maxInputCharsPerCall = 60000,
                    cachePath = Path.Combine(project.root, "cache.json"),
                    previewPath = project.PreviewPath
                }));
            using (Process? process = Process.Start("dotnet", new[] { "restore", project.ProjectPath }))
            using (CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2)))
            {
                Assert.NotNull(process);
                await process.WaitForExitAsync(timeout.Token);
                Assert.Equal(0, process.ExitCode);
            }

            return project;
        }

        /// <summary>
        /// Deletes the project folder.
        /// </summary>
        public void Dispose()
        {
            Directory.Delete(root, recursive: true);
        }

        /// <summary>
        /// Gets the path of a source file.
        /// </summary>
        /// <param name="name">The file name.</param>
        /// <returns>The full path.</returns>
        public string Source(string name)
        {
            return Path.Combine(root, name);
        }
    }
}
