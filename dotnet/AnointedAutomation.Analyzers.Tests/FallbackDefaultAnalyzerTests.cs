// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0004 reports every fallback form, accepts the fail-fast throw form, and honours each of its options.
    /// </summary>
    public class FallbackDefaultAnalyzerTests
    {
        /// <summary>
        /// Proves <c>name ?? ""</c> reports, the fallback that hides a missing value.
        /// </summary>
        [Fact]
        public async Task CoalesceWithEmptyString_Reports()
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
        /// Proves <c>count ?? 0</c> reports.
        /// </summary>
        [Fact]
        public async Task CoalesceWithZero_Reports()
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
        /// Proves a coalesce between two values reports.
        /// </summary>
        [Fact]
        public async Task CoalesceBetweenValues_Reports()
        {
            string source = @"class C
{
    string M(string? a, string b)
    {
        return a {|AA0004:??|} b;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves a conditional access reports on its <c>?.</c> operator.
        /// </summary>
        [Fact]
        public async Task ConditionalAccess_Reports()
        {
            string source = @"class C
{
    int? M(string? text)
    {
        return text{|AA0004:?.|}Length;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>a?.B ?? c</c> reports both operators, because both hide a missing value.
        /// </summary>
        [Fact]
        public async Task ConditionalAccessWithCoalesce_ReportsBoth()
        {
            string source = @"class C
{
    string M(Item? item)
    {
        return item{|AA0004:?.|}Name {|AA0004:??|} ""none"";
    }
}

class Item
{
    public string Name { get; set; } = """";
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves <c>x ??= value</c> reports by default.
        /// </summary>
        [Fact]
        public async Task CoalesceAssignment_ReportsByDefault()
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
        /// Proves <c>x ?? throw ...</c> is compliant: it fails fast instead of substituting a value.
        /// </summary>
        [Fact]
        public async Task CoalesceWithThrow_NoDiagnostic()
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
        /// Proves a statement-level delegate invocation is allowed by default.
        /// </summary>
        [Fact]
        public async Task DelegateInvoke_NoDiagnosticByDefault()
        {
            string source = @"using System;

class C
{
    private Action? changed;

    void M()
    {
        changed?.Invoke();
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves the delegate-invoke allowance is an option: turning it off reports the call.
        /// </summary>
        [Fact]
        public async Task DelegateInvoke_ReportsWhenTheOptionIsOff()
        {
            string source = @"using System;

class C
{
    private Action? changed;

    void M()
    {
        changed{|AA0004:?.|}Invoke();
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(
                source,
                settings: "aa0004.allow_delegate_invoke = false");
        }

        /// <summary>
        /// Proves a conditional access used as a value still reports even with the delegate option on.
        /// </summary>
        [Fact]
        public async Task DelegateReadAsValue_Reports()
        {
            string source = @"using System;

class C
{
    private Action? changed;

    object M()
    {
        return changed{|AA0004:?.|}Target;
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }

        /// <summary>
        /// Proves lazy initialization with <c>??=</c> is allowed when the option is on.
        /// </summary>
        [Fact]
        public async Task CoalesceAssignmentAllowed_NoDiagnostic()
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
        /// Proves a test project still reports by default, because the exemption is off by default.
        /// </summary>
        [Fact]
        public async Task TestProject_ReportsByDefault()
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
        /// Proves a test project is exempt when the project asks for it.
        /// </summary>
        [Fact]
        public async Task TestProjectAllowed_NoDiagnostic()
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
        /// Proves generated code is never reported.
        /// </summary>
        [Fact]
        public async Task GeneratedFile_NoDiagnostic()
        {
            string source = @"// <auto-generated/>
class C
{
    string M(string? name)
    {
        return name ?? """";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<FallbackDefaultAnalyzer>(source);
        }
    }
}
