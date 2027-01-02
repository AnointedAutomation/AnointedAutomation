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
            await AnalyzerTest.VerifyAnalyzerAsync<NestingDepthAnalyzer>(source, options: AnalyzerTest.Options
                .WithAdditionalFiles("docs/AA0021.md")
                .WithArgs("aa0021.max_depth", "1"));
        }
    }
}
