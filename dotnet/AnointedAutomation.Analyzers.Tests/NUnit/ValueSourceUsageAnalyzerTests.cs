// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Threading.Tasks;
using AnointedAutomation.Analyzers.NUnit.ValueSourceUsage;
using Xunit;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.UseNameofFix;

namespace AnointedAutomation.Analyzers.Tests.NUnit
{
    /// <summary>
    /// Proves AA0121 to AA0125 report the ValueSource string, static, parameter, enumerable and missing-member rules.
    /// </summary>
    public class ValueSourceUsageAnalyzerTests
    {
        /// <summary>Proves a string literal source is reported and the code fix rewrites it to nameof.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task StringLiteral_ReportsAndFixUsesNameof()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    private static readonly int[] Data = new[] { 1 };

    [Test]
    public void Method([ValueSource({|AA0121:""Data""|})] int value) { }
}";
            string fixedSource = source.Replace("{|AA0121:\"Data\"|}", "nameof(Data)");

            await AnalyzerTest.VerifyNUnitCodeFixAsync<ValueSourceUsageAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>Proves nameof of a static enumerable member produces no diagnostic.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task NameofStaticEnumerable_NoDiagnostic()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    private static readonly int[] Data = new[] { 1 };

    [Test]
    public void Method([ValueSource(nameof(Data))] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<ValueSourceUsageAnalyzer>(source);
        }

        /// <summary>Proves a non-static source is reported under AA0122.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task SourceNotStatic_ReportsAA0122()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    private readonly int[] Data = new[] { 1 };

    [Test]
    public void Method([ValueSource({|AA0122:nameof(Data)|})] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<ValueSourceUsageAnalyzer>(source);
        }

        /// <summary>Proves a source method with parameters is reported under AA0123.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task MethodWithParameters_ReportsAA0123()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    private static int[] Data(int count) => new[] { count };

    [Test]
    public void Method([ValueSource({|AA0123:nameof(Data)|})] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<ValueSourceUsageAnalyzer>(source);
        }

        /// <summary>Proves a source that is not enumerable is reported under AA0124.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task SourceNotEnumerable_ReportsAA0124()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    private static readonly int Data = 1;

    [Test]
    public void Method([ValueSource({|AA0124:nameof(Data)|})] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<ValueSourceUsageAnalyzer>(source);
        }

        /// <summary>Proves a source that names no existing member is reported under AA0125.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public async Task MissingMember_ReportsAA0125()
        {
            string source = @"using NUnit.Framework;

public class Tests
{
    [Test]
    public void Method([ValueSource({|AA0125:""Missing""|})] int value) { }
}";

            await AnalyzerTest.VerifyNUnitAnalyzerAsync<ValueSourceUsageAnalyzer>(source);
        }
    }
}
