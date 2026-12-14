// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Threading.Tasks;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.StringEqualityCodeFixProvider;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves the AA0002 code fix produces a null-safe <c>string.Equals</c> call with the configured comparison, and
    /// keeps the surrounding expression valid.
    /// </summary>
    public class StringEqualityCodeFixTests
    {
        /// <summary>
        /// Proves <c>==</c> becomes <c>string.Equals(a, b, StringComparison.Ordinal)</c> and shortens the namespace
        /// when <c>using System;</c> is present.
        /// </summary>
        [Fact]
        public async Task Equals_IsRewritten()
        {
            string source = @"using System;

class C
{
    bool M(string a, string b)
    {
        return a {|AA0002:==|} b;
    }
}";

            string fixedSource = @"using System;

class C
{
    bool M(string a, string b)
    {
        return string.Equals(a, b, StringComparison.Ordinal);
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<StringEqualityAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves <c>!=</c> becomes the negation of the same call.
        /// </summary>
        [Fact]
        public async Task NotEquals_IsNegated()
        {
            string source = @"using System;

class C
{
    bool M(string a, string b)
    {
        return a {|AA0002:!=|} b;
    }
}";

            string fixedSource = @"using System;

class C
{
    bool M(string a, string b)
    {
        return !string.Equals(a, b, StringComparison.Ordinal);
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<StringEqualityAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves a missing <c>using System;</c> produces the qualified <c>System.StringComparison</c>.
        /// </summary>
        [Fact]
        public async Task MissingUsing_ProducesTheQualifiedEnum()
        {
            string source = @"class C
{
    bool M(string a, string b)
    {
        return a {|AA0002:==|} b;
    }
}";

            string fixedSource = @"class C
{
    bool M(string a, string b)
    {
        return string.Equals(a, b, System.StringComparison.Ordinal);
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<StringEqualityAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the configured comparison is used by the fix.
        /// </summary>
        [Fact]
        public async Task ConfiguredComparison_IsUsed()
        {
            string source = @"using System;

class C
{
    bool M(string a, string b)
    {
        return a {|AA0002:==|} b;
    }
}";

            string fixedSource = @"using System;

class C
{
    bool M(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<StringEqualityAnalyzer, CodeFix>(
                source,
                fixedSource,
                settings: "aa0002.default_comparison = OrdinalIgnoreCase");
        }

        /// <summary>
        /// Proves the fix stays valid inside a larger boolean expression.
        /// </summary>
        [Fact]
        public async Task InsideBooleanExpression_StaysValid()
        {
            string source = @"using System;

class C
{
    bool M(string a, string b, bool flag)
    {
        return flag && a {|AA0002:==|} b;
    }
}";

            string fixedSource = @"using System;

class C
{
    bool M(string a, string b, bool flag)
    {
        return flag && string.Equals(a, b, StringComparison.Ordinal);
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<StringEqualityAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the negation composes under an existing <c>!</c> without changing the meaning.
        /// </summary>
        [Fact]
        public async Task UnderNegation_StaysValid()
        {
            string source = @"using System;

class C
{
    bool M(string a, string b)
    {
        return !(a {|AA0002:==|} b);
    }
}";

            string fixedSource = @"using System;

class C
{
    bool M(string a, string b)
    {
        return !(string.Equals(a, b, StringComparison.Ordinal));
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<StringEqualityAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the batch fixer rewrites several comparisons in one pass.
        /// </summary>
        [Fact]
        public async Task SeveralComparisons_AreAllRewritten()
        {
            string source = @"using System;

class C
{
    bool M(string a, string b)
    {
        bool first = a {|AA0002:==|} b;
        bool second = a {|AA0002:!=|} ""x"";
        return first && second;
    }
}";

            string fixedSource = @"using System;

class C
{
    bool M(string a, string b)
    {
        bool first = string.Equals(a, b, StringComparison.Ordinal);
        bool second = !string.Equals(a, ""x"", StringComparison.Ordinal);
        return first && second;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<StringEqualityAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the fix works inside an interpolated string, where the comparison is an expression hole.
        /// </summary>
        [Fact]
        public async Task InsideInterpolation_Fixes()
        {
            string source = @"using System;

class C
{
    string M(string a, string b)
    {
        return $""equal: {a {|AA0002:==|} b}"";
    }
}";

            string fixedSource = @"using System;

class C
{
    string M(string a, string b)
    {
        return $""equal: {string.Equals(a, b, StringComparison.Ordinal)}"";
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<StringEqualityAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the Fix All provider rewrites three comparisons in one batch pass.
        /// </summary>
        [Fact]
        public async Task FixAll_ThreeComparisons_AllFixed()
        {
            string source = @"using System;

class C
{
    bool M(string a, string b)
    {
        bool first = a {|AA0002:==|} b;
        bool second = a {|AA0002:!=|} ""x"";
        bool third = string.Empty {|AA0002:==|} a;
        return first && second && third;
    }
}";

            string fixedSource = @"using System;

class C
{
    bool M(string a, string b)
    {
        bool first = string.Equals(a, b, StringComparison.Ordinal);
        bool second = !string.Equals(a, ""x"", StringComparison.Ordinal);
        bool third = string.Equals(string.Empty, a, StringComparison.Ordinal);
        return first && second && third;
    }
}";

            await AnalyzerTest.VerifyFixAllAsync<StringEqualityAnalyzer, CodeFix>(source, fixedSource);
        }
    }
}
