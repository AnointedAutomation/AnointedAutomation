// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0027 reports empty blocks in control flow statements, while leaving commented blocks, method bodies and
    /// catch blocks alone.
    /// </summary>
    public class EmptyBlockAnalyzerTests
    {
        /// <summary>
        /// Proves an empty if block is reported.
        /// </summary>
        [Fact]
        public async Task EmptyIf_Reports()
        {
            string source = @"class C
{
    void M(bool value)
    {
        if (value)
        {|AA0027:{|}
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyBlockAnalyzer>(source);
        }

        /// <summary>
        /// Proves an empty block that contains a comment is not reported.
        /// </summary>
        [Fact]
        public async Task EmptyWithComment_NoReport()
        {
            string source = @"class C
{
    void M(bool value)
    {
        if (value)
        {
            // intentional
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyBlockAnalyzer>(source);
        }

        /// <summary>
        /// Proves an empty method body is not reported by AA0027.
        /// </summary>
        [Fact]
        public async Task EmptyMethodBody_NoReport()
        {
            string source = @"class C
{
    void M()
    {
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyBlockAnalyzer>(source);
        }

        /// <summary>
        /// Proves an empty catch is not reported by AA0027 because AA0006 owns catch blocks.
        /// </summary>
        [Fact]
        public async Task EmptyCatch_NoReportFromAA0027()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
            int value = 1;
        }
        catch
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyBlockAnalyzer>(source);
        }

        /// <summary>
        /// Proves an empty finally block is reported.
        /// </summary>
        [Fact]
        public async Task EmptyFinally_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
            int value = 1;
        }
        finally
        {|AA0027:{|}
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyBlockAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is skipped.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_NoReport()
        {
            string source = @"class C
{
    void M(bool value)
    {
        if (value)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<EmptyBlockAnalyzer>("Thing.g.cs", source);
        }

        /// <summary>
        /// Proves test projects are still analyzed.
        /// </summary>
        [Fact]
        public async Task TestProject_StillReports()
        {
            string source = @"class C
{
    void M(bool value)
    {
        if (value)
        {|AA0027:{|}
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyBlockAnalyzer>(source, assemblyName: "MyProject.Tests");
        }
    }
}
