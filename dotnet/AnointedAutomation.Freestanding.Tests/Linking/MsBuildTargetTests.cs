// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Diagnostics;
using System.IO;
using Xunit;

namespace AnointedAutomation.Freestanding.Tests.Linking
{
    /// <summary>
    /// Proves the MSBuild target runs the CLI and emits image artifacts.
    /// </summary>
    public class MsBuildTargetTests
    {
        /// <summary>
        /// Assumption: building a tiny freestanding project through the targets emits elf/bin/map/json. Grounded: task AC "outputs in &lt;OutputDirectory&gt;..." and MSBuild target wiring. Bounded: tiny fixture. Would be wrong if Exec wiring or response file generation failed.
        /// </summary>
        [Fact]
        public void TinyTarget_EmitsElfBinMapJson()
        {
            string repoRoot = GetRepoRoot();
            string cliProject = Path.Combine(repoRoot, "dotnet", "AnointedAutomation.Freestanding.Cli", "AnointedAutomation.Freestanding.Cli.csproj");
            RunProcess("dotnet", "build \"" + cliProject + "\" -c Release -nologo", repoRoot, 300000);

            string project = Path.Combine(repoRoot, "dotnet", "AnointedAutomation.Freestanding.Tests", "Fixtures", "TinyTarget", "TinyTarget.csproj");
            ProcessResult build = RunProcess("dotnet", "build \"" + project + "\" -c Release -nologo -p:UseSharedCompilation=false", repoRoot, 300000);
            Assert.Equal(0, build.ExitCode);

            string outDir = Path.Combine(repoRoot, "dotnet", "AnointedAutomation.Freestanding.Tests", "Fixtures", "TinyTarget", "bin", "Release", "net10.0", "freestanding");
            Assert.True(File.Exists(Path.Combine(outDir, "TinyTarget.elf")));
            Assert.True(File.Exists(Path.Combine(outDir, "TinyTarget.bin")));
            Assert.True(File.Exists(Path.Combine(outDir, "TinyTarget.map")));
            Assert.True(File.Exists(Path.Combine(outDir, "TinyTarget.symbols.json")));
        }

        /// <summary>
        /// Assumption: missing required FreestandingImageBase fails the build. Grounded: target Error condition. Bounded: one required property. Would be wrong if the target silently defaulted an image base.
        /// </summary>
        [Fact]
        public void TinyTarget_MissingImageBase_Fails()
        {
            string repoRoot = GetRepoRoot();
            string project = Path.Combine(repoRoot, "dotnet", "AnointedAutomation.Freestanding.Tests", "Fixtures", "TinyTarget", "TinyTarget.csproj");
            ProcessResult build = RunProcess("dotnet", "build \"" + project + "\" -c Release -nologo -p:UseSharedCompilation=false -p:FreestandingImageBase=", repoRoot, 300000);
            Assert.NotEqual(0, build.ExitCode);
            Assert.Contains("FreestandingImageBase", build.AllOutput);
        }

        /// <summary>
        /// Assumption: analyzer suppression does not disable the freestanding pipeline because validation/codegen runs in the CLI process. Grounded: task decision "Analyzer settings (RunAnalyzers=false) cannot switch off validation because the CLI runs it itself". Bounded: RunAnalyzers property only. Would be wrong if setting RunAnalyzers=false bypassed CLI diagnostics.
        /// </summary>
        [Fact]
        public void TinyTarget_RunAnalyzersFalse_OwnershipViolationStillFails()
        {
            string repoRoot = GetRepoRoot();
            string tempDir = Path.Combine(Path.GetTempPath(), "freestanding-msbuild-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string cs = Path.Combine(tempDir, "Entry.cs");
            File.WriteAllText(cs, "namespace TinyTarget { public static class Entry { public static int Main() { try { return 0; } catch (System.Exception) { return 1; } } } }");
            string project = Path.Combine(tempDir, "Bad.csproj");
            string import = Path.Combine(repoRoot, "dotnet", "AnointedAutomation.Freestanding", "build", "AnointedAutomation.Freestanding.targets").Replace("\\", "/");
            string cli = Path.Combine(repoRoot, "dotnet", "AnointedAutomation.Freestanding.Cli", "bin", "Release", "net10.0", "AnointedAutomation.Freestanding.Cli.dll").Replace("\\", "/");
            File.WriteAllText(project, "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable><OutputType>Library</OutputType><FreestandingTarget>true</FreestandingTarget><FreestandingCliDll>" + cli + "</FreestandingCliDll><FreestandingImageBase>0x100000</FreestandingImageBase><FreestandingEntry>TinyTarget.Entry.Main()</FreestandingEntry><RunAnalyzers>false</RunAnalyzers></PropertyGroup><Import Project=\"" + import + "\" /></Project>");

            ProcessResult build = RunProcess("dotnet", "build \"" + project + "\" -c Release -nologo -p:UseSharedCompilation=false", repoRoot, 300000);
            Assert.NotEqual(0, build.ExitCode);
            Assert.Contains("error AA", build.AllOutput);
        }

        private static ProcessResult RunProcess(string fileName, string arguments, string workingDirectory, int timeoutMilliseconds)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = fileName;
            startInfo.Arguments = arguments;
            startInfo.WorkingDirectory = workingDirectory;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            startInfo.UseShellExecute = false;

            using (Process process = new Process())
            {
                process.StartInfo = startInfo;
                process.Start();
                bool exited = process.WaitForExit(timeoutMilliseconds);
                string stdout = process.StandardOutput.ReadToEnd();
                string stderr = process.StandardError.ReadToEnd();
                if (!exited)
                {
                    try
                    {
                        process.Kill(true);
                    }
                    catch (InvalidOperationException)
                    {
                        // Process already exited.
                    }

                    throw new TimeoutException("Process timed out: " + fileName + " " + arguments + "\n" + stdout + "\n" + stderr);
                }

                return new ProcessResult(process.ExitCode, stdout + "\n" + stderr);
            }
        }

        private static string GetRepoRoot()
        {
            string dir = AppContext.BaseDirectory;
            DirectoryInfo? info = new DirectoryInfo(dir);
            while (info != null)
            {
                string candidate = Path.Combine(info.FullName, "dotnet", "AnointedAutomation.sln");
                if (File.Exists(candidate))
                {
                    return info.FullName;
                }

                info = info.Parent;
            }

            throw new InvalidOperationException("Repo root not found from " + dir);
        }

        private sealed class ProcessResult
        {
            public ProcessResult(int exitCode, string allOutput)
            {
                this.ExitCode = exitCode;
                this.AllOutput = allOutput;
            }

            public int ExitCode { get; }
            public string AllOutput { get; }
        }
    }
}
