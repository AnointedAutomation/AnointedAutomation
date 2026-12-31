// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0008, AA0009 and AA0010 report what their docs pages describe and nothing else.
    /// </summary>
    public class DocCommentAnalyzerTests
    {
        /// <summary>AA0008 reports a type without a doc comment.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task ClassWithoutDoc_ReportsAA0008() => Verify("class {|AA0008:C|} { }");

        /// <summary>AA0008 reports every accessibility and static members.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task PrivateAndStaticMembersWithoutDoc_ReportAA0008() => Verify(@"
/// <summary>C.</summary>
class C
{
    void {|AA0008:M|}() { }
    static void {|AA0008:S|}() { }
    public {|AA0008:C|}() { }
    int {|AA0008:P|} { get; set; }
    event System.Action {|AA0008:E|};
    public static C operator {|AA0008:+|}(C left, C right) => left;
}");

        /// <summary>A record's primary constructor and positional properties are not reported a second time.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task DocumentedPrimaryConstructorType_NoDiagnostic() => Verify(@"
/// <summary>R.</summary>
/// <param name=""Value"">The value.</param>
record R(int Value);
namespace System.Runtime.CompilerServices
{
    /// <summary>Init.</summary>
    static class IsExternalInit { }
}");

        /// <summary>A local function and a lambda need no doc comment.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task LocalFunctionWithoutDoc_NoDiagnostic() => Verify(@"
/// <summary>C.</summary>
class C
{
    /// <summary>M.</summary>
    void M()
    {
        void Local() { }
        System.Action lambda = () => Local();
        lambda();
    }
}");

        /// <summary>A generated file is skipped.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task GeneratedCode_NoDiagnostic() =>
            AnalyzerTest.VerifyAnalyzerInFileAsync<DocCommentAnalyzer>("X.g.cs", "class C { void M() { } }");

        /// <summary>Only one part of a partial type needs the doc comment.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task PartialTypeDocumentedOnSecondPart_NoDiagnostic() => Verify(@"
partial class C { }
/// <summary>C.</summary>
partial class C { }");

        /// <summary>AA0008 does not depend on the project generating a documentation file.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task DocumentationModeNone_ReadsTripleSlashComments()
        {
            CSharpAnalyzerTest<DocCommentAnalyzer, DefaultVerifier> test = new CSharpAnalyzerTest<DocCommentAnalyzer, DefaultVerifier>
            {
                TestCode = @"
/// <summary>C.</summary>
class C
{
    /// {|AA0009:<summary></summary>|}
    void M() { }

    //// not a doc comment
    void {|AA0008:N|}() { }
}"
            };

            return AnalyzerTest.VerifyAsync(
                test,
                (solution, projectId) => solution.WithProjectParseOptions(
                    projectId,
                    new CSharpParseOptions(LanguageVersion.Latest, DocumentationMode.None)));
        }

        /// <summary>AA0009 reports a blank summary.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task EmptySummary_ReportsAA0009() => Verify(@"
/// {|AA0009:<summary>   </summary>|}
class C { }");

        /// <summary>AA0009 reports each blank param, typeparam and returns element.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task WhitespaceOnlyElements_ReportAA0009() => Verify(@"
/// <summary>C.</summary>
class C
{
    /// <summary>M.</summary>
    /// {|AA0009:<typeparam name=""T""> </typeparam>|}
    /// {|AA0009:<param name=""x""> </param>|}
    /// {|AA0009:<returns/>|}
    int M<T>(int x) => x;
}");

        /// <summary>A see or c child counts as content.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task SummaryWithOnlySeeCref_NoDiagnostic() => Verify(@"
/// <summary><see cref=""C""/></summary>
class C
{
    /// <summary><c>x</c></summary>
    void M() { }
}");

        /// <summary>AA0010 reports a parameter and a type parameter without a tag.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task MissingParamTag_ReportsAA0010() => Verify(@"
/// <summary>C.</summary>
class C
{
    /// <summary>M.</summary>
    void {|AA0010:M|}(int x) { }

    /// <summary>N.</summary>
    void {|AA0010:N|}<T>() { }
}");

        /// <summary>AA0010 reports a tag that names nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task StaleParamName_ReportsAA0010() => Verify(@"
/// <summary>C.</summary>
class C
{
    /// <summary>M.</summary>
    /// {|AA0010:<param name=""gone"">Gone.</param>|}
    /// {|AA0010:<typeparam name=""T"">T.</typeparam>|}
    void M() { }
}");

        /// <summary>AA0010 reports a value returned without a returns element, including Task of T and indexers.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task ValueWithoutReturns_ReportsAA0010() => Verify(@"
using System.Threading.Tasks;
/// <summary>C.</summary>
class C
{
    /// <summary>M.</summary>
    int {|AA0010:M|}() => 0;

    /// <summary>N.</summary>
    Task<int> {|AA0010:N|}() => Task.FromResult(0);

    /// <summary>I.</summary>
    /// <param name=""i"">I.</param>
    int {|AA0010:this|}[int i] => i;
}");

        /// <summary>AA0010 reports a returns element on void, Task and constructors.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task ReturnsWithoutValue_ReportsAA0010() => Verify(@"
using System.Threading.Tasks;
/// <summary>C.</summary>
class C
{
    /// <summary>C.</summary>
    /// {|AA0010:<returns>No.</returns>|}
    C() { }

    /// <summary>M.</summary>
    /// {|AA0010:<returns>No.</returns>|}
    void M() { }

    /// <summary>N.</summary>
    /// {|AA0010:<returns>No.</returns>|}
    Task N() => Task.CompletedTask;
}");

        /// <summary>A property needs only a summary.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task PropertyWithSummaryOnly_NoDiagnostic() => Verify(@"
/// <summary>C.</summary>
class C
{
    /// <summary>P.</summary>
    int P { get; }
}");

        /// <summary>A complete doc comment reports nothing.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task FullyDocumentedMethod_NoDiagnostic() => Verify(@"
/// <summary>C.</summary>
/// <typeparam name=""TKey"">The key.</typeparam>
class C<TKey>
{
    /// <summary>M.</summary>
    /// <typeparam name=""T"">The type.</typeparam>
    /// <param name=""x"">The input.</param>
    /// <returns>The input.</returns>
    T M<T>(T x) => x;
}");

        /// <summary>inheritdoc is complete on an override and on an interface implementation.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task InheritDocWithBase_NoDiagnostic() => Verify(@"
/// <summary>I.</summary>
interface I
{
    /// <summary>N.</summary>
    /// <param name=""x"">X.</param>
    void N(int x);
}

/// <summary>C.</summary>
class C : I
{
    /// <inheritdoc/>
    public override string ToString() => string.Empty;

    /// <inheritdoc/>
    public void N(int x) { }
}");

        /// <summary>AA0010 reports inheritdoc with nothing to inherit.</summary>
        /// <returns>A task that completes when the test has run.</returns>
        [Fact]
        public Task InheritDocWithoutBase_ReportsAA0010() => Verify(@"
/// <summary>C.</summary>
class C
{
    /// {|AA0010:<inheritdoc/>|}
    void M() { }
}");

        /// <summary>Runs the analyzer over a source file.</summary>
        /// <param name="source">The test source with markup.</param>
        /// <returns>A task that completes when the test has run.</returns>
        private static Task Verify(string source) => AnalyzerTest.VerifyAnalyzerAsync<DocCommentAnalyzer>(source);
    }
}
