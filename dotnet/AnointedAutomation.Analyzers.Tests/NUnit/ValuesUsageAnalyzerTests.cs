// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.ValuesUsage;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0131 reports Values arguments that cannot convert to the parameter type.
    /// </summary>
    public class ValuesUsageAnalyzerTests
    {
        /// <summary>Proves a string argument for an int parameter reports AA0131.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task WrongArgumentType_ReportsAA0131()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method([Values({|AA0131:""abc""|})] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<ValuesUsageAnalyzer>(source);
        }

        /// <summary>Proves matching argument types report nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task MatchingArgumentTypes_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method([Values(1, 2)] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<ValuesUsageAnalyzer>(source);
        }
    }
}
