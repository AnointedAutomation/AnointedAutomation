// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#nullable enable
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
        if (a) { } // 1
        if (b) { } // 2
        if (c) { } // 3
        if (d) { } // 4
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
        if (a) { }
        else if (b) { }
        else if (c) { }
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
        lambda => {
            if (a) { } // depth 1
        }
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
        if (a) { } // 1
        if (b) { } // 2
    }
";
            await AnalyzerTest.VerifyAnalyzerAsync<NestingDepthAnalyzer>(source);
        }
    }
}
