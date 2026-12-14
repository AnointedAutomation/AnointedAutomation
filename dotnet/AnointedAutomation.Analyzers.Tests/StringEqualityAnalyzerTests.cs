// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0002 reports only real string comparisons: not null checks, not reference comparisons, not char or
    /// int comparisons, and not an expression tree that a LINQ provider has to translate.
    /// </summary>
    public class StringEqualityAnalyzerTests
    {
        /// <summary>
        /// Proves <c>==</c> between two string variables reports on the operator token.
        /// </summary>
        [Fact]
        public async Task EqualsBetweenStrings_Reports()
        {
            string source = @"class C
{
    bool M(string a, string b)
    {
        return a {|AA0002:==|} b;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>!=</c> reports too, with the same message.
        /// </summary>
        [Fact]
        public async Task NotEqualsBetweenStrings_Reports()
        {
            string source = @"class C
{
    bool M(string a, string b)
    {
        return a {|AA0002:!=|} b;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a string literal on the right reports.
        /// </summary>
        [Fact]
        public async Task StringLiteralOnTheRight_Reports()
        {
            string source = @"class C
{
    bool M(string name)
    {
        return name {|AA0002:==|} ""x"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a string literal on the left reports, the operand order the regex reference could miss.
        /// </summary>
        [Fact]
        public async Task StringLiteralOnTheLeft_Reports()
        {
            string source = @"class C
{
    bool M(string name)
    {
        return ""x"" {|AA0002:==|} name;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a comparison against <c>string.Empty</c> reports.
        /// </summary>
        [Fact]
        public async Task StringEmpty_Reports()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text {|AA0002:==|} string.Empty;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a comparison against a <c>const string</c> reports, because it is a string value at run time.
        /// </summary>
        [Fact]
        public async Task ConstString_Reports()
        {
            string source = @"class C
{
    private const string Expected = ""x"";

    bool M(string text)
    {
        return text {|AA0002:==|} Expected;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a comparison nested in a larger boolean expression and in a conditional still reports.
        /// </summary>
        [Fact]
        public async Task NestedComparison_Reports()
        {
            string source = @"class C
{
    bool M(string a, string b, bool flag)
    {
        bool both = a {|AA0002:==|} b && flag;
        return both ? a {|AA0002:!=|} b : false;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a comparison inside a LINQ query over <c>IEnumerable</c> reports, because it runs in memory.
        /// </summary>
        [Fact]
        public async Task EnumerableLambda_Reports()
        {
            string source = @"using System.Collections.Generic;
using System.Linq;

class C
{
    IEnumerable<string> M(List<string> items)
    {
        return items.Where(item => item {|AA0002:==|} ""a"");
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a null check is not reported: a null check is not a string comparison and cannot be rewritten.
        /// </summary>
        [Fact]
        public async Task NullCheck_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(string? text)
    {
        return text == null || text != null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves an <c>object</c> and a string compare by reference, so the string operator is not involved.
        /// </summary>
        [Fact]
        public async Task ObjectAndString_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(object value, string text)
    {
        return value == text;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves char and int comparisons are not string comparisons.
        /// </summary>
        [Fact]
        public async Task CharAndIntComparisons_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(char c, int n)
    {
        return c == 'a' || n == 1;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a comparison inside an expression tree passed to <c>IQueryable</c> is skipped by default, because a
        /// LINQ provider cannot translate <c>string.Equals(a, b, StringComparison)</c>.
        /// </summary>
        [Fact]
        public async Task QueryableLambda_NoDiagnosticByDefault()
        {
            string source = @"using System.Linq;

class Item
{
    public string Name { get; set; } = """";
}

class C
{
    IQueryable<Item> M(IQueryable<Item> query)
    {
        return query.Where(item => item.Name == ""a"");
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves the expression-tree exemption is an option: turning it off reports the same comparison.
        /// </summary>
        [Fact]
        public async Task QueryableLambda_ReportsWhenTheOptionIsOff()
        {
            string source = @"using System.Linq;

class Item
{
    public string Name { get; set; } = """";
}

class C
{
    IQueryable<Item> M(IQueryable<Item> query)
    {
        return query.Where(item => item.Name {|AA0002:==|} ""a"");
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source, settings: "aa0002.skip_expression_trees = false");
        }

        /// <summary>
        /// Proves the same lambda assigned to a delegate is not an expression tree and reports.
        /// </summary>
        [Fact]
        public async Task FuncDelegate_Reports()
        {
            string source = @"using System;

class C
{
    Func<string, bool> M()
    {
        return value => value {|AA0002:==|} ""a"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is never reported.
        /// </summary>
        [Fact]
        public async Task GeneratedFile_NoDiagnostic()
        {
            string source = @"// <auto-generated/>
class C
{
    bool M(string a, string b)
    {
        return a == b;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a comparison inside an <c>if</c> and a <c>while</c> condition still reports, where the result is
        /// only ever tested for truth.
        /// </summary>
        [Fact]
        public async Task InsideIfAndWhile_Reports()
        {
            string source = @"class C
{
    int M(string a, string b)
    {
        int count = 0;
        if (a {|AA0002:==|} b)
        {
            count++;
        }

        while (a {|AA0002:!=|} b)
        {
            count++;
        }

        return count;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves an <c>is</c> constant pattern is not a binary operator: AA0003 owns that form and AA0002 stays quiet.
        /// </summary>
        [Fact]
        public async Task IsConstantPattern_NoDiagnostic()
        {
            string source = @"class C
{
    bool M(string text)
    {
        return text is ""a"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a string <c>switch</c> is out of scope: the case labels are patterns, so no binary comparison runs.
        /// </summary>
        [Fact]
        public async Task StringSwitch_NoDiagnostic()
        {
            string source = @"class C
{
    int M(string text)
    {
        switch (text)
        {
            case ""a"":
                return 1;
            default:
                return 0;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<StringEqualityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a malformed <c>aa0002.default_comparison</c> is not ignored: AA9000 names the key and the value,
        /// because the code fix must not silently pick a comparison the developer did not ask for.
        /// </summary>
        [Fact]
        public async Task MalformedDefaultComparison_ReportsAA9000()
        {
            string source = @"class C
{
    bool M(string a, string b)
    {
        return a == b;
    }
}";

            CSharpAnalyzerTest<StringEqualityAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<StringEqualityAnalyzer, DefaultVerifier>
            {
                TestCode = source
            };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader
                    + "aa0002.default_comparison = Lexical\ndotnet_diagnostic.AA0002.severity = none"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(StringEqualityAnalyzer.DefaultComparisonKey, "Lexical"));
            test.SolutionTransforms.Add(AnalyzerTest.UseLatestLanguageVersion);
            await test.RunAsync();
        }
    }
}
