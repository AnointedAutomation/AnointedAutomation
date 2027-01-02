// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class UseLockTypeAnalyzerTests
    {
        [Fact]
        public async Task UseLockType_Reports()
        {
            string source = @"class C
{
    public void M()
    {
        var obj = new {|AA0033:object|}();
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task UseLockType_StaysQuiet_WhenUsingLock()
        {
            string source = @"class C
{
    public void M()
    {
        var sync = new System.Threading.Lock();
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }
    }
}