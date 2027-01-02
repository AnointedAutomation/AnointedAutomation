// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class MethodLengthAnalyzerTests
    {
        [Fact]
        public async Task Lines81_Reports()
        {
            string source = @"
class C
{
    void M()
    {
        // 81 lines of code
        for (int i = 0; i < 81; i++)
        {
            // Some code here
        }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<MethodLengthAnalyzer>(source);
        }

        [Fact]
        public async Task Lines80_NoReport()
        {
            string source = @"
class C
{
    void M()
    {
        // 80 lines of code
        for (int i = 0; i < 80; i++)
        {
            // Some code here
        }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<MethodLengthAnalyzer>(source);
        }

        [Fact]
        public async Task BlankAndCommentLines_NotCounted()
        {
            string source = @"
class C
{
    void M()
    {
        // This is a comment
        // Another comment

        int x = 1; // This is code

        // Blank line

        // Another comment
        int y = 2; // This is code

        // More comments

        int z = 3; // This is code
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<MethodLengthAnalyzer>(source);
        }

        [Fact]
        public async Task LocalFunction_ReportedSeparately()
        {
            string source = @"
class C
{
    void M()
    {
        void LocalFunction()
        {
            // 81 lines of code
            for (int i = 0; i < 81; i++)
            {
                // Some code here
            }
        }

        void AnotherFunction()
        {
            // 80 lines of code
            for (int i = 0; i < 80; i++)
            {
                // Some code here
            }
        }
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<MethodLengthAnalyzer>(source);
        }

        [Fact]
        public async Task ExpressionBodied_CountsTokenLines()
        {
            string source = @"
using System;
class C
{
    void M()
    {
        Action action = () => {
            // 81 lines of code
            for (int i = 0; i < 81; i++)
            {
                // Some code here
            }
        };
    }
}";
            await AnalyzerTest.VerifyAnalyzerAsync<MethodLengthAnalyzer>(source);
        }
    }
}
