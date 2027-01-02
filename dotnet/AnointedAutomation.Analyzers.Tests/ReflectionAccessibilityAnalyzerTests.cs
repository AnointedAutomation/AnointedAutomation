// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0029 reports reflection that bypasses accessibility when BindingFlags.NonPublic is used.
    /// </summary>
    public class ReflectionAccessibilityAnalyzerTests
    {
        /// <summary>
        /// Proves GetField with BindingFlags.NonPublic is reported.
        /// </summary>
        [Fact]
        public async Task GetFieldNonPublic_Reports()
        {
            string source = @"using System.Reflection;

class C
{
    void M(System.Type type)
    {
        {|AA0029:type.GetField(""name"", BindingFlags.Instance | BindingFlags.NonPublic)|};
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ReflectionAccessibilityAnalyzer>(source);
        }

        /// <summary>
        /// Proves GetField with public-only binding flags is not reported.
        /// </summary>
        [Fact]
        public async Task GetFieldPublicOnly_NoReport()
        {
            string source = @"using System.Reflection;

class C
{
    void M(System.Type type)
    {
        type.GetField(""name"", BindingFlags.Instance | BindingFlags.Public);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ReflectionAccessibilityAnalyzer>(source);
        }

        /// <summary>
        /// Proves Activator.CreateInstance with nonPublic true is reported.
        /// </summary>
        [Fact]
        public async Task CreateInstanceNonPublicTrue_Reports()
        {
            string source = @"class C
{
    void M(System.Type type)
    {
        {|AA0029:System.Activator.CreateInstance(type, true)|};
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ReflectionAccessibilityAnalyzer>(source);
        }

        /// <summary>
        /// Proves a non-constant BindingFlags value is not reported.
        /// </summary>
        [Fact]
        public async Task BindingFlagsVariable_NoReport()
        {
            string source = @"using System.Reflection;

class C
{
    void M(System.Type type, BindingFlags flags)
    {
        type.GetField(""name"", flags);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ReflectionAccessibilityAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is skipped.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_NoReport()
        {
            string source = @"using System.Reflection;

class C
{
    void M(System.Type type)
    {
        type.GetField(""name"", BindingFlags.Instance | BindingFlags.NonPublic);
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<ReflectionAccessibilityAnalyzer>("Thing.g.cs", source);
        }

        /// <summary>
        /// Proves test projects are still analyzed.
        /// </summary>
        [Fact]
        public async Task TestProject_StillReports()
        {
            string source = @"using System.Reflection;

class C
{
    void M(System.Type type)
    {
        {|AA0029:type.GetField(""name"", BindingFlags.Instance | BindingFlags.NonPublic)|};
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ReflectionAccessibilityAnalyzer>(source, assemblyName: "MyProject.Tests");
        }
    }
}
