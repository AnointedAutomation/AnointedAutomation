// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Ownership.Analyzers;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// The shared harness for the ownership analyzer tests.
    /// </summary>
    internal static class OwnershipAnalyzerTest
    {
        internal static async Task VerifyAnalyzerAsync<TAnalyzer>(string source)
            where TAnalyzer : DiagnosticAnalyzer, new()
        {
            CSharpAnalyzerTest<TAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            // Add reference to the Ownership assembly so Owner<T> is available
            var ownershipAssemblyPath = typeof(AnointedAutomation.Ownership.Owner<>).Assembly.Location;
            var reference = MetadataReference.CreateFromFile(ownershipAssemblyPath);
            test.TestState.AdditionalReferences.Add(reference);

            await test.RunAsync();
        }
    }
}