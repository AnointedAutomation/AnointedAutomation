// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0006 reports every empty catch form (Error), leaves a catch with one statement alone, skips the
    /// exception types a project lists, and shares the empty-catch decision with AA0005 so one break reports one
    /// diagnostic.
    /// </summary>
    public class EmptyCatchAnalyzerTests
    {
        /// <summary>
        /// Proves a bare <c>catch { }</c> reports on the <c>catch</c> keyword.
        /// </summary>
        [Fact]
        public async Task CatchBare_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|}
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a comment does not make a block non-empty: trivia is not a statement.
        /// </summary>
        [Fact]
        public async Task CatchCommentOnly_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|}
        {
            // ignore
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source);
        }

        /// <summary>
        /// Proves an empty statement (<c>;</c>) is not a statement either.
        /// </summary>
        [Fact]
        public async Task CatchEmptyStatement_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|}
        {
            ;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a catch with an exception type but no variable reports.
        /// </summary>
        [Fact]
        public async Task CatchException_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|} (System.Exception)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a catch that rethrows is not empty.
        /// </summary>
        [Fact]
        public async Task CatchRethrow_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch
        {
            throw;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a <c>when</c> filter does not make an empty catch acceptable.
        /// </summary>
        [Fact]
        public async Task CatchWithFilter_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|} (System.Exception ex) when (ex.Message.Length > 0)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a catch with one statement is not empty, even when AA0005 reports that same catch for what the
        /// statement does.
        /// </summary>
        [Fact]
        public async Task CatchWithStatement_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch
        {
            return;
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a catch with a variable reports.
        /// </summary>
        [Fact]
        public async Task CatchWithVariable_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|} (System.IO.IOException ex)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source);
        }

        /// <summary>
        /// Proves the shared emptiness decision: with AA0005 and AA0006 both running, an empty catch reports exactly
        /// one AA0006 and no AA0005, because AA0005 leaves the empty catch to this rule.
        /// </summary>
        [Fact]
        public async Task EmptyCatch_BothAnalyzers_OnlyAA0006()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|}
        {
        }
    }
}";

            BothCatchAnalyzersTest test = new BothCatchAnalyzersTest
            {
                TestCode = source
            };

            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves generated code is never reported.
        /// </summary>
        [Fact]
        public async Task GeneratedFile_NoDiagnostic()
        {
            string source = @"// <auto-generated/>
class C
{
    void M()
    {
        try
        {
        }
        catch
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source);
        }

        /// <summary>
        /// Proves a bare <c>catch</c> is treated as catching <see cref="System.Exception"/>, so listing that type skips
        /// it just like a declared <c>catch (Exception)</c> does.
        /// </summary>
        [Fact]
        public async Task IgnoredBareCatch_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(
                source,
                settings: "aa0006.ignored_exception_types = System.Exception");
        }

        /// <summary>
        /// Proves the option must name the fully qualified type, so a short name does not make the catch acceptable.
        /// </summary>
        [Fact]
        public async Task IgnoredShortName_StillReports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|} (System.IO.IOException)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(
                source,
                settings: "aa0006.ignored_exception_types = IOException");
        }

        /// <summary>
        /// Proves the list is exact: an exception type the option does not name still reports.
        /// </summary>
        [Fact]
        public async Task IgnoredTypeOther_StillReports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|} (System.InvalidOperationException)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(
                source,
                settings: "aa0006.ignored_exception_types = System.OperationCanceledException");
        }

        /// <summary>
        /// Proves a listed exception type is skipped.
        /// </summary>
        [Fact]
        public async Task IgnoredType_NoDiagnostic()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        catch (System.OperationCanceledException)
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(
                source,
                settings: "aa0006.ignored_exception_types = System.OperationCanceledException");
        }

        /// <summary>
        /// Proves no code-fix provider in the code-fix assembly lists AA0006: the right handling for a swallowed
        /// exception is a design choice, not a mechanical rewrite.
        /// </summary>
        [Fact]
        public void NoCodeFixProvider_ForAA0006()
        {
            Assert.False(CodeFixProviders.HasProvider(DiagnosticIds.Rule6));
        }

        /// <summary>
        /// Proves the analyzer advertises the AA9000 descriptor it reports from the compilation-end action, so an
        /// unreadable option can never make the report throw.
        /// </summary>
        [Fact]
        public void SupportedDiagnostics_IncludesInvalidOption()
        {
            EmptyCatchAnalyzer analyzer = new EmptyCatchAnalyzer();

            Assert.Contains(analyzer.SupportedDiagnostics, descriptor => string.Equals(descriptor.Id, DiagnosticIds.InvalidOption, System.StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a test project is not exempt: an empty catch in a test still swallows the failure the test exists to
        /// catch.
        /// </summary>
        [Fact]
        public async Task TestProject_Reports()
        {
            string source = @"class C
{
    void M()
    {
        try
        {
        }
        {|AA0006:catch|}
        {
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<EmptyCatchAnalyzer>(source, assemblyName: "Company.Tests");
        }

        private sealed class BothCatchAnalyzersTest : CSharpAnalyzerTest<EmptyCatchAnalyzer, DefaultVerifier>
        {
            protected override IEnumerable<DiagnosticAnalyzer> GetDiagnosticAnalyzers()
            {
                return new DiagnosticAnalyzer[] { new EmptyCatchAnalyzer(), new CatchMustLogAnalyzer() };
            }
        }
    }
}
