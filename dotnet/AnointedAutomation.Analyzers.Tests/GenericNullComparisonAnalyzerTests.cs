// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0030 reports null comparisons on unconstrained generic type parameters.
    /// </summary>
    public class GenericNullComparisonAnalyzerTests
    {
        /// <summary>
        /// Proves an unconstrained generic compared to null is reported.
        /// </summary>
        [Fact]
        public async Task UnconstrainedTEqualsNull_Reports()
        {
            string source = @"class C
{
    bool M<T>(T value)
    {
        return {|AA0030:value == null|};
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<GenericNullComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a class-constrained generic compared to null is not reported.
        /// </summary>
        [Fact]
        public async Task ClassConstraint_NoReport()
        {
            string source = @"class C
{
    bool M<T>(T value) where T : class
    {
        return value == null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<GenericNullComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves an is-null pattern on an unconstrained generic is reported.
        /// </summary>
        [Fact]
        public async Task IsNullPattern_Reports()
        {
            string source = @"class C
{
    bool M<T>(T value)
    {
        return {|AA0030:value is null|};
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<GenericNullComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves a Nullable<T> comparison is not reported as unconstrained generic.
        /// </summary>
        [Fact]
        public async Task NullableT_NoReport()
        {
            string source = @"class C
{
    bool M<T>(T? value) where T : struct
    {
        return value == null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<GenericNullComparisonAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is skipped.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_NoReport()
        {
            string source = @"class C
{
    bool M<T>(T value)
    {
        return value == null;
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<GenericNullComparisonAnalyzer>("Thing.g.cs", source);
        }

        /// <summary>
        /// Proves test projects are still analyzed.
        /// </summary>
        [Fact]
        public async Task TestProject_StillReports()
        {
            string source = @"class C
{
    bool M<T>(T value)
    {
        return {|AA0030:value == null|};
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<GenericNullComparisonAnalyzer>(source, assemblyName: "MyProject.Tests");
        }
    }
}
