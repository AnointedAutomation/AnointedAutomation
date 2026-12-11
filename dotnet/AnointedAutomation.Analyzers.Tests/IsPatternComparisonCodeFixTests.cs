// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Threading.Tasks;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.IsPatternComparisonCodeFixProvider;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves the AA0003 code fix turns a single constant pattern into a comparison and keeps the surrounding
    /// expression valid.
    /// </summary>
    public class IsPatternComparisonCodeFixTests
    {
        /// <summary>
        /// Proves <c>is null</c> becomes <c>== null</c>.
        /// </summary>
        [Fact]
        public async Task IsNull_BecomesEquals()
        {
            string source = @"class C
{
    bool M(string? text)
    {
        return text {|AA0003:is|} null;
    }
}";

            string fixedSource = @"class C
{
    bool M(string? text)
    {
        return text == null;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves <c>is not null</c> becomes <c>!= null</c>.
        /// </summary>
        [Fact]
        public async Task IsNotNull_BecomesNotEquals()
        {
            string source = @"class C
{
    bool M(string? text)
    {
        return text {|AA0003:is|} not null;
    }
}";

            string fixedSource = @"class C
{
    bool M(string? text)
    {
        return text != null;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves a numeric constant becomes an equality check.
        /// </summary>
        [Fact]
        public async Task IsNumber_BecomesEquals()
        {
            string source = @"class C
{
    bool M(int value)
    {
        return value {|AA0003:is|} 5;
    }
}";

            string fixedSource = @"class C
{
    bool M(int value)
    {
        return value == 5;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves a negated string constant becomes an inequality check.
        /// </summary>
        [Fact]
        public async Task IsNotString_BecomesNotEquals()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text {|AA0003:is|} not ""a"";
    }
}";

            string fixedSource = @"class C
{
    bool M(string text)
    {
        return text != ""a"";
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves a nullable value type keeps working: <c>int?</c> compares to <c>null</c> with <c>==</c>.
        /// </summary>
        [Fact]
        public async Task NullableValueType_BecomesEquals()
        {
            string source = @"class C
{
    bool M(int? value)
    {
        return value {|AA0003:is|} null;
    }
}";

            string fixedSource = @"class C
{
    bool M(int? value)
    {
        return value == null;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the fix composes inside a boolean chain and that the batch fixer rewrites both patterns.
        /// </summary>
        [Fact]
        public async Task BooleanChain_IsRewrittenInOnePass()
        {
            string source = @"class C
{
    bool M(string? text, int value)
    {
        return text {|AA0003:is|} not null && value {|AA0003:is|} 1;
    }
}";

            string fixedSource = @"class C
{
    bool M(string? text, int value)
    {
        return text != null && value == 1;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<IsPatternComparisonAnalyzer, CodeFix>(source, fixedSource);
        }
    }
}
