// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.ValueSourceUsage;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves the NUnit rule set stays quiet when the compilation has no NUnit.framework reference.
    /// </summary>
    public class NUnitScopeTests
    {
        /// <summary>
        /// Proves code that would trigger the first NUnit rule (AA0121) reports nothing when NUnit is absent.
        /// </summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task NoNUnitReference_NoDiagnostics_AA0121()
        {
            string source = @"using System;

public sealed class ValueSourceAttribute : Attribute
{
    public ValueSourceAttribute(string name) { }
}

public sealed class TestAttribute : Attribute { }

public class Sample
{
    private static readonly int[] Data = new[] { 1 };

    [Test]
    public void Method([ValueSource(""Data"")] int value) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ValueSourceUsageAnalyzer>(source);
        }
    }
}
