// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.RangeUsage;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0135 to AA0138 report invalid Range attributes.
    /// </summary>
    public class RangeUsageAnalyzerTests
    {
        /// <summary>Proves a zero step reports AA0135.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task ZeroStep_ReportsAA0135()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method([{|AA0135:Range(0, 10, 0)|}] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<RangeUsageAnalyzer>(source);
        }

        /// <summary>Proves from greater than to with a positive step reports AA0136.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task PositiveStepFromGreaterThanTo_ReportsAA0136()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method([{|AA0136:Range(10, 0, 1)|}] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<RangeUsageAnalyzer>(source);
        }

        /// <summary>Proves from less than to with a negative step reports AA0137.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task NegativeStepFromLessThanTo_ReportsAA0137()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method([{|AA0137:Range(0, 10, -1)|}] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<RangeUsageAnalyzer>(source);
        }

        /// <summary>Proves an incompatible parameter type reports AA0138.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task MismatchedParameterType_ReportsAA0138()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method([{|AA0138:Range(0, 10)|}] string value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<RangeUsageAnalyzer>(source);
        }

        /// <summary>Proves a valid Range reports nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task ValidRange_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method([Range(0, 10, 2)] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<RangeUsageAnalyzer>(source);
        }
    }
}
