// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.TestFixtureShouldBeAbstract;
using Xunit;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.TestFixtureShouldBeAbstractCodeFix;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0134 reports a non-abstract base test fixture and the code fix adds abstract.
    /// </summary>
    public class TestFixtureShouldBeAbstractAnalyzerTests
    {
        /// <summary>Proves a base fixture reports AA0134 and the code fix makes it abstract.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task BaseFixtureNotAbstract_ReportsAndFixAddsAbstract()
        {
            string source = @"using NUnit.Framework;

public class {|AA0134:BaseFixture|}
{
    [Test]
    public void BaseMethod() { }
}

public class DerivedFixture : BaseFixture
{
}";
            string fixedSource = source.Replace("public class {|AA0134:BaseFixture|}", "public abstract class BaseFixture");

            await AnalyzerTest.VerifyNUnitCodeFixAsync<TestFixtureShouldBeAbstractAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>Proves an abstract base fixture reports nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task AbstractBaseFixture_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

public abstract class BaseFixture
{
    [Test]
    public void BaseMethod() { }
}

public class DerivedFixture : BaseFixture
{
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<TestFixtureShouldBeAbstractAnalyzer>(source);
        }
    }
}
