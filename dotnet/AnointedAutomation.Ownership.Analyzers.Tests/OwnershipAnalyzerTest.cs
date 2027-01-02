// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// The shared harness for the ownership analyzer tests.
    /// </summary>
    internal static class OwnershipAnalyzerTest
    {
        internal static async Task VerifyAnalyzerAsync(string source)
        {
            OwnershipAnalyzerTest<TOwnershipAnalyzer> test = new OwnershipAnalyzerTest<TOwnershipAnalyzer>
            {
                TestCode = source
            };
            await test.RunAsync();
        }
    }

    internal class OwnershipAnalyzerTest<TAnalyzer>
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        internal string TestCode { get; set; } = "";

        internal async Task RunAsync()
        {
            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
            {
                TestCode = TestCode
            };

            await test.RunAsync();
        }
    }
}