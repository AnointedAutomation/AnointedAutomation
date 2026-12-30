// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.DisposeFieldsInTearDown;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0132 reports a disposable field assigned in setup that is not disposed in teardown.
    /// </summary>
    public class DisposeFieldsAndPropertiesInTearDownAnalyzerTests
    {
        /// <summary>Proves an undisposed disposable field reports AA0132.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task UndisposedField_ReportsAA0132()
        {
            string source = @"using System;
using NUnit.Framework;

public sealed class DisposableThing : IDisposable
{
    public void Dispose() { }
}

[TestFixture]
public class Tests
{
    private IDisposable? {|AA0132:field|};

    [SetUp]
    public void SetUp()
    {
        field = new DisposableThing();
    }

    [Test]
    public void Method() { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<DisposeFieldsAndPropertiesInTearDownAnalyzer>(source);
        }

        /// <summary>Proves a disposable field disposed in TearDown reports nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task DisposedField_NoDiagnostic()
        {
            string source = @"using System;
using NUnit.Framework;

public sealed class DisposableThing : IDisposable
{
    public void Dispose() { }
}

[TestFixture]
public class Tests
{
    private IDisposable? field;

    [SetUp]
    public void SetUp()
    {
        field = new DisposableThing();
    }

    [TearDown]
    public void TearDown()
    {
        field?.Dispose();
    }

    [Test]
    public void Method() { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<DisposeFieldsAndPropertiesInTearDownAnalyzer>(source);
        }
    }
}
