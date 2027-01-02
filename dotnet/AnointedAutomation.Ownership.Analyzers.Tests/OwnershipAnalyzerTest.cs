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
    /// The shared harness for the ownership analyzer tests.
    /// </summary>
    internal static class OwnershipAnalyzerTest
    {
        internal static async Task VerifyAnalyzerAsync<TAnalyzer>(
            string source,
            bool referenceOwnership = true,
            string? globalSettings = null,
            DiagnosticResult? expected = null,
            bool strict = false)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            if (strict)
            {
                globalSettings = string.IsNullOrWhiteSpace(globalSettings)
                    ? "build_property.AnointedOwnershipStrict = true"
                    : globalSettings + "\nbuild_property.AnointedOwnershipStrict = true";
            }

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
                test.TestState.ExpectedDiagnostics.Add(expected.Value);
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