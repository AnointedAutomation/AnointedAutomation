// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.UnnecessaryAsyncCodeFix;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class UnnecessaryAsyncCodeFixTests
    {
        [Fact]
        public async Task Fixes_SimpleTaskMethod()
        {
            string source = """
            using System.Threading.Tasks;

            class C
            {
                {|AA0034:public async Task M()
                {
                    await Task.Delay(1);
                }|}
            }
            """;

            string fixedSource = """
            using System.Threading.Tasks;

            class C
            {
                public Task M()
                {
                    return Task.Delay(1);
                }
            }
            """;

            await AnalyzerTest.VerifyCodeFixAsync<UnnecessaryAsyncAnalyzer, CodeFix>(source, fixedSource);
        }

        [Fact]
        public async Task Fixes_TaskOfTMethod()
        {
            string source = """
            using System.Threading.Tasks;

            class C
            {
                {|AA0034:public async Task<int> M()
                {
                    return await Task.FromResult(3);
                }|}
            }
            """;

            string fixedSource = """
            using System.Threading.Tasks;

            class C
            {
                public Task<int> M()
                {
                    return Task.FromResult(3);
                }
            }
            """;

            await AnalyzerTest.VerifyCodeFixAsync<UnnecessaryAsyncAnalyzer, CodeFix>(source, fixedSource);
        }

        [Fact]
        public async Task Fixes_TaskOfTToTask()
        {
            string source = """
            using System.Threading.Tasks;

            class C
            {
                {|AA0034:public async Task M()
                {
                    return await Task.FromResult(3);
                }|}
            }
            """;

            string fixedSource = """
            using System.Threading.Tasks;

            class C
            {
                public Task M()
                {
                    return Task.FromResult(3);
                }
            }
            """;

            await AnalyzerTest.VerifyCodeFixAsync<UnnecessaryAsyncAnalyzer, CodeFix>(source, fixedSource);
        }

        [Fact]
        public async Task Fixes_AsyncVoidToTask()
        {
            string source = """
            using System.Threading.Tasks;

            class C
            {
                {|AA0034:public static async void M()
                {
                    await Task.Delay(1);
                }|}
            }
            """;

            string fixedSource = """
            using System.Threading.Tasks;

            class C
            {
                public static Task M()
                {
                    return Task.Delay(1);
                }
            }
            """;

            await AnalyzerTest.VerifyCodeFixAsync<UnnecessaryAsyncAnalyzer, CodeFix>(source, fixedSource);
        }
    }
}
