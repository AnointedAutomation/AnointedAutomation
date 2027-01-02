// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// The shared harness for the ownership analyzer tests: it runs the analyzer over the source and adds the
    /// Ownership assembly so the real Owner&lt;T&gt; type and attributes resolve by metadata name.
    /// </summary>
    internal static class OwnershipAnalyzerTest
    {
        /// <summary>
        /// Runs the ownership analyzer over a source file and asserts the reported diagnostics.
        /// </summary>
        /// <typeparam name="TAnalyzer">The analyzer under test.</typeparam>
        /// <param name="source">The test source, with <c>{|AA1004:span|}</c> markup for each expected diagnostic.</param>
        /// <param name="referenceOwnership">Whether to add the Ownership assembly reference.</param>
        /// <param name="globalSettings">Optional global analyzer settings, such as the strict option.</param>
        /// <param name="expected">An optional single expected diagnostic used instead of markup.</param>
        /// <returns>A task that completes when the test has run.</returns>
        internal static async Task VerifyAnalyzerAsync<TAnalyzer>(
            string source,
            bool referenceOwnership = true,
            string? globalSettings = null,
            DiagnosticResult? expected = null)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
            {
                TestCode = source,
                ReferenceAssemblies = new ReferenceAssemblies("net10.0", new PackageIdentity("Microsoft.NETCore.App.Ref", "10.0.0"), System.IO.Path.Combine("ref", "net10.0"))
            };

            if (referenceOwnership)
            {
                string ownershipAssemblyPath = typeof(AnointedAutomation.Ownership.Owner<>).Assembly.Location;
                MetadataReference reference = MetadataReference.CreateFromFile(ownershipAssemblyPath);
                test.TestState.AdditionalReferences.Add(reference);
            }

            if (globalSettings != null)
            {
                test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", "is_global = true\n" + globalSettings));
            }

            if (expected != null)
            {
                test.TestState.ExpectedDiagnostics.Add((DiagnosticResult)expected);
            }

            test.SolutionTransforms.Add((solution, projectId) =>
            {
                Project? project = solution.GetProject(projectId);
                if (project == null || !(project.ParseOptions is CSharpParseOptions parseOptions))
                {
                    return solution;
                }

                return solution.WithProjectParseOptions(projectId, parseOptions.WithLanguageVersion(LanguageVersion.Latest));
            });

            await test.RunAsync();
        }
    }
}