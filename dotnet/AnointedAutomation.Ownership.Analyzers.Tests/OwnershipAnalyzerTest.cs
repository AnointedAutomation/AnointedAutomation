// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// The shared harness for the ownership analyzer tests: the Ownership assembly as a reference, the latest
    /// language version, optional global analyzer options and explicit expected diagnostics.
    /// </summary>
    internal static class OwnershipAnalyzerTest
    {
        internal const string GlobalConfigHeader = "is_global = true\n";

        /// <summary>
        /// Runs the ownership analyzer over a source file and asserts the reported diagnostics.
        /// </summary>
        /// <param name="source">The test source, with optional <c>{|AA10xx:token|}</c> markup.</param>
        /// <param name="globalSettings">The global options below <c>is_global = true</c>, or null.</param>
        /// <param name="expected">Diagnostics asserted without source markup, for example compilation-level errors.</param>
        /// <returns>A task that completes when the test has run.</returns>
        internal static async Task VerifyAnalyzerAsync(
            string source,
            string? globalSettings = null,
            params DiagnosticResult[] expected)
        {
            CSharpAnalyzerTest<OwnershipAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<OwnershipAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            test.TestState.ReferenceAssemblies = new ReferenceAssemblies("net10.0");
            foreach (string path in ((string)(AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")
                ?? throw new InvalidOperationException("No trusted platform assemblies are available."))).Split(Path.PathSeparator))
            {
                test.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(path));
            }

            test.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(typeof(Owner<>).Assembly.Location));
            if (globalSettings != null)
            {
                test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", GlobalConfigHeader + globalSettings));
            }

            test.ExpectedDiagnostics.AddRange(expected);
            test.SolutionTransforms.Add((solution, projectId) =>
            {
                Project project = solution.GetProject(projectId)
                    ?? throw new InvalidOperationException("Project " + projectId + " was not found.");
                if (!(project.ParseOptions is CSharpParseOptions parseOptions))
                {
                    return solution;
                }

                return solution.WithProjectParseOptions(projectId, parseOptions.WithLanguageVersion(LanguageVersion.Latest));
            });

            await test.RunAsync();
        }
    }
}
