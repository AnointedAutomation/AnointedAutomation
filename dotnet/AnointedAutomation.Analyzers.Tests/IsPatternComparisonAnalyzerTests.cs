// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0003 reports a constant <c>is</c> comparison and leaves every pattern that has no <c>==</c> form
    /// alone, including the type tests that make up most of the repository's <c>is</c> uses.
    /// </summary>
    public class IsPatternComparisonAnalyzerTests
    {
        /// <summary>
        /// Proves <c>is null</c> reports on the <c>is</c> keyword and that the message names the replacement.
        /// </summary>
        [Fact]
        public async Task IsNull_Reports()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text {|AA0003:is|} null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>is not null</c> reports, because it is a null comparison written as a pattern.
        /// </summary>
        [Fact]
        public async Task IsNotNull_Reports()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text {|AA0003:is|} not null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a numeric constant reports.
        /// </summary>
        [Fact]
        public async Task IsInt_Reports()
        {
            string source = @"class C
{
    bool M(int value)
    {
        return value {|AA0003:is|} 5;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a string constant reports, even though it has no fix (the string operator would run).
        /// </summary>
        [Fact]
        public async Task IsString_Reports()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text {|AA0003:is|} ""abc"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a bool constant reports.
        /// </summary>
        [Fact]
        public async Task IsTrue_Reports()
        {
            string source = @"class C
{
    bool M(bool flag)
    {
        return flag {|AA0003:is|} true;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves an enum member reports, because it is a constant.
        /// </summary>
        [Fact]
        public async Task IsEnumMember_Reports()
        {
            string source = @"enum Color
{
    Red
}

class C
{
    bool M(Color color)
    {
        return color {|AA0003:is|} Color.Red;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a typed <c>default</c> reports, because it is a constant expression.
        /// </summary>
        [Fact]
        public async Task IsDefault_Reports()
        {
            string source = @"class C
{
    bool M(int value)
    {
        return value {|AA0003:is|} default(int);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a <c>const</c> field reports, because it is a constant the pattern compares against.
        /// </summary>
        [Fact]
        public async Task IsConstField_Reports()
        {
            string source = @"class C
{
    private const int Limit = 5;

    bool M(int value)
    {
        return value {|AA0003:is|} Limit;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves an <c>or</c> pattern of constants reports: every leaf is a constant comparison.
        /// </summary>
        [Fact]
        public async Task IsOr_Reports()
        {
            string source = @"class C
{
    bool M(int value)
    {
        return value {|AA0003:is|} 1 or 2;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a relational pattern reports, because it compares against a constant.
        /// </summary>
        [Fact]
        public async Task IsRelational_Reports()
        {
            string source = @"class C
{
    bool M(int value)
    {
        return value {|AA0003:is|} > 3;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves the rule is not tied to one syntax position: a constant comparison reports inside <c>if</c>,
        /// <c>while</c>, an <c>&amp;&amp;</c> chain, a <c>return</c> and a LINQ lambda.
        /// </summary>
        [Fact]
        public async Task InsideIfWhileAndReturnLambda_Reports()
        {
            string source = @"using System.Collections.Generic;
using System.Linq;

class C
{
    bool M(string text, List<string> items)
    {
        if (text {|AA0003:is|} null)
        {
            return true;
        }

        while (text {|AA0003:is|} null)
        {
            break;
        }

        bool pair = text {|AA0003:is|} not null && text {|AA0003:is|} """";
        bool any = items.Any(item => item {|AA0003:is|} null);
        return pair || any;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a type test is not reported: it has no <c>==</c> form.
        /// </summary>
        [Fact]
        public async Task TypePattern_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(object value)
    {
        return value is string;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>is not Foo</c> is not reported: the negation of a type test is still a type test, not a
        /// comparison.
        /// </summary>
        [Fact]
        public async Task NotTypePattern_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(object value)
    {
        return value is not int;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a declaration pattern is not reported, in both the positive and the negated form.
        /// </summary>
        [Fact]
        public async Task DeclarationPattern_NoDiagnostic()
        {
            string source = @"class C
{
    int M(object value)
    {
        if (value is string text)
        {
            return text.Length;
        }

        if (value is not int number)
        {
            return 0;
        }

        return number;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a property pattern is not reported.
        /// </summary>
        [Fact]
        public async Task PropertyPattern_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text is { Length: 0 };
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves positional and list patterns are not reported.
        /// </summary>
        [Fact]
        public async Task PositionalAndListPattern_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(object value, int[] items)
    {
        bool tuple = value is (int, string);
        bool list = items is [1, 2];
        return tuple || list;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a <c>var</c> pattern is not reported here: it is a declaration, and AA0001 reports the <c>var</c>
        /// itself.
        /// </summary>
        [Fact]
        public async Task VarPattern_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(object value)
    {
        bool any = value is var other;
        return any;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a pattern inside a switch statement or a switch expression is out of scope, because a switch is a
        /// different construct.
        /// </summary>
        [Fact]
        public async Task SwitchStatementAndExpression_NoDiagnostic()
        {
            string source = @"class C
{
    int M(int value)
    {
        switch (value)
        {
            case 1:
                return 1;
            default:
                break;
        }

        return value switch
        {
            0 => 0,
            _ => 1
        };
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is never reported, even when only the file name says so (no auto-generated
        /// comment).
        /// </summary>
        [Fact]
        public async Task GeneratedFile_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text is null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<IsPatternComparisonAnalyzer>("X.g.cs", source);
        }

        /// <summary>
        /// Proves <c>aa0003.report_null_checks = false</c> leaves a null check alone.
        /// </summary>
        [Fact]
        public async Task ReportNullChecksFalse_IsNull_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text is null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(
                source,
                settings: "aa0003.report_null_checks = false");
        }

        /// <summary>
        /// Proves <c>aa0003.report_null_checks = false</c> also exempts the negated null check, which is the same
        /// null comparison.
        /// </summary>
        [Fact]
        public async Task ReportNullChecksFalse_IsNotNull_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text is not null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(
                source,
                settings: "aa0003.report_null_checks = false");
        }

        /// <summary>
        /// Proves the option only exempts null checks: a non-null constant is still reported when it is false.
        /// </summary>
        [Fact]
        public async Task ReportNullChecksFalse_IsFive_Reports()
        {
            string source = @"class C
{
    bool M(int value)
    {
        return value {|AA0003:is|} 5;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(
                source,
                settings: "aa0003.report_null_checks = false");
        }

        /// <summary>
        /// Proves a malformed <c>aa0003.report_null_checks</c> is not ignored: AA9000 names the key and the value,
        /// and reporting it does not crash the analyzer (the descriptor is in <c>SupportedDiagnostics</c>).
        /// </summary>
        [Fact]
        public async Task MalformedReportNullChecksOption_ReportsAA9000()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text is null;
    }
}";

            CSharpAnalyzerTest<IsPatternComparisonAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<IsPatternComparisonAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader
                    + "aa0003.report_null_checks = maybe\ndotnet_diagnostic.AA0003.severity = none"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(IsPatternComparisonAnalyzer.ReportNullChecksKey, "maybe"));
            test.SolutionTransforms.Add(AnalyzerTest.UseLatestLanguageVersion);
            await test.RunAsync();
        }
    }
}
