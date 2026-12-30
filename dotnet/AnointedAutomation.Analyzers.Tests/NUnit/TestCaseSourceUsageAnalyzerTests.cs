// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.TestCaseSourceUsage;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0129 and AA0130 report TestCaseSource count and type mismatches.
    /// </summary>
    public class TestCaseSourceUsageAnalyzerTests
    {
        /// <summary>Proves a source with parameters for a parameterless test reports AA0129.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task ParameterCountMismatch_ReportsAA0129()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    private static readonly object[] Data = new object[] { 1 };

    [TestCaseSource({|AA0129:nameof(Data)|})]
    public void Method() { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<TestCaseSourceUsageAnalyzer>(source);
        }

        /// <summary>Proves a source whose element type cannot match the parameter reports AA0130.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task ParameterTypeMismatch_ReportsAA0130()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    private static readonly int[] Data = new[] { 1 };

    [TestCaseSource({|AA0130:nameof(Data)|})]
    public void Method(string value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<TestCaseSourceUsageAnalyzer>(source);
        }

        /// <summary>Proves a matching source reports nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task MatchingSource_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    private static readonly int[] Data = new[] { 1 };

    [TestCaseSource(nameof(Data))]
    public void Method(int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<TestCaseSourceUsageAnalyzer>(source);
        }
    }
}
