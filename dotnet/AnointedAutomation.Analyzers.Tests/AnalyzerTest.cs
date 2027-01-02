// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// The shared harness for the analyzer and code-fix tests: latest language version, an optional .editorconfig
    /// section and an optional assembly name.
    /// </summary>
    internal static class AnalyzerTest
    {
        internal const string EditorConfigHeader = "root = true\n[*.cs]\n";

        internal static Solution UseLatestLanguageVersion(Solution solution, ProjectId projectId)
        {
            Project? project = solution.GetProject(projectId);
            if (project == null || !(project.ParseOptions is CSharpParseOptions parseOptions))
            {
                return solution;
            }

            return solution.WithProjectParseOptions(projectId, parseOptions.WithLanguageVersion(LanguageVersion.Latest));
        }

        /// <summary>
        /// Runs an analyzer over a source file and asserts the reported diagnostics.
        /// </summary>
        /// <typeparam name="TAnalyzer">The analyzer under test.</typeparam>
        /// <param name="source">The test source, with <c>{|AA000N:token|}</c> markup for each expected diagnostic.</param>
        /// <param name="settings">The .editorconfig keys below <c>[*.cs]</c>, or null.</param>
        /// <param name="assemblyName">The assembly name, or null for the default test assembly.</param>
        /// <returns>A task that completes when the test has run.</returns>
        internal static async Task VerifyAnalyzerAsync<TAnalyzer>(string source, string? settings = null, string? assemblyName = null)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            Configure(test, settings, assemblyName, globalSettings: null);
            await test.RunAsync();
        }

        /// <summary>
        /// Runs an analyzer over a named source file. The name matters for the generated-code guard, which reads the
        /// tree path.
        /// </summary>
        /// <typeparam name="TAnalyzer">The analyzer under test.</typeparam>
        /// <param name="fileName">The file name of the source, for example <c>X.g.cs</c>.</param>
        /// <param name="source">The test source with markup.</param>
        /// <returns>A task that completes when the test has run.</returns>
        internal static async Task VerifyAnalyzerInFileAsync<TAnalyzer>(string fileName, string source)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>();
            test.TestState.Sources.Add((fileName, source));
            Configure(test, settings: null, assemblyName: null, globalSettings: null);
            await test.RunAsync();
        }

        /// <summary>
        /// Runs an analyzer over a source file with global analyzer options (a .globalconfig file), which is how
        /// <c>build_property.IsTestProject</c> reaches an analyzer.
        /// </summary>
        /// <typeparam name="TAnalyzer">The analyzer under test.</typeparam>
        /// <param name="source">The test source with markup.</param>
        /// <param name="globalSettings">The global options, one <c>key = value</c> per line.</param>
        /// <returns>A task that completes when the test has run.</returns>
        internal static async Task VerifyAnalyzerWithGlobalConfigAsync<TAnalyzer>(string source, string globalSettings)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", "is_global = true\n" + globalSettings));
            await VerifyAsync(test, UseLatestLanguageVersion);
        }

        /// <summary>Apply the fixture's solution transform before Roslyn verifies diagnostics and fixes.</summary>
        internal static Task VerifyAsync(
            AnalyzerTest<DefaultVerifier> test,
            System.Func<Solution, ProjectId, Solution> transform)
        {
            test.SolutionTransforms.Add(transform);
            return test.RunAsync();
        }

        /// <summary>
        /// Runs an analyzer and its code fix over a source file and asserts the fixed source.
        /// </summary>
        /// <typeparam name="TAnalyzer">The analyzer under test.</typeparam>
        /// <typeparam name="TCodeFix">The code-fix provider under test.</typeparam>
        /// <param name="source">The test source with markup.</param>
        /// <param name="fixedSource">The source after the fix.</param>
        /// <param name="settings">The .editorconfig keys below <c>[*.cs]</c>, or null.</param>
        /// <returns>A task that completes when the test has run.</returns>
        internal static async Task VerifyCodeFixAsync<TAnalyzer, TCodeFix>(string source, string fixedSource, string? settings = null)
            where TAnalyzer : DiagnosticAnalyzer, new()
            where TCodeFix : CodeFixProvider, new()
        {
            CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> test = new CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier>
            {
                TestCode = source,
                FixedCode = fixedSource
            };

            Configure(test, settings, assemblyName: null, globalSettings: null);
            await test.RunAsync();
        }

        /// <summary>
        /// Runs an analyzer and its code fix through the Fix All provider, asserting one batch pass produces the
        /// expected source.
        /// </summary>
        /// <typeparam name="TAnalyzer">The analyzer under test.</typeparam>
        /// <typeparam name="TCodeFix">The code-fix provider under test.</typeparam>
        /// <param name="source">The test source with markup.</param>
        /// <param name="fixedSource">The source after the batch fix.</param>
        /// <returns>A task that completes when the test has run.</returns>
        internal static async Task VerifyFixAllAsync<TAnalyzer, TCodeFix>(string source, string fixedSource)
            where TAnalyzer : DiagnosticAnalyzer, new()
            where TCodeFix : CodeFixProvider, new()
        {
            CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier> test = new CSharpCodeFixTest<TAnalyzer, TCodeFix, DefaultVerifier>
            {
                TestCode = source,
                FixedCode = fixedSource,
                BatchFixedCode = fixedSource
            };

            Configure(test, settings: null, assemblyName: null, globalSettings: null);
            await test.RunAsync();
        }

        private static void Configure<TVerifier>(
            AnalyzerTest<TVerifier> test,
            string? settings,
            string? assemblyName,
            string? globalSettings)
            where TVerifier : IVerifier, new()
        {
            if (settings != null)
            {
                test.TestState.AnalyzerConfigFiles.Add(("/.editorconfig", EditorConfigHeader + settings));
            }

            if (globalSettings != null)
            {
                test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", "is_global = true\n" + globalSettings));
            }

            if (assemblyName != null)
            {
                test.SolutionTransforms.Add((solution, projectId) => solution.WithProjectAssemblyName(projectId, assemblyName));
            }

            test.SolutionTransforms.Add(UseLatestLanguageVersion);

            // Test snippets compile against an older reference-assembly set whose core library does not contain
            // System.Threading.Tasks.Task or System.Threading.Lock. Append the runtime's net10
            // System.Private.CoreLib (which contains object, Task and Lock) so the snippets used by the
            // UseLockType and UnnecessaryAsync tests compile. It is appended after the default references so
            // existing type binding is unchanged; Task and Lock resolve from the appended core lib.
            test.SolutionTransforms.Add((solution, projectId) =>
            {
                string dir = "/usr/share/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.16/ref/net10.0";
                var refs = Directory.GetFiles(dir, "*.dll").Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToArray();
                return solution.WithProjectMetadataReferences(projectId, refs);
            });
        }

        internal static (int StartLine, int StartColumn, int EndLine, int EndColumn) SpanOf(string source, string text)
        {
            int index = source.IndexOf(text, StringComparison.Ordinal);
            if (index < 0)
            {
                throw new ArgumentException("Text was not found in the source.", nameof(text));
            }

            int line = 0;
            int column = 0;
            for (int i = 0; i < index; i++)
            {
                if (source[i] == '\n')
                {
                    line++;
                    column = 0;
                }
                else
                {
                    column++;
                }
            }

            return (line, column, line, column + text.Length);
        }

        internal static async Task<bool> VerifyAnalyzerWithMessageAsync<TAnalyzer>(string id, string source, string text, string message)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
            {
                TestCode = source,
            };

            Configure(test, settings: null, assemblyName: null, globalSettings: null);
            (int startLine, int startColumn, int endLine, int endColumn) = SpanOf(source, text);
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(id, DiagnosticSeverity.Error).WithSpan(startLine, startColumn, endLine, endColumn).WithMessage(message));
            await test.RunAsync();
            return true;
        }
    }
}
