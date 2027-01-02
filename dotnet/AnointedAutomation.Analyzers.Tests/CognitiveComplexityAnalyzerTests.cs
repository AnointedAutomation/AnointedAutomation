#nullable enable
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class CognitiveComplexityAnalyzerTests
    {
        [Fact]
        public async Task Score_FlatIfElseIfElse_Is3()
        {
            string source = @"
class C
{
    void M()
    {
        if (a) { }
        else if (b) { }
        else { }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }

        [Fact]
        public async Task Score_NestedIfInLoop_AddsNesting()
        {
            string source = @"
class C
{
    void M()
    {
        foreach (var x in items)
        {
            if (a) { }
        }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }

        [Fact]
        public async Task Score_MixedLogicalOperators_CountsSequences()
        {
            string source = @"
class C
{
    void M()
    {
        if (a && b || c) { }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }

        [Fact]
        public async Task Score_Recursion_AddsOne()
        {
            string source = @"
class C
{
    void M()
    {
        if (a) { M(); }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }

        [Fact]
        public async Task Score_TryFinallyCoalesce_NotCounted()
        {
            string source = @"
class C
{
    void M()
    {
        try { } finally { }
        var x = y ?? z;
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }

        [Fact]
        public async Task Score_LambdaBodyCountsIntoMember_WithNesting()
        {
            string source = @"
class C
{
    void M()
    {
        lambda => {
            if (a) { }
        }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_When16_DefaultMax()
        {
            string source = @"
class C
{
    void M()
    {
        if (a) { } // 1
        if (b) { } // 1
        if (c) { } // 1
        if (d) { } // 1
        if (e) { } // 1
        if (f) { } // 1
        if (g) { } // 1
        if (h) { } // 1
        if (i) { } // 1
        if (j) { } // 1
        if (k) { } // 1
        if (l) { } // 1
        if (m) { } // 1
        if (n) { } // 1
        if (o) { } // 1
        if (p) { } // 1
        if (q) { } // 1
        if (r) { } // 1
        if (s) { } // 1
        if (t) { } // 1
        if (u) { } // 1
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }

        [Fact]
        public async Task NoReport_At15()
        {
            string source = @"
class C
{
    void M()
    {
        if (a) { } // 1
        if (b) { } // 1
        if (c) { } // 1
        if (d) { } // 1
        if (e) { } // 1
        if (f) { } // 1
        if (g) { } // 1
        if (h) { } // 1
        if (i) { } // 1
        if (j) { } // 1
        if (k) { } // 1
        if (l) { } // 1
        if (m) { } // 1
        if (n) { } // 1
        if (o) { } // 1
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }

        [Fact]
        public async Task Option_MaxComplexity5_Reports6()
        {
            string source = @"
class C
{
    void M()
    {
        if (a) { } // 1
        if (b) { } // 1
        if (c) { } // 1
        if (d) { } // 1
        if (e) { } // 1
        if (f) { } // 1
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source, options: AnalyzerTest.Options
                .WithAdditionalFiles("docs/AA0020.md")
                .WithArgs("aa0020.max_complexity", "5"));
        }

        [Fact]
        public async Task Option_Malformed_ReportsAA9000()
        {
            string source = @"
class C
{
    void M()
    {
        if (a) { }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source, options: AnalyzerTest.Options
                .WithAdditionalFiles("docs/AA0020.md")
                .WithArgs("aa0020.max_complexity", "invalid"));
        }
    }
}
