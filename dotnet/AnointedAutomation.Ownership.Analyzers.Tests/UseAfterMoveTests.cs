// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for AA1001 descriptors and clean-build fixtures for the use-after-move patterns.
    /// </summary>
    public class UseAfterMoveTests
    {
        /// <summary>
        /// Proves reassigning an owner gives it a fresh live state and builds cleanly.
        /// </summary>
        [Fact]
        public async Task ReassignAfterMove_Clean()
        {
            string source = @"
using AnointedAutomation.Ownership;

sealed class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), _ => { });
        Owner<Foo> b = a.Move();
        System.Console.WriteLine(b.IsLive);
        a = Owner<Foo>.Create(() => new Foo(), _ => { });
        Foo x = a.Value;
        System.Console.WriteLine(x);
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        /// <summary>
        /// Proves using the successor returned by Move() is a clean build with no AA1001 diagnostic.
        /// </summary>
        [Fact]
        public async Task Successor_Clean()
        {
            string source = @"
using AnointedAutomation.Ownership;

sealed class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), _ => { });
        Owner<Foo> b = a.Move();
        Foo x = b.Value;
        System.Console.WriteLine(x);
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        /// <summary>
        /// Proves the analyzer advertises AA1000 and AA1001 in the ownership category with warning severity.
        /// </summary>
        [Fact]
        public void SupportedDiagnostics_ContainsAA1000AndAA1001()
        {
            DiagnosticDescriptor[] descriptors = new OwnershipAnalyzer().SupportedDiagnostics.ToArray();

            Assert.Equal(2, descriptors.Length);
            Assert.Contains(descriptors, d =>
                string.Equals(d.Id, "AA1000", StringComparison.Ordinal)
                && string.Equals(d.Category, "AnointedAutomation.Ownership", StringComparison.Ordinal)
                && d.DefaultSeverity == DiagnosticSeverity.Warning);
            Assert.Contains(descriptors, d =>
                string.Equals(d.Id, "AA1001", StringComparison.Ordinal)
                && string.Equals(d.Category, "AnointedAutomation.Ownership", StringComparison.Ordinal)
                && d.DefaultSeverity == DiagnosticSeverity.Warning);
        }
    }
}
