// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class NestingDepthAnalyzerTests
    {
        [Fact]
        public async Task Depth4_ReportsOnFourthKeywordOnly()
        {
            string source = @"
class C
{
    void M()
    {
        if (true) { } // 1
        if (true) { } // 2
        if (true) { } // 3
        if (true) { } // 4
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<NestingDepthAnalyzer>(source);
        }

        [Fact]
        public async Task ElseIfChain_DoesNotDeepen()
        {
            string source = @"
class C
{
    void M()
    {
        if (true) { }
        else if (true) { }
        else if (true) { }
    }
}
";
            await AnalyzerTest.VerifyAnalyzerAsync<NestingDepthAnalyzer>(source);
        }

        [Fact]
        public async Task LambdaResetsDepth()
        {
            string source = @"
class C
{
    void M()
    {
        System.Action<int> lambda = x => {
            if (true) { } // depth 1
        };
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<NestingDepthAnalyzer>(source);
        }

        [Fact]
        public async Task Option_MaxDepth1()
        {
            string source = @"
class C
{
    void M()
    {
        if (true) { } // 1
        if (true) { } // 2
    }
}
";
            await AnalyzerTest.VerifyAnalyzerAsync<NestingDepthAnalyzer>(source);
        }
    }
}
