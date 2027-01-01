// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace AnointedAutomation.SolutionChecks.Tests;

/// <summary>Tests the scanner against whole solutions written to disk.</summary>
public sealed class ScannerTests
{
    /// <summary>Checks that duplicates are reported on every one of consecutive scans.</summary>
    [Fact]
    public void ConsecutiveScansReportDuplicates()
    {
        string method = """
            int Compute(int start) {
                int result = start + 10;
                for (int index = 0; index < 100; index++) {
                    result += index * start;
                    if (result > 500) result -= 2;
                }
                result = result * 5 - start;
                return result + start * 3;
            }
            """;
        (string root, string solution) = CreateSolution(new[] { ("A", method), ("B", method) });
        try
        {
            int first = RunAndCapture(solution, "Release", out string stdout, out _);
            Assert.Equal(1, first);

            Assert.Contains("AA0020 duplicate declarations: 2", stdout);
            int second = RunAndCapture(solution, "Release", out _, out _);
            Assert.Equal(1, second);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>Checks that methods with different bodies are not reported.</summary>
    [Fact]
    public void DistinctMethodBodiesAreNotDuplicates()
    {
        string method = """
            int Compute(int start) {
                int result = start + 10;
                for (int index = 0; index < 100; index++) {
                    result += index * start;
                    if (result > 500) result -= 2;
                }
                result = result * 5 - start;
                return result + start * 3;
            }
            """;
        string different = """
            int Compute(int start) {
                int total = 0;
                for (int index = 0; index < 100; index++) {
                    total += index;
                }
                return total * 7 + start;
            }
            """;
        (string root, string solution) = CreateSolution(new[] { ("A", method), ("B", different) });
        try
        {
            int failures = RunAndCapture(solution, "Release", out _, out _);
            Assert.Equal(0, failures);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>Checks that duplicated code in generated files is skipped.</summary>
    [Fact]
    public void GeneratedFilesAreSkipped()
    {
        string shared = """
            class Shared {
                int Compute(int start) {
                    int result = start + 10;
                    for (int index = 0; index < 100; index++) {
                        result += index * start;
                        if (result > 500) result -= 2;
                    }
                    result = result * 5 - start;
                    return result + start * 3;
                }
            }
            """;
        string root = Path.Combine(Path.GetTempPath(), "AA solution ScannerTests " + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root);
            Directory.CreateDirectory(Path.Combine(root, "A"));
            Directory.CreateDirectory(Path.Combine(root, "B"));
        WriteCsproj(Path.Combine(root, "A", "A.csproj"), "A.cs");
        WriteCsproj(Path.Combine(root, "B", "B.csproj"), "B.g.cs");
        File.WriteAllText(Path.Combine(root, "A", "A.cs"), "class A { " + shared + " }");
        File.WriteAllText(Path.Combine(root, "B", "B.g.cs"), "class B { " + shared + " }");
        File.WriteAllText(Path.Combine(root, "Test.sln"),
@"Microsoft Visual Studio Solution File, Format Version 12.00

Project(""{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}"") = ""A"", ""A\A.csproj"", ""{00000000-0000-0000-0000-000000000000}""
EndProject
Project(""{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}"") = ""B"", ""B\B.csproj"", ""{00000000-0000-0000-0000-000000000001}""
EndProject
Global
  GlobalSection(SolutionConfigurationPlatforms) = preSolution
    Debug|Any CPU = Debug|Any CPU
    Release|Any CPU = Release|Any CPU
  EndGlobalSection
  GlobalSection(ProjectConfigurationPlatforms) = postSolution
    {00000000-0000-0000-0000-000000000000}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
    {00000000-0000-0000-0000-000000000000}.Debug|Any CPU.Build.0 = Debug|Any CPU
    {00000000-0000-0000-0000-000000000000}.Release|Any CPU.ActiveCfg = Release|Any CPU
    {00000000-0000-0000-0000-000000000000}.Release|Any CPU.Build.0 = Release|Any CPU
    {00000000-0000-0000-0000-000000000001}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
    {00000000-0000-0000-0000-000000000001}.Debug|Any CPU.Build.0 = Debug|Any CPU
    {00000000-0000-0000-0000-000000000001}.Release|Any CPU.ActiveCfg = Release|Any CPU
    {00000000-0000-0000-0000-000000000001}.Release|Any CPU.Build.0 = Release|Any CPU
  EndGlobalSection
EndGlobal");
        int failures = RunAndCapture(Path.Combine(root, "Test.sln"), "Release", out _, out _);
        Assert.Equal(0, failures);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    /// <summary>Checks that copies with renamed locals and parameters are detected across projects.</summary>
    [Fact]
    public void RenamedLocalsAndParametersAreDetectedAcrossProjects()
    {
        string method = """
            int Compute(int start) {
                int result = start + 10;
                for (int index = 0; index < 100; index++) {
                    result += index * start;
                    if (result > 500) result -= 2;
                }
                result = result * 5 - start;
                return result + start * 3;
            }
            """;
        string renamed = """
            int Calculate(int input) {
                int sum = input + 10;
                for (int index = 0; index < 100; index++) {
                    sum += index * input;
                    if (sum > 500) sum -= 2;
                }
                sum = sum * 5 - input;
                return sum + input * 3;
            }
            """;
        (string root, string solution) = CreateSolution(new[] { ("A", method), ("B", renamed) });
        try
        {
            int failures = RunAndCapture(solution, "Release", out _, out _);
            Assert.Equal(1, failures);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>Writes a temporary solution with one project for each source.</summary>
    /// <param name="projects">The project names and their source code.</param>
    /// <returns>The root folder and the solution file path.</returns>
    private static (string Root, string Solution) CreateSolution(IEnumerable<(string Name, string Source)> projects)
    {
        string root = Path.Combine(Path.GetTempPath(), "AA solution ScannerTests " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        int index = 0;
        StringBuilder solutionText = new("Microsoft Visual Studio Solution File, Format Version 12.00\n");
        solutionText.Append("# Visual Studio Version 17.0\n");
        var projectGuids = new List<string>();
        foreach ((string name, string source) in projects)
        {
            string folder = Path.Combine(root, name);
            Directory.CreateDirectory(folder);
            WriteCsproj(Path.Combine(folder, name + ".csproj"), name + ".cs");
            File.WriteAllText(Path.Combine(folder, name + ".cs"), "class " + name + " { " + source + " }");
            string guid = $"{{{index:D8}-0000-0000-0000-{index:D12}}}";
            projectGuids.Add(guid);
            solutionText.Append($"Project(\"{{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}}\") = \"{name}\", \"{name}\\{name}.csproj\", \"{guid}\"\n");
            solutionText.Append("EndProject\n");
            index++;
        }
        solutionText.Append("Global\n");
        solutionText.Append("  GlobalSection(SolutionConfigurationPlatforms) = preSolution\n");
        solutionText.Append("    Debug|Any CPU = Debug|Any CPU\n");
        solutionText.Append("    Release|Any CPU = Release|Any CPU\n");
        solutionText.Append("  EndGlobalSection\n");
        solutionText.Append("  GlobalSection(ProjectConfigurationPlatforms) = postSolution\n");
        foreach (string guid in projectGuids)
        {
            solutionText.Append($"    {guid}.Debug|Any CPU.ActiveCfg = Debug|Any CPU\n");
            solutionText.Append($"    {guid}.Debug|Any CPU.Build.0 = Debug|Any CPU\n");
            solutionText.Append($"    {guid}.Release|Any CPU.ActiveCfg = Release|Any CPU\n");
            solutionText.Append($"    {guid}.Release|Any CPU.Build.0 = Release|Any CPU\n");
        }
        solutionText.Append("  EndGlobalSection\n");
        solutionText.Append("EndGlobal\n");
        string solution = Path.Combine(root, "Test.sln");
        File.WriteAllText(solution, solutionText.ToString());
        return (root, solution);
    }

    /// <summary>Runs the scanner while capturing the console.</summary>
    /// <param name="solution">The solution file path.</param>
    /// <param name="configuration">The build configuration.</param>
    /// <param name="stdout">Receives the standard output.</param>
    /// <param name="stderr">Receives the error output.</param>
    /// <returns>The exit code of the scanner.</returns>
    private static int RunAndCapture(string solution, string configuration, out string stdout, out string stderr)
    {
        StringWriter outWriter = new();
        StringWriter errWriter = new();
        TextWriter oldOut = Console.Out;
        TextWriter oldErr = Console.Error;
        Console.SetOut(outWriter);
        Console.SetError(errWriter);
        try
        {
            int result = Scanner.Run(solution, configuration);
            stdout = outWriter.ToString();
            stderr = errWriter.ToString();
            return result;
        }
        finally
        {
            Console.SetOut(oldOut);
            Console.SetError(oldErr);
        }
    }

    /// <summary>Writes a minimal project file that compiles one source item.</summary>
    /// <param name="path">The project file path.</param>
    /// <param name="compileItem">The source file to include.</param>
    private static void WriteCsproj(string path, string compileItem)
    {
        File.WriteAllText(path,
            $$"""
            <Project>
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="{{compileItem}}" />
              </ItemGroup>
            </Project>
            """);
    }
}
