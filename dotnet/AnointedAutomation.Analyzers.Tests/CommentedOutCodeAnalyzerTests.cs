// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0026 reports comment blocks whose text parses as C# code, joins consecutive single-line comments
    /// into one block, and skips prose, documentation comments, task-marker lines and generated code.
    /// </summary>
    public class CommentedOutCodeAnalyzerTests
    {
        /// <summary>
        /// Proves a commented-out statement reports on the comment.
        /// </summary>
        [Fact]
        public async Task CommentedStatement_Reports()
        {
            string source = @"class C
{
    void M()
    {
        {|AA0026:// int x = 1;|}
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CommentedOutCodeAnalyzer>(source);
        }

        /// <summary>
        /// Proves a commented-out member reports on the comment.
        /// </summary>
        [Fact]
        public async Task CommentedMember_Reports()
        {
            string source = @"class C
{
    {|AA0026:// public int Value { get; set; }|}
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CommentedOutCodeAnalyzer>(source);
        }

        /// <summary>
        /// Proves consecutive single-line comments on adjacent lines are one block with one diagnostic on the first line.
        /// </summary>
        [Fact]
        public async Task ConsecutiveLines_OneDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        {|AA0026:// int x = 1;|}
        // int y = 2;
        // int z = 3;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CommentedOutCodeAnalyzer>(source);
        }

        /// <summary>
        /// Proves prose with a semicolon is not reported because it fails to parse as code.
        /// </summary>
        [Fact]
        public async Task ProseWithSemicolon_NoReport()
        {
            string source = @"class C
{
    void M()
    {
        // see the docs; it explains why
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CommentedOutCodeAnalyzer>(source);
        }

        /// <summary>
        /// Proves an XML documentation comment is not reported even when its text looks like code.
        /// </summary>
        [Fact]
        public async Task XmlDoc_NoReport()
        {
            string source = @"class C
{
    /// <summary>int x = 1;</summary>
    void M()
    {
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CommentedOutCodeAnalyzer>(source);
        }

        /// <summary>
        /// Proves a task-marker line is not reported even when its text parses as code.
        /// </summary>
        [Fact]
        public async Task TodoLine_NoReport()
        {
            string source = @"class C
{
    void M()
    {
        // TODO: int x = 1;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CommentedOutCodeAnalyzer>(source);
        }

        /// <summary>
        /// Proves a block comment whose text parses as code reports.
        /// </summary>
        [Fact]
        public async Task BlockComment_Reports()
        {
            string source = @"class C
{
    void M()
    {
        {|AA0026:/* int x = 1; */|}
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CommentedOutCodeAnalyzer>(source);
        }

        /// <summary>
        /// Proves nothing is reported in generated code.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_NoReport()
        {
            string source = @"class C
{
    void M()
    {
        // int x = 1;
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<CommentedOutCodeAnalyzer>("C.g.cs", source);
        }

        /// <summary>
        /// Proves a test project is not exempt from the rule.
        /// </summary>
        [Fact]
        public async Task TestProject_StillReports()
        {
            string source = @"class C
{
    void M()
    {
        {|AA0026:// int x = 1;|}
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<CommentedOutCodeAnalyzer>(
                source,
                assemblyName: "Company.Product.Tests");
        }
    }
}
