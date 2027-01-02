// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from Meziantou.Analyzer MA0158 tests, Copyright (c) Meziantou, licensed under MIT. Modified by Anointed Automation.

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    public class UseLockTypeAnalyzerTests
    {
        [Fact]
        public async Task Reports_FieldUsedInLock()
        {
            string source = """
            class C
            {
                private object {|AA0033:_lock|} = new object();

                public void M() { lock (_lock) { } }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_UnusedNewObject()
        {
            string source = """
            class C
            {
                private object _lock = new object();
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_LocalUsedInLock()
        {
            string source = """
            class C
            {
                public void M()
                {
                    object {|AA0033:o|} = new object();
                    lock (o) { }
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_LocalTargetTypedNewInLock()
        {
            string source = """
            class C
            {
                public void M()
                {
                    object {|AA0033:o|} = new();
                    lock (o) { }
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_FieldTargetTypedNewInLock()
        {
            string source = """
            class C
            {
                private object {|AA0033:_lock|} = new();

                public void M() { lock (_lock) { } }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_LocalWithIncompatibleInitializer()
        {
            string source = """
            class C
            {
                public void M(object value)
                {
                    object o = value;
                    lock (o) { }
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_FieldWithIncompatibleInitializer()
        {
            string source = """
            class C
            {
                private object _lock = CreateGate();

                static object CreateGate() => new object();

                public void M() { lock (_lock) { } }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_FieldInitializedInConstructor()
        {
            string source = """
            class C
            {
                private readonly object {|AA0033:_lock|};

                public C()
                {
                    _lock = new object();
                }

                public void M() { lock (_lock) { } }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_PublicField()
        {
            string source = """
            public class C
            {
                public object _lock = new object();

                public void M() { lock (_lock) { } }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_PrivateFieldInPublicType()
        {
            string source = """
            public class C
            {
                private object {|AA0033:_lock|} = new object();

                public void M() { lock (_lock) { } }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task Reports_LocalUsedInLambdaAndLock()
        {
            string source = """
            class C
            {
                public System.Threading.Tasks.Task M()
                {
                    object {|AA0033:o|} = new object();
                    System.Threading.Tasks.Task.Run(() => { lock (o) { } });
                    lock (o) { }
                    return Task.CompletedTask;
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_LocalWithOtherUsageOnly()
        {
            string source = """
            class C
            {
                public void M()
                {
                    object o = new object();
                    o.ToString();
                }
            }
            """;

            await AnalyzerTest.VerifyAnalyzerAsync<UseLockTypeAnalyzer>(source);
        }

        [Fact]
        public async Task DoesNotReport_WhenLanguageVersionIsBelowCSharp13()
        {
            string source = """
                class C
                {
                    private object _lock = new object();

                    public void M() { lock (_lock) { } }
                }
                """;

            var test = new CSharpAnalyzerTest<UseLockTypeAnalyzer, DefaultVerifier>
            {
                TestCode = source,
            };

            test.SolutionTransforms.Add((solution, projectId) =>
            {
                string dir = "/usr/share/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.16/ref/net10.0";
                var refs = Directory.GetFiles(dir, "*.dll").Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToArray();
                return solution.WithProjectMetadataReferences(projectId, refs);
            });

            test.SolutionTransforms.Add((solution, projectId) =>
            {
                Project? project = solution.GetProject(projectId);
                if (project == null)
                {
                    return solution;
                }

                if (project.ParseOptions is not CSharpParseOptions options)
                {
                    return solution;
                }

                return solution.WithProjectParseOptions(projectId, options.WithLanguageVersion(LanguageVersion.CSharp12));
            });

            await test.RunAsync();
            Assert.Contains("object _lock", source);
        }

        [Fact]
        public async Task FullMessage_IsAsserted()
        {
            string source = """
            class C
            {
                private object _lock = new object();

                public void M() { lock (_lock) { } }
            }
            """;

            Assert.True(await AnalyzerTest.VerifyAnalyzerWithMessageAsync<UseLockTypeAnalyzer>(
                "AA0033",
                source,
                "_lock",
                "Use System.Threading.Lock instead of object"));
        }
    }
}
