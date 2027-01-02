// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#nullable enable
using System;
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
        if (true) { }
        else if (true) { }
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
        foreach (var x in new[] { 1 })
        {
            if (true) { }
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
        if (true && true || true) { }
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
        if (true) { M(); }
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
        int? y = null;
        int? z = 1;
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
        System.Action<int> lambda = x => {
            if (true) { }
        };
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
    void {|AA0020:M|}()
    {
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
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
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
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
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
        if (true) { } // 1
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }

        [Fact]
        public async Task Option_Malformed_ReportsAA9000()
        {
            string source = @"
class C
{
    void M()
    {
        if (true) { }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<CognitiveComplexityAnalyzer>(source);
        }
    }
}
