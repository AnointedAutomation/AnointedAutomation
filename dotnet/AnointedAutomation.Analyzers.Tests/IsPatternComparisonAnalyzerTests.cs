// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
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
        /// Proves <c>is null</c> reports on the <c>is</c> keyword.
        /// </summary>
        [Fact]
        public async Task IsNull_Reports()
        {
            string source = @"class C
{
    bool M(string? text)
    {
        return text {|AA0003:is|} null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>is not null</c> reports with the <c>!=</c> form in its message.
        /// </summary>
        [Fact]
        public async Task IsNotNull_Reports()
        {
            string source = @"class C
{
    bool M(string? text)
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
        public async Task IsNumber_Reports()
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
        /// Proves a string constant reports.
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
        /// Proves an <c>or</c> pattern of constants reports.
        /// </summary>
        [Fact]
        public async Task IsOneOrTwo_Reports()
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
        public async Task IsGreaterThan_Reports()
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
        /// Proves a constant comparison inside a lambda reports.
        /// </summary>
        [Fact]
        public async Task InsideLambda_Reports()
        {
            string source = @"using System.Collections.Generic;
using System.Linq;

class C
{
    IEnumerable<string> M(List<string> items)
    {
        return items.Where(item => item {|AA0003:is|} null);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a type test is not reported: it has no <c>==</c> form.
        /// </summary>
        [Fact]
        public async Task TypeTest_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(object value)
    {
        return value is string || value is not int;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a declaration pattern is not reported.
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
        /// Proves property, positional, list and var patterns are not reported.
        /// </summary>
        [Fact]
        public async Task OtherPatterns_NoDiagnostic()
        {
            string source = @"using System;

class C
{
    bool M(object value, int[] items)
    {
        bool property = value is { };
        bool tuple = value is (int, string);
        bool list = items is [1, 2];
        bool any = value is var other;
        return property || tuple || list || any;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a pattern inside a switch statement is out of scope, because a switch is a different construct.
        /// </summary>
        [Fact]
        public async Task SwitchStatement_NoDiagnostic()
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
                return 0;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves the null-check report can be turned off while other constants are still reported.
        /// </summary>
        [Fact]
        public async Task NullChecksOff_OnlyReportsOtherConstants()
        {
            string expected = @"class C
{
    bool M(int? value, string? text)
    {
        return value is null || text is null || value {|AA0003:is|} 5;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IsPatternComparisonAnalyzer>(
                expected,
                settings: "aa0003.report_null_checks = false");
        }
    }
}
