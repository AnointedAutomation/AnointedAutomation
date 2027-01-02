// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for the strict build option and its AA1000 configuration error.
    /// </summary>
    public class StrictOptionTests
    {
        private const string Source = @"class Test
{
    void M()
    {
        int x = 1;
        System.Console.WriteLine(x + 1);
    }
}";

        /// <summary>
        /// Proves a malformed strict value is not ignored: AA1000 names the bad value and is reported once.
        /// </summary>
        [Fact]
        public async Task MalformedStrictValue_ReportsAA1000Once()
        {
            DiagnosticResult expected = new DiagnosticResult("AA1000", DiagnosticSeverity.Warning)
                .WithArguments("maybe");

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(
                Source,
                OwnershipAnalyzer.StrictKey + " = maybe",
                expected);
        }

        /// <summary>
        /// Proves any recognized boolean value and an unset option keep standard mode with no AA1000 diagnostic.
        /// </summary>
        /// <param name="setting">The global option line, or null when unset.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("true")]
        [InlineData("false")]
        [InlineData("TRUE")]
        [InlineData("False")]
        public async Task RecognizedStrictValue_NoDiagnostic(string? setting)
        {
            string? globalSettings = setting == null ? null : OwnershipAnalyzer.StrictKey + " = " + setting;

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(Source, globalSettings);
        }

        /// <summary>
        /// Proves the strict option key is the build property exposed by the package props file.
        /// </summary>
        [Fact]
        public void StrictKey_IsTheCompilerVisibleBuildProperty()
        {
            string props = System.IO.File.ReadAllText("package-metadata/AnointedAutomation.Ownership.Analyzers.props");

            Assert.Equal("build_property.AnointedOwnershipStrict", OwnershipAnalyzer.StrictKey);
            Assert.Contains("<CompilerVisibleProperty Include=\"AnointedOwnershipStrict\" />", props);
            Assert.Contains("$(AnointedOwnershipStrict)' == 'true'", props);
        }
    }
}
