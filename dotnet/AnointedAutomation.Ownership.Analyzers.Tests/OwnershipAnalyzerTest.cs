// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Reflection;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using AnointedAutomation.Ownership.Analyzers;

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
        /// <returns>A task that completes when the test has run.</returns>
        internal static async Task VerifyAnalyzerAsync<TAnalyzer>(string source)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            MetadataReference reference = MetadataReference.CreateFromFile(typeof(AnointedAutomation.Ownership.Owner<>).Assembly.Location);
            test.TestState.AdditionalReferences.Add(reference);

            await test.RunAsync();
        }
    }
}