// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Runs dotnet build for the strict consumer fixture and captures the result.
    /// </summary>
    internal static class DotnetBuildRunner
    {
        /// <summary>
        /// Builds the strict consumer fixture for the selected case and strict mode.
        /// </summary>
        /// <param name="fixtureCase">The source case to compile (Valid, Violation or Suppressed).</param>
        /// <param name="strict">The AnointedOwnershipStrict property value, or null to leave it unset.</param>
        /// <returns>The captured build result.</returns>
        public static DotnetBuildResult BuildStrictConsumer(string fixtureCase, string? strict)
        {
            string repoRoot = FindRepoRoot();
            string projectPath = Path.Combine(repoRoot, "dotnet", "AnointedAutomation.Ownership.Analyzers.Tests", "Fixtures", "StrictConsumer", "StrictConsumer.csproj");
            string propsPath = Path.Combine(repoRoot, "dotnet", "AnointedAutomation.Ownership.Analyzers", "build", "AnointedAutomation.Ownership.Analyzers.props");
            string targetsPath = Path.Combine(repoRoot, "dotnet", "AnointedAutomation.Ownership.Analyzers", "build", "AnointedAutomation.Ownership.Analyzers.targets");

            StringBuilder arguments = new StringBuilder();
            arguments.Append("build \"");
            arguments.Append(projectPath);
            arguments.Append("\" -nologo -v minimal -p:UseSharedCompilation=false -p:TreatWarningsAsErrors=false -p:FixtureCase=");
            arguments.Append(fixtureCase);
            arguments.Append(" -p:OwnershipAnalyzersProps=\"");
            arguments.Append(propsPath);
            arguments.Append("\" -p:OwnershipAnalyzersTargets=\"");
            arguments.Append(targetsPath);
            arguments.Append("\"");
            if (strict != null)
            {
                arguments.Append(" -p:FixtureStrict=");
                arguments.Append(strict);
            }
            arguments.Append(" -nodeReuse:false --no-incremental");

            ProcessStartInfo startInfo = new ProcessStartInfo("dotnet", arguments.ToString());
            startInfo.WorkingDirectory = repoRoot;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;

            using (Process process = new Process())
            {
                process.StartInfo = startInfo;
                process.Start();

                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();
                DateTime deadline = DateTime.UtcNow.AddSeconds(300);
                bool exited = process.WaitForExit(RemainingMilliseconds(deadline));
                if (!exited)
                {
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit(5000);
                }

                Task[] streamTasks = new Task[] { outputTask, errorTask };
                bool streamsCompleted = Task.WaitAll(streamTasks, RemainingMilliseconds(deadline));
                if (!exited || !streamsCompleted)
                {
                    Assert.Fail("dotnet build timed out after 300000 ms. Output: " + ReadTask(outputTask) + " Error: " + ReadTask(errorTask));
                }

                string standardOutput = outputTask.GetAwaiter().GetResult();
                string standardError = errorTask.GetAwaiter().GetResult();

                return new DotnetBuildResult(process.ExitCode, standardOutput, standardError);
            }
        }

        private static string FindRepoRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                string candidate = Path.Combine(directory.FullName, "dotnet", "AnointedAutomation.sln");
                if (File.Exists(candidate))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("Could not locate the repository root from " + AppContext.BaseDirectory + ".");
        }

        private static string ReadTask(Task<string> task)
        {
            return task.Status == TaskStatus.RanToCompletion ? task.Result : string.Empty;
        }

        private static int RemainingMilliseconds(DateTime deadline)
        {
            int remaining = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
            return remaining < 0 ? 0 : remaining;
        }
    }

    /// <summary>
    /// Captured output from a dotnet build invocation.
    /// </summary>
    internal sealed class DotnetBuildResult
    {
        /// <summary>
        /// Creates a captured build result.
        /// </summary>
        /// <param name="exitCode">The process exit code.</param>
        /// <param name="standardOutput">The standard output.</param>
        /// <param name="standardError">The standard error.</param>
        public DotnetBuildResult(int exitCode, string standardOutput, string standardError)
        {
            ExitCode = exitCode;
            StandardOutput = standardOutput;
            StandardError = standardError;
        }

        /// <summary>Combined output for assertions and diagnostics.</summary>
        public string AllOutput
        {
            get { return StandardOutput + Environment.NewLine + StandardError; }
        }

        /// <summary>The process exit code.</summary>
        public int ExitCode { get; }

        /// <summary>The standard error.</summary>
        public string StandardError { get; }

        /// <summary>The standard output.</summary>
        public string StandardOutput { get; }
    }
}
