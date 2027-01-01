// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0023 reports every method after the first whose block body matches an earlier method's within the same
    /// type declaration, including a copy that differs only by variable or parameter names, and skips single-statement
    /// bodies, swapped arguments, different called methods, different literals by default, expression bodies and
    /// generated code.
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
        /// Proves differently named parameters with the same use in the body report: each parameter maps to the same
        /// placeholder position in both methods.
        /// </summary>
        [Fact]
        public async Task DifferentParameterNames_SameUse_Reports()
        {
            string source = @"class C
{
    int M(int a, int b)
    {
        int x = a + b;
        return x;
    }
    int {|AA0023:N|}(int c, int d)
    {
        int y = c + d;
        return y;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves differently named local variables in otherwise identical bodies report.
        /// </summary>
        [Fact]
        public async Task DifferentLocalNames_Reports()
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
        int y = a + b;
        return y;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves swapped uses of two parameters do not report: the parameter mapping is a bijection tied to
        /// declaration positions.
        /// </summary>
        [Fact]
        public async Task SwappedArguments_NoReport()
        {
            string source = @"class C
{
    int M(int a, int b)
    {
        int x = a - b;
        return x;
    }
    int N(int a, int b)
    {
        int x = b - a;
        return x;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves calling a different method does not report: method call names are kept.
        /// </summary>
        [Fact]
        public async Task DifferentCalledMethod_NoReport()
        {
            string source = @"class C
{
    int M(int a)
    {
        int x = System.Math.Abs(a);
        return x;
    }
    int N(int a)
    {
        int x = System.Math.Sign(a);
        return x;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves different literals are compared by default and do not report.
        /// </summary>
        [Fact]
        public async Task DifferentLiteral_NoReport_ByDefault()
        {
            string source = @"class C
{
    int M(int a)
    {
        int x = a + 1;
        return x;
    }
    int N(int a)
    {
        int x = a + 2;
        return x;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves aa0023.ignore_literals = true normalizes literals of the same type and reports the copy.
        /// </summary>
        [Fact]
        public async Task DifferentLiteral_Reports_WhenIgnoreLiteralsTrue()
        {
            string source = @"class C
{
    int M(int a)
    {
        int x = a + 1;
        return x;
    }
    int {|AA0023:N|}(int a)
    {
        int x = a + 2;
        return x;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source, settings: "aa0023.ignore_literals = true");
        }

        /// <summary>
        /// Proves a malformed aa0023.ignore_literals value reports AA9000 with the key and value and keeps the default.
        /// </summary>
        [Fact]
        public async Task IgnoreLiteralsMalformed_ReportsAA9000()
        {
            string source = @"class C
{
    int M(int a)
    {
        int x = a + 1;
        return x;
    }
    int N(int a)
    {
        int x = a + 2;
        return x;
    }
}";

            CSharpAnalyzerTest<IdenticalMethodBodyAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<IdenticalMethodBodyAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader + "aa0023.ignore_literals = sometimes"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(IdenticalMethodBodyAnalyzer.IgnoreLiteralsKey, "sometimes"));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves an exact copy has the base message with no renaming suffix.
        /// </summary>
        [Fact]
        public async Task ExactCopy_MessageHasNoSuffix()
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

            CSharpAnalyzerTest<IdenticalMethodBodyAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<IdenticalMethodBodyAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult("AA0023", DiagnosticSeverity.Error)
                    .WithSpan(8, 9, 8, 10)
                    .WithMessage("'N' has the same body as 'M'. Call 'M' or merge them."));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves a copy that matched only after renaming has the suffix in its message.
        /// </summary>
        [Fact]
        public async Task RenamedCopy_MessageHasSuffix()
        {
            string source = @"class C
{
    int M(int a, int b)
    {
        int x = a + b;
        return x;
    }
    int N(int c, int d)
    {
        int y = c + d;
        return y;
    }
}";

            CSharpAnalyzerTest<IdenticalMethodBodyAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<IdenticalMethodBodyAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult("AA0023", DiagnosticSeverity.Error)
                    .WithSpan(8, 9, 8, 10)
                    .WithMessage("'N' has the same body as 'M'. Call 'M' or merge them. (same logic, different variable names)."));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves lambda parameters and the delegate variable that holds the lambda are renamed consistently, so the
        /// copy reports.
        /// </summary>
        [Fact]
        public async Task LambdaParameterRenamed_Reports()
        {
            string source = @"class C
{
    int M(int a)
    {
        System.Func<int, int> f = p => p + a;
        return f(1);
    }
    int {|AA0023:N|}(int a)
    {
        System.Func<int, int> g = q => q + a;
        return g(1);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalMethodBodyAnalyzer>(source);
        }

        /// <summary>
        /// Proves a pattern variable renamed in the copy is mapped to the same placeholder, so the copy reports.
        /// </summary>
        [Fact]
        public async Task PatternVariableRenamed_Reports()
        {
            string source = @"class C
{
    int M(object o)
    {
        if (o is int x)
        {
            return x;
        }
        return 0;
    }
    int {|AA0023:N|}(object o)
    {
        if (o is int y)
        {
            return y;
        }
        return 0;
    }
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
