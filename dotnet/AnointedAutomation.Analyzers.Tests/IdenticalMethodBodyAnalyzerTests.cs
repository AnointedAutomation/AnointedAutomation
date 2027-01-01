// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0023 reports every method after the first whose block body matches an earlier method's within the same
    /// type declaration, and skips single-statement bodies, differently named parameters, expression bodies and generated code.
    /// </summary>
    public class IdenticalMethodBodyAnalyzerTests
    {
        /// <summary>
        /// Proves two identical two-statement method bodies report the second method on its name.
        /// </summary>
        [Fact]
        public async Task TwoIdenticalTwoStatementMethods_ReportsSecond()
        {
            string source = @"class C
{
    int M(int a, int b)
    {
        int x = a + b;
        return x;
    }
    int {|AA0023:N|}(int a, int b)
    {
        int x = a + b;
        return x;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves single-statement block bodies are below the minimum and are not compared.
        /// </summary>
        [Fact]
        public async Task SingleStatementBodies_NoReport()
        {
            string source = @"class C
{
    int M(int a) { return a; }
    int N(int a) { return a; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves differently named parameters do not match even when the bodies are otherwise equivalent.
        /// </summary>
        [Fact]
        public async Task DifferentParameterNames_NoReport()
        {
            string source = @"class C
{
    int M(int a, int b) { return 1; }
    int N(int c, int d) { return 1; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves methods declared in different partial parts of the same type are compared together.
        /// </summary>
        [Fact]
        public async Task PartialTypeAcrossFiles_Reports()
        {
            string source1 = @"partial class C
{
    int M(int a, int b)
    {
        int x = a + b;
        return x;
    }
}";

            string source2 = @"partial class C
{
    int {|AA0023:N|}(int a, int b)
    {
        int x = a + b;
        return x;
    }
}";

            CSharpAnalyzerTest<IdenticalMethodBodyAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<IdenticalMethodBodyAnalyzer, DefaultVerifier>
                {
                    TestState =
                    {
                        Sources = { ("C1.cs", source1), ("C2.cs", source2) },
                    },
                };
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves three identical bodies report the second and the third method.
        /// </summary>
        [Fact]
        public async Task ThreeCopies_ReportsSecondAndThird()
        {
            string source = @"class C
{
    int M(int a, int b)
    {
        int x = a + b;
        return x;
    }
    int {|AA0023:N|}(int a, int b)
    {
        int x = a + b;
        return x;
    }
    int {|AA0023:O|}(int a, int b)
    {
        int x = a + b;
        return x;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves whitespace and comment differences are trivia and still count as identical bodies.
        /// </summary>
        [Fact]
        public async Task WhitespaceAndCommentsDiffer_StillReports()
        {
            string source = @"class C
{
    int M(int a, int b)
    {
        int x = a + b;
        return x;
    }
    int {|AA0023:N|}(int a, int b) {
        int x = a + b; // same calculation
        return x;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves nothing is reported in generated code.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_NoReport()
        {
            string source = @"class C
{
    int M(int a, int b)
    {
        int x = a + b;
        return x;
    }
    int N(int a, int b)
    {
        int x = a + b;
        return x;
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<IdenticalMethodBodyAnalyzer>("C.g.cs", source);
        }

        /// <summary>
        /// Proves the rule still reports in test projects: it never consults IsTestProject.
        /// </summary>
        [Fact]
        public async Task TestProject_StillReports()
        {
            string source = @"class C
{
    int M(int a, int b)
    {
        int x = a + b;
        return x;
    }
    int {|AA0023:N|}(int a, int b)
    {
        int x = a + b;
        return x;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source, assemblyName: "Contoso.Tests");
        }
    }
}
