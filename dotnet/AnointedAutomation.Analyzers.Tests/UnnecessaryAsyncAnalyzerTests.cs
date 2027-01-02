// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from AsyncFixer AsyncFixer01 tests, Copyright (c) AsyncFixer authors, licensed under Apache-2.0. Modified by Anointed Automation.

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class UnnecessaryAsyncAnalyzerTests
    {
        [Fact]
        public async Task Reports_SimpleMethodWithAwait()
        {
            string source = """
            class C
            {
                {|AA0034:public async Task M()
                {
                    await Task.Delay(1);
                }|}
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_AsyncMethodWithoutAwait()
        {
            string source = """
            class C
            {
                public async Task M()
                {
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_LocalFunction()
        {
            string source = """
            class C
            {
                public System.Threading.Tasks.Task M()
                {
                    return Local();

                    {|AA0034:async System.Threading.Tasks.Task Local()
                    {
                        await Task.Delay(1);
                    }|}
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_ExpressionBody()
        {
            string source = """
            class C
            {
                {|AA0034:public static async Task M() => await Task.FromResult(true);|}
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_TaskOfTToTask()
        {
            string source = """
            class C
            {
                {|AA0034:public async Task M()
                {
                    return await Task.FromResult(3);
                }|}
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_TaskOfTToTaskWithNullabilityMismatch()
        {
            string source = """
            #nullable enable
            class C
            {
                public async Task<string?> M()
                {
                    return await Task.FromResult("hi");
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_AwaitInUsing()
        {
            string source = """
            class C
            {
                public async System.Threading.Tasks.Task M()
                {
                    using (var stream = new System.IO.MemoryStream())
                    {
                        await Task.Delay(1);
                    }
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_AwaitInTry()
        {
            string source = """
            class C
            {
                public async System.Threading.Tasks.Task M()
                {
                    try
                    {
                        await Task.Delay(1);
                    }
                    catch
                    {
                    }
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_AwaitUsingDeclaration()
        {
            string source = """
            class C
            {
                public async System.Threading.Tasks.Task M()
                {
                    await using var resource = new AsyncDisposable();
                    await resource.DoWorkAsync();
                }

                private sealed class AsyncDisposable : System.IAsyncDisposable
                {
                    public System.ValueTask DisposeAsync() => System.ValueTask.CompletedTask;

                    public System.Threading.Tasks.Task DoWorkAsync() => System.Threading.Tasks.Task.CompletedTask;
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_MultipleAwaits()
        {
            string source = """
            class C
            {
                public async System.Threading.Tasks.Task M()
                {
                    await Task.Delay(1);
                    System.Console.WriteLine("between");
                    await Task.Delay(2);
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_IfWithoutElse()
        {
            string source = """
            class C
            {
                public async System.Threading.Tasks.Task M(int i)
                {
                    if (i > 1)
                    {
                        await Task.Delay(2);
                    }
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_IfElseOneBranchNoAwait()
        {
            string source = """
            class C
            {
                public async System.Threading.Tasks.Task M(int i)
                {
                    if (i > 1)
                    {
                        await Task.Delay(2);
                    }
                    else
                    {
                        System.Console.WriteLine("no await here");
                    }
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_AwaitForeachFollowedByAwait()
        {
            string source = """
            class C
            {
                public async System.Threading.Tasks.Task M()
                {
                    await foreach (var entry in GetEntriesAsync())
                    {
                        System.Console.WriteLine(entry);
                    }

                    await Task.Delay(1);
                }

                private static System.Collections.Generic.IAsyncEnumerable<int> GetEntriesAsync()
                {
                    yield return 1;
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_IfElseTerminalAwaits()
        {
            string source = """
            class C
            {
                {|AA0034:public async System.Threading.Tasks.Task M(int i)
                {
                    if (i > 1)
                    {
                        await Task.Delay(2);
                    }
                    else
                    {
                        await Task.Delay(1);
                    }
                }|}
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_ValueTaskToTask()
        {
            string source = """
            class C
            {
                public static System.Threading.Tasks.Task WriteAsync()
                {
                    return System.Threading.Tasks.ValueTask.CompletedTask;
                }

                public async System.Threading.Tasks.Task M()
                {
                    await WriteAsync();
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UnnecessaryAsyncAnalyzer>(source);
        }

        [Fact]
        public async Task FullMessage_IsAsserted()
        {
            string source = "class C { public async Task M() { await Task.Delay(1); } }";
            string method = "public async Task M() { await Task.Delay(1); }";

            Assert.True(await AnalyzerTest.VerifyAnalyzerWithMessageAsync<UnnecessaryAsyncAnalyzer>(
                "AA0034",
                source,
                method,
                "Consider making this method synchronous: M"));
        }
    }
}
