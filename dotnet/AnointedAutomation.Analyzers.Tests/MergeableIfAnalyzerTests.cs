// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0028 reports nested if statements that can be merged, while leaving else branches and multi-statement
    /// blocks alone.
    /// </summary>
    public class MergeableIfAnalyzerTests
    {
        /// <summary>
        /// Proves a nested if with no else branches is reported.
        /// </summary>
        [Fact]
        public async Task NestedIfNoElse_Reports()
        {
            string source = @"class C
{
    void M(bool a, bool b)
    {
        {|AA0028:if|} (a)
        {
            if (b)
            {
                System.Console.WriteLine();
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<MergeableIfAnalyzer>(source);
        }

        /// <summary>
        /// Proves an outer if with an else is not reported.
        /// </summary>
        [Fact]
        public async Task OuterHasElse_NoReport()
        {
            string source = @"class C
{
    void M(bool a, bool b)
    {
        if (a)
        {
            if (b)
            {
                System.Console.WriteLine();
            }
        }
        else
        {
            System.Console.WriteLine();
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<MergeableIfAnalyzer>(source);
        }

        /// <summary>
        /// Proves an inner if with an else is not reported.
        /// </summary>
        [Fact]
        public async Task InnerHasElse_NoReport()
        {
            string source = @"class C
{
    void M(bool a, bool b)
    {
        if (a)
        {
            if (b)
            {
                System.Console.WriteLine();
            }
            else
            {
                System.Console.WriteLine();
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<MergeableIfAnalyzer>(source);
        }

        /// <summary>
        /// Proves a block with more than one statement is not reported.
        /// </summary>
        [Fact]
        public async Task BlockWithTwoStatements_NoReport()
        {
            string source = @"class C
{
    void M(bool a, bool b)
    {
        if (a)
        {
            if (b)
            {
                System.Console.WriteLine();
            }
            System.Console.WriteLine();
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<MergeableIfAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is skipped.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_NoReport()
        {
            string source = @"class C
{
    void M(bool a, bool b)
    {
        if (a)
        {
            if (b)
            {
                System.Console.WriteLine();
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<MergeableIfAnalyzer>("Thing.g.cs", source);
        }

        /// <summary>
        /// Proves test projects are still analyzed.
        /// </summary>
        [Fact]
        public async Task TestProject_StillReports()
        {
            string source = @"class C
{
    void M(bool a, bool b)
    {
        {|AA0028:if|} (a)
        {
            if (b)
            {
                System.Console.WriteLine();
            }
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<MergeableIfAnalyzer>(source, assemblyName: "MyProject.Tests");
        }
    }
}
