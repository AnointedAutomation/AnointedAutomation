// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class UnnecessaryAsyncAnalyzerTests
    {
        [Fact]
        public async Task UnnecessaryAsync_Reports()
        {
            string source = @"class C
{
    public async Task {|AA0034:M|}() { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task UnnecessaryAsync_StaysQuiet_WhenNotAsync()
        {
            string source = @"class C
{
    public Task M() { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task UnnecessaryAsync_StaysQuiet_WhenVoid()
        {
            string source = @"class C
{
    public async void M() { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }
    }
}