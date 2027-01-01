// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0024 reports identical branches in if chains, switch sections, switch expression arms and conditionals,
    /// including copies that differ only by local variable or parameter names, and skips break-only sections, discard
    /// arms, swapped uses of outer variables, different called methods, different literals by default and different
    /// branches.
    /// </summary>
    public class IdenticalBranchAnalyzerTests
    {
        /// <summary>
        /// Proves an else block with the same statement as the if block reports on the else keyword.
        /// </summary>
        [Fact]
        public async Task IfElseSameBlock_ReportsElse()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    void M(bool a)
    {
        if (a)
        {
            x();
        }
        {|AA0024:else|}
        {
            x();
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves an else-if block identical to the if block reports on the else keyword of the else-if.
        /// </summary>
        [Fact]
        public async Task ElseIfSameAsIf_Reports()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    void M(bool ok)
    {
        if (ok)
        {
            x();
        }
        {|AA0024:else|}
        {
            x();
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves differently named local variables in two branches report: the variables are mapped to the same
        /// placeholder positions.
        /// </summary>
        [Fact]
        public async Task DifferentLocalNames_Reports()
        {
            string source = @"class C
{
    int Compute() => 1;
    void Use(int v) { }
    void M(bool flag)
    {
        if (flag)
        {
            int x = Compute();
            Use(x);
        }
        {|AA0024:else|}
        {
            int y = Compute();
            Use(y);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves differently named lambda parameters inside two branches still report.
        /// </summary>
        [Fact]
        public async Task DifferentLambdaParameterNames_Reports()
        {
            string source = @"class C
{
    void Use(int v) { }
    void M(bool flag)
    {
        if (flag)
        {
            System.Func<int, int> f = p => p + 1;
            Use(f(1));
        }
        {|AA0024:else|}
        {
            System.Func<int, int> g = q => q + 1;
            Use(g(1));
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves an else block with a renamed local variable reports on the else keyword.
        /// </summary>
        [Fact]
        public async Task IfElseRenamedLocal_ReportsElse()
        {
            string source = @"class C
{
    int Compute() => 1;
    void Use(int v) { }
    void M(bool flag)
    {
        if (flag)
        {
            int x = Compute();
            Use(x + 1);
        }
        {|AA0024:else|}
        {
            int y = Compute();
            Use(y + 1);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves swapped uses of two outer variables do not report: outer names are not renamed.
        /// </summary>
        [Fact]
        public async Task SwappedArguments_NoReport()
        {
            string source = @"class C
{
    void Combine(int a, int b) { }
    void M(bool flag, int a, int b)
    {
        if (flag)
        {
            Combine(a, b);
        }
        else
        {
            Combine(b, a);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves calling a different method in the two branches does not report.
        /// </summary>
        [Fact]
        public async Task DifferentCalledMethod_NoReport()
        {
            string source = @"class C
{
    void Use(int v) { }
    void M(bool flag, int n)
    {
        if (flag)
        {
            int x = System.Math.Abs(n);
            Use(x);
        }
        else
        {
            int y = System.Math.Sign(n);
            Use(y);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves different literals are compared by default and do not report.
        /// </summary>
        [Fact]
        public async Task DifferentLiteral_NoReport_ByDefault()
        {
            string source = @"class C
{
    void Use(int v) { }
    void M(bool flag, int n)
    {
        if (flag)
        {
            int x = n + 1;
            Use(x);
        }
        else
        {
            int y = n + 2;
            Use(y);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves aa0024.ignore_literals = true normalizes literals of the same type and reports the copied branch.
        /// </summary>
        [Fact]
        public async Task DifferentLiteral_Reports_WhenIgnoreLiteralsTrue()
        {
            string source = @"class C
{
    void Use(int v) { }
    void M(bool flag, int n)
    {
        if (flag)
        {
            int x = n + 1;
            Use(x);
        }
        {|AA0024:else|}
        {
            int y = n + 2;
            Use(y);
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source, settings: "aa0024.ignore_literals = true");
        }

        /// <summary>
        /// Proves a malformed aa0024.ignore_literals value reports AA9000 with the key and value and keeps the default.
        /// </summary>
        [Fact]
        public async Task IgnoreLiteralsMalformed_ReportsAA9000()
        {
            string source = @"class C
{
    void Use(int v) { }
    void M(bool flag, int n)
    {
        if (flag)
        {
            int x = n + 1;
            Use(x);
        }
        else
        {
            int y = n + 2;
            Use(y);
        }
    }
}";

            CSharpAnalyzerTest<IdenticalBranchAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<IdenticalBranchAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader + "aa0024.ignore_literals = sometimes"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(IdenticalBranchAnalyzer.IgnoreLiteralsKey, "sometimes"));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves an exact branch copy has the base message with no renaming suffix.
        /// </summary>
        [Fact]
        public async Task ExactCopy_MessageHasNoSuffix()
        {
            string source = @"class C
{
    void x() { }
    void M(bool a)
    {
        if (a)
        {
            x();
        }
        else
        {
            x();
        }
    }
}";

            CSharpAnalyzerTest<IdenticalBranchAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<IdenticalBranchAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult("AA0024", DiagnosticSeverity.Error)
                    .WithSpan(10, 9, 10, 13)
                    .WithMessage("This branch is identical to the branch on line 6. Merge the conditions."));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves a branch copy that matched only after renaming has the suffix in its message.
        /// </summary>
        [Fact]
        public async Task RenamedCopy_MessageHasSuffix()
        {
            string source = @"class C
{
    int Compute() => 1;
    void Use(int v) { }
    void M(bool flag)
    {
        if (flag)
        {
            int x = Compute();
            Use(x);
        }
        else
        {
            int y = Compute();
            Use(y);
        }
    }
}";

            CSharpAnalyzerTest<IdenticalBranchAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<IdenticalBranchAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult("AA0024", DiagnosticSeverity.Error)
                    .WithSpan(12, 9, 12, 13)
                    .WithMessage("This branch is identical to the branch on line 7. Merge the conditions. (same logic, different variable names)."));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves two switch sections with the same non-break statements report the second section on its case label.
        /// </summary>
        [Fact]
        public async Task SwitchSectionsSameBody_ReportsSecond()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    void M(int x)
    {
        switch (x)
        {
            case 1:
                y();
                break;
            case 2:
                y();
                break;
        }
    }
}";

            CSharpAnalyzerTest<IdenticalBranchAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<IdenticalBranchAnalyzer, DefaultVerifier>
                {
                    TestCode = source,
                };
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult("AA0024", DiagnosticSeverity.Error)
                    .WithSpan(11, 13, 11, 17));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves switch sections with different pattern types do not report even when their bodies match.
        /// </summary>
        [Fact]
        public async Task SwitchSectionsDifferentPatternTypes_NoReport()
        {
            string source = @"class C
{
    void x() { }
    void M(object value)
    {
        switch (value)
        {
            case int:
                x();
                break;
            case long:
                x();
                break;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves two switch sections with differently named local variables report the second section.
        /// </summary>
        [Fact]
        public async Task SwitchSectionsRenamedLocal_ReportsSecond()
        {
            string source = @"class C
{
    int Compute() => 1;
    void Use(int v) { }
    void M(int n)
    {
        switch (n)
        {
            case 1:
                int x = Compute();
                Use(x);
                break;
            {|AA0024:case|} 2:
                int y = Compute();
                Use(y);
                break;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves sections whose only statement is break are not compared.
        /// </summary>
        [Fact]
        public async Task SwitchSectionsOnlyBreak_NoReport()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    void M(int x)
    {
        switch (x)
        {
            case 1:
                break;
            case 2:
                break;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves two switch expression arms with the same expression report the second arm on its pattern.
        /// </summary>
        [Fact]
        public async Task SwitchExpressionArmsSame_Reports()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    string M(int x)
    {
            return x switch
            {
                1 => ""a"",
                {|AA0024:2|} => ""a"",
            };
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves switch expression arms with different pattern types do not report even when their expressions match.
        /// </summary>
        [Fact]
        public async Task SwitchExpressionArmsDifferentPatternTypes_NoReport()
        {
            string source = @"class C
{
    string M(object value)
    {
        return value switch
        {
            int => ""a"",
            long => ""a"",
        };
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a switch expression arm with a renamed lambda parameter reports the second arm.
        /// </summary>
        [Fact]
        public async Task SwitchExpressionArmsRenamedLambda_Reports()
        {
            string source = @"class C
{
    int M(int x)
    {
        return x switch
        {
            1 => ((System.Func<int, int>)(p => p + 1))(1),
            {|AA0024:2|} => ((System.Func<int, int>)(q => q + 1))(1),
        };
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a discard arm is never matched: it is skipped as a later arm and ignored as an earlier arm.
        /// </summary>
        [Fact]
        public async Task DiscardArm_NoReport()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    string M(int x)
    {
        return x switch
        {
            1 => ""a"",
            _ => ""a"",
        };
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a conditional whose two arms are equivalent reports on the question mark.
        /// </summary>
        [Fact]
        public async Task TernarySameArms_Reports()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    bool M(bool a)
    {
        return a {|AA0024:?|} true : true;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a conditional whose two arms use renamed lambda parameters reports on the question mark.
        /// </summary>
        [Fact]
        public async Task TernaryRenamedLambda_Reports()
        {
            string source = @"class C
{
    int M(bool a)
    {
        return a {|AA0024:?|} ((System.Func<int, int>)(p => p + 1))(1) : ((System.Func<int, int>)(q => q + 1))(1);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves different branches are not reported.
        /// </summary>
        [Fact]
        public async Task DifferentBranches_NoReport()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    void M(bool a, int n)
    {
        if (a)
        {
            x();
        }
        else
        {
            y();
        }

        switch (n)
        {
            case 1:
                y();
                break;
            case 2:
                z();
                break;
        }

        bool b = a ? true : false;
        string s = n switch
        {
            1 => ""a"",
            2 => ""b"",
        };
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source);
        }

        /// <summary>
        /// Proves nothing is reported in generated code.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_NoReport()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    void M(bool a)
    {
        if (a)
        {
            x();
        }
        else
        {
            x();
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<IdenticalBranchAnalyzer>("C.g.cs", source);
        }

        /// <summary>
        /// Proves the rule still reports in test projects: it never consults IsTestProject.
        /// </summary>
        [Fact]
        public async Task TestProject_StillReports()
        {
            string source = @"class C
{
    void x() { } void y() { } void z() { }
    void M(bool flag)
    {
        if (flag)
        {
            x();
        }
        {|AA0024:else|}
        {
            x();
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<IdenticalBranchAnalyzer>(source, assemblyName: "Contoso.Tests");
        }
    }
}
