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
    /// and skips break-only sections, discard arms and different branches.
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
