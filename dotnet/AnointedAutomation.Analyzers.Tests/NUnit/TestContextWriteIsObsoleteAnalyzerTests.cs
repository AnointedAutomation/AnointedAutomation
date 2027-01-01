// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.TestContextWriteIsObsolete;
using Xunit;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.TestContextWriteIsObsoleteCodeFix;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0133 reports static TestContext.Write calls and the code fix routes them through Out.
    /// </summary>
    public class TestContextWriteIsObsoleteAnalyzerTests
    {
        /// <summary>Proves a direct TestContext.WriteLine call reports AA0133 and the fix adds Out.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task DirectWrite_ReportsAndFixUsesOut()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method()
    {
        {|AA0133:TestContext.WriteLine(""x"")|};
    }
}";
            string fixedSource = source.Replace("TestContext.WriteLine", "TestContext.Out.WriteLine").Replace("{|AA0133:", string.Empty).Replace("|}", string.Empty);

            await AnalyzerTest.VerifyNUnitCodeFixAsync<TestContextWriteIsObsoleteAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>Proves a write through TestContext.Out reports nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task OutWrite_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method()
    {
        TestContext.Out.WriteLine(""x"");
    }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<TestContextWriteIsObsoleteAnalyzer>(source);
        }
    }
}
