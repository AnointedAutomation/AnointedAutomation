// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for the strict option handling.
    /// </summary>
    public class StrictOptionTests
    {
        /// <summary>
        /// Malformed strict value reports AA1000 once.
        /// </summary>
        [Fact]
        public async Task MalformedStrictValue_ReportsAA1000Once()
        {
            string source = @"
class Test
{
    void M()
    {
        int x = 1;
    }
}
";
            DiagnosticResult expected = new DiagnosticResult("AA1000", DiagnosticSeverity.Error)
                .WithArguments("build_property.AnointedOwnershipStrict has the value 'maybe'; use true or false.");

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(
                source,
                globalSettings: "build_property.AnointedOwnershipStrict = maybe",
                expected: expected);
        }

        /// <summary>
        /// No ownership reference means no diagnostics.
        /// </summary>
        [Fact]
        public async Task NoOwnershipReference_NoDiagnostics()
        {
            string source = @"
class Test
{
    void M()
    {
        int x = 1;
        int y = x + 1;
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync<OwnershipAnalyzer>(
                source,
                referenceOwnership: false,
                globalSettings: "build_property.AnointedOwnershipStrict = maybe");
        }
    }
}
