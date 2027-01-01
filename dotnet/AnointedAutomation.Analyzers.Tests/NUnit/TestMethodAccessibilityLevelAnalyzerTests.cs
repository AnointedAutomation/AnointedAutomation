// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.TestMethodAccessibilityLevel;
using Xunit;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.TestMethodAccessibilityLevelCodeFix;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0126 reports non-public test and setup/teardown methods, and the code fix makes them public.
    /// </summary>
    public class TestMethodAccessibilityLevelAnalyzerTests
    {
        /// <summary>Proves a private test method is reported and the code fix makes it public.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task NonPublicTest_ReportsAndFixMakesPublic()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    private void {|AA0126:Method|}() { }
}";
            string fixedSource = source.Replace("private void {|AA0126:Method|}()", "public void Method()");

            await AnalyzerTest.VerifyNUnitCodeFixAsync<TestMethodAccessibilityLevelAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>Proves a private setup method is reported under AA0126.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task PrivateSetUp_ReportsAA0126()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [SetUp]
    private void {|AA0126:SetUp|}() { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<TestMethodAccessibilityLevelAnalyzer>(source);
        }

        /// <summary>Proves a public test method and a protected setup method report nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task PublicTestAndProtectedSetUp_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [SetUp]
    protected void SetUp() { }

    [Test]
    public void Method() { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<TestMethodAccessibilityLevelAnalyzer>(source);
        }
    }
}
