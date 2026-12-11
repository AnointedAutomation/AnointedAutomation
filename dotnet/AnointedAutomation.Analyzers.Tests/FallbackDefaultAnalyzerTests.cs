// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0004 reports every fallback form, accepts the fail-fast throw form and the statement-level delegate
    /// invocation, honours each of its options, and ships no code fix.
    /// </summary>
    public class FallbackDefaultAnalyzerTests
    {
        /// <summary>
        /// Proves <c>name ?? ""</c> reports on the <c>??</c> token: an empty string hides the missing value.
        /// </summary>
        [Fact]
        public async Task CoalesceEmptyString_Reports()
        {
            string source = @"class C
{
    string M(string? name)
    {
        return name {|AA0004:??|} """";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>count ?? 0</c> reports on the <c>??</c> token: zero is a fallback, not a failure.
        /// </summary>
        [Fact]
        public async Task CoalesceZero_Reports()
        {
            string source = @"class C
{
    int M(int? count)
    {
        return count {|AA0004:??|} 0;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves a coalesce against another field (<c>url ?? DefaultUrl</c>) reports: a second value is still a
        /// fallback.
        /// </summary>
        [Fact]
        public async Task CoalesceField_Reports()
        {
            string source = @"class C
{
    private const string DefaultUrl = ""https://example.com"";

    string M(string? url)
    {
        return url {|AA0004:??|} DefaultUrl;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>list ?? new List&lt;string&gt;()</c> reports: an empty collection is the fallback that hides a
        /// missing input.
        /// </summary>
        [Fact]
        public async Task CoalesceNewList_Reports()
        {
            string source = @"using System.Collections.Generic;

class C
{
    List<string> M(List<string>? list)
    {
        return list {|AA0004:??|} new List<string>();
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves an awaited call with a fallback (<c>await Load() ?? fallback</c>) reports.
        /// </summary>
        [Fact]
        public async Task CoalesceAwait_Reports()
        {
            string source = @"using System.Threading.Tasks;

class C
{
    async Task<string> M()
    {
        return await Load() {|AA0004:??|} ""fallback"";
    }

    Task<string?> Load()
    {
        return Task.FromResult<string?>(null);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves a conditional member access (<c>a?.B</c>) reports on its <c>?</c> token.
        /// </summary>
        [Fact]
        public async Task ConditionalMember_Reports()
        {
            string source = @"class C
{
    int? M(string? text)
    {
        return text{|AA0004:?|}.Length;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves a conditional method call (<c>a?.B()</c>) reports, because the call is skipped and the result is
        /// null instead of failing.
        /// </summary>
        [Fact]
        public async Task ConditionalInvocation_Reports()
        {
            string source = @"class C
{
    int? M(string? text)
    {
        return text{|AA0004:?|}.GetHashCode();
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves a conditional element access (<c>a?[0]</c>) reports on its <c>?</c> token.
        /// </summary>
        [Fact]
        public async Task ConditionalElement_Reports()
        {
            string source = @"class C
{
    int? M(int[]? items)
    {
        return items{|AA0004:?|}[0];
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>a?.B ?? c</c> reports two diagnostics at their exact spans: one on <c>?</c> and one on
        /// <c>??</c>, because both operators hide a missing value.
        /// </summary>
        [Fact]
        public async Task ConditionalThenCoalesce_ReportsTwoExactSpans()
        {
            string source = @"class C
{
    string M(Item? item)
    {
        return item{|AA0004:?|}.Name {|AA0004:??|} ""none"";
    }
}

class Item
{
    public string? Name { get; set; }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>x ??= value</c> reports by default, on the <c>??=</c> token.
        /// </summary>
        [Fact]
        public async Task CoalesceAssignment_DefaultOption_Reports()
        {
            string source = @"class C
{
    private string? value;

    void M()
    {
        value {|AA0004:??=|} ""x"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves a delegate invocation used as a value (<c>bool? r = f?.Invoke();</c>) reports even with the
        /// delegate option on: the result is consumed, so the call is not the idiom.
        /// </summary>
        [Fact]
        public async Task DelegateInvokeAsExpressionValue_Reports()
        {
            string source = @"using System;

class C
{
    bool? M(Func<bool>? f)
    {
        bool? result = f{|AA0004:?|}.Invoke();
        return result;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>x ?? throw ...</c> is compliant: it fails fast instead of substituting a value.
        /// </summary>
        [Fact]
        public async Task CoalesceThrow_NoDiagnostic()
        {
            string source = @"using System;

class C
{
    string M(string? name)
    {
        return name ?? throw new ArgumentNullException(nameof(name));
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves a <c>ThrowIfNull</c> guard call is compliant: the guard is the goal, not a fallback operator. The
        /// test declares the helper because the test reference assemblies predate
        /// <c>ArgumentNullException.ThrowIfNull</c>; the analyzer only registers operator operations, so a call is
        /// never reported whatever assembly defines it.
        /// </summary>
        [Fact]
        public async Task ThrowIfNull_NoDiagnostic()
        {
            string source = @"using System;

class C
{
    string M(string? name)
    {
        Guard.ThrowIfNull(name);
        return name;
    }
}

static class Guard
{
    public static void ThrowIfNull(object? value)
    {
        if (value == null)
        {
            throw new ArgumentNullException(nameof(value));
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves an explicit <c>if (x == null) throw ...</c> guard is compliant: the check is the rule's goal.
        /// </summary>
        [Fact]
        public async Task IfNullThrow_NoDiagnostic()
        {
            string source = @"using System;

class C
{
    string M(string? name)
    {
        if (name == null)
        {
            throw new ArgumentNullException(nameof(name));
        }

        return name;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves a statement-level event invocation (<c>Changed?.Invoke(this, e)</c>) is allowed by default: that
        /// <c>?.</c> is how an event is raised, not a fallback for a value.
        /// </summary>
        [Fact]
        public async Task EventInvokeStatement_NoDiagnostic()
        {
            string source = @"using System;

class C
{
    public event EventHandler? Changed;

    void M()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves generated code is never reported, even when only the file name says so.
        /// </summary>
        [Fact]
        public async Task GeneratedFile_NoDiagnostic()
        {
            string source = @"class C
{
    string M(string? name)
    {
        return name ?? """";
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<FallbackDefaultAnalyzer>("X.g.cs", source);
        }

        /// <summary>
        /// Proves <c>aa0004.allow_delegate_invoke = false</c> reports the event invocation, on the <c>?</c> token.
        /// </summary>
        [Fact]
        public async Task AllowDelegateInvokeFalse_EventInvoke_Reports()
        {
            string source = @"using System;

class C
{
    public event EventHandler? Changed;

    void M()
    {
        Changed{|AA0004:?|}.Invoke(this, EventArgs.Empty);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(
                source,
                settings: "aa0004.allow_delegate_invoke = false");
        }

        /// <summary>
        /// Proves lazy initialization with <c>??=</c> is allowed when
        /// <c>aa0004.allow_null_coalescing_assignment = true</c>.
        /// </summary>
        [Fact]
        public async Task AllowCoalesceAssignmentTrue_NoDiagnostic()
        {
            string source = @"class C
{
    private string? cache;

    string M()
    {
        cache ??= Create();
        return cache;
    }

    string Create() => """";
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(
                source,
                settings: "aa0004.allow_null_coalescing_assignment = true");
        }

        /// <summary>
        /// Proves a test project is exempt when <c>aa0004.allow_in_tests = true</c>.
        /// </summary>
        [Fact]
        public async Task AllowInTestsTrue_TestProject_NoDiagnostic()
        {
            string source = @"class C
{
    string M(string? name)
    {
        return name ?? """";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(
                source,
                settings: "aa0004.allow_in_tests = true",
                assemblyName: "Company.Tests");
        }

        /// <summary>
        /// Proves a test project still reports with the default <c>aa0004.allow_in_tests = false</c>, so the
        /// exemption is opt-in.
        /// </summary>
        [Fact]
        public async Task AllowInTestsFalse_TestProject_Reports()
        {
            string source = @"class C
{
    string M(string? name)
    {
        return name {|AA0004:??|} """";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source, assemblyName: "Company.Tests");
        }

        /// <summary>
        /// Proves a malformed option is not ignored: AA9000 names the key and the value, the rule keeps its default
        /// and still reports the fallback.
        /// </summary>
        [Fact]
        public async Task MalformedOption_ReportsAA9000()
        {
            string source = @"class C
{
    int? M(string? text)
    {
        return text{|AA0004:?|}.Length;
    }
}";

            CSharpAnalyzerTest<FallbackDefaultAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<FallbackDefaultAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader + "aa0004.allow_delegate_invoke = maybe"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(FallbackDefaultAnalyzer.AllowDelegateInvokeKey, "maybe"));
            test.SolutionTransforms.Add(AnalyzerTest.UseLatestLanguageVersion);
            await test.RunAsync();
        }

        /// <summary>
        /// Proves no code fix is registered for AA0004: which exception to throw and which message to use is a
        /// design choice, so the rule only reports.
        /// </summary>
        [Fact]
        public void NoCodeFixProvider_ForAA0004()
        {
            Assembly assembly = typeof(CodeFixes::AnointedAutomation.Analyzers.CodeFixes.ExplicitTypeCodeFixProvider).Assembly;
            foreach (Type type in assembly.GetTypes())
            {
                if (type.IsAbstract || !typeof(CodeFixProvider).IsAssignableFrom(type))
                {
                    continue;
                }

                CodeFixProvider provider = (CodeFixProvider)Activator.CreateInstance(type)!;
                Assert.DoesNotContain(DiagnosticIds.Rule4, provider.FixableDiagnosticIds);
            }
        }
    }
}
