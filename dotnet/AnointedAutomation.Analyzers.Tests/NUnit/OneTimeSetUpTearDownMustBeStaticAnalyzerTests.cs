// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.OneTimeSetUpTearDownMustBeStatic;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0139 reports non-static one-time setup and teardown methods with InstancePerTestCase.
    /// </summary>
    public class OneTimeSetUpTearDownMustBeStaticAnalyzerTests
    {
        /// <summary>Proves a non-static OneTimeSetUp method reports AA0139.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task NonStaticOneTimeSetUp_ReportsAA0139()
        {
            string source = @"using NUnit.Framework;

[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class Tests
{
    [OneTimeSetUp]
    public void {|AA0139:SetUp|}() { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<OneTimeSetUpTearDownMustBeStaticAnalyzer>(source);
        }

        /// <summary>Proves a non-static OneTimeTearDown method reports AA0139.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task NonStaticOneTimeTearDown_ReportsAA0139()
        {
            string source = @"using NUnit.Framework;

[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class Tests
{
    [OneTimeTearDown]
    public void {|AA0139:TearDown|}() { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<OneTimeSetUpTearDownMustBeStaticAnalyzer>(source);
        }

        /// <summary>Proves static one-time methods and default lifecycle report nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task StaticOrDefaultLifecycle_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class InstancePerTestTests
{
    [OneTimeSetUp]
    public static void SetUp() { }
}

public class DefaultLifecycleTests
{
    [OneTimeSetUp]
    public void SetUp() { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<OneTimeSetUpTearDownMustBeStaticAnalyzer>(source);
        }
    }
}
