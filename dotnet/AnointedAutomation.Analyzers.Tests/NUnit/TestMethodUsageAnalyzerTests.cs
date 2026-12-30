// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.TestMethodUsage;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0127 reports a simple test method with parameters that no data source supplies.
    /// </summary>
    public class TestMethodUsageAnalyzerTests
    {
        /// <summary>Proves a plain [Test] method with a parameter reports AA0127 on the attribute.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task SimpleTestWithParameter_ReportsAA0127()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [{|AA0127:Test|}]
    public void Method(int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<SimpleTestMethodUsageAnalyzer>(source);
        }

        /// <summary>Proves a parameter supplied by [Values] reports nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task ParameterSuppliedByValues_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method([Values(1, 2)] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<SimpleTestMethodUsageAnalyzer>(source);
        }

        /// <summary>Proves a TestCase parameterized test reports nothing under AA0127.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task TestCaseTest_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [TestCase(1)]
    public void Method(int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<SimpleTestMethodUsageAnalyzer>(source);
        }
    }
}
