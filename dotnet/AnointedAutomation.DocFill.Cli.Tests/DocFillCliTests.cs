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
    /// Covers the scan command's exit codes and output.
    /// </summary>
    public class DocFillCliTests
    {
        /// <summary>
        /// Proves anything but a scan of one path prints the usage and exits 2.
        /// </summary>
        [Fact]
        public async Task Run_UnknownCommand_Returns2()
        {
            StringWriter output = new StringWriter();

            int code = await DocFillCli.Run(new[] { "erase" }, output, CancellationToken.None);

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

            int code = await DocFillCli.Run(new[] { "scan", Fixtures.SampleProject() }, output, CancellationToken.None);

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
                int code = await DocFillCli.Run(new[] { "scan", path }, new StringWriter(), CancellationToken.None);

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
            string root = Path.Combine(Path.GetTempPath(), "docfill-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                // An empty props file keeps any props above the temp folder out of the load.
                await File.WriteAllTextAsync(Path.Combine(root, "Directory.Build.props"), "<Project />");
                string project = Path.Combine(root, "Empty.csproj");
                await File.WriteAllTextAsync(
                    project,
                    "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
                await RestoreAsync(project);
                StringWriter output = new StringWriter();

                int code = await DocFillCli.Run(new[] { "scan", project }, output, CancellationToken.None);

                Assert.Equal(0, code);
                Assert.Contains("Total: 0", output.ToString(), StringComparison.Ordinal);
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
        }

        /// <summary>
        /// Restores a project so MSBuild can load it.
        /// </summary>
        /// <param name="project">The project file.</param>
        private static async Task RestoreAsync(string project)
        {
            using (System.Diagnostics.Process? process = System.Diagnostics.Process.Start("dotnet", new[] { "restore", project }))
            using (CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2)))
            {
                Assert.NotNull(process);
                await process.WaitForExitAsync(timeout.Token);
                Assert.Equal(0, process.ExitCode);
            }
        }
    }
}
