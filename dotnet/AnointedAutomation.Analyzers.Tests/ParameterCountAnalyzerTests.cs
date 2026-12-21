// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0019 reports a method, constructor, local function or delegate with more than the maximum parameters
    /// unless a same-named overload with at most the maximum and at least the same accessibility exists, and skips
    /// overrides, interface implementations and generated code.
    /// </summary>
    public class ParameterCountAnalyzerTests
    {
        /// <summary>
        /// Proves a method with 8 parameters and no overload reports on its name.
        /// </summary>
        [Fact]
        public async Task EightParametersNoOverload_Reports()
        {
            string source = @"class C
{
    void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a smaller same-named overload with the same accessibility clears the report.
        /// </summary>
        [Fact]
        public async Task EightParametersWithSevenParameterOverload_NoReport()
        {
            string source = @"class C
{
    void M(int a, int b, int c, int d, int e, int f, int g, int h) { }
    void M(int a, int b, int c, int d, int e, int f, int g) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a private smaller overload does not clear a public method: callers outside the type have no smaller option.
        /// </summary>
        [Fact]
        public async Task SmallerOverloadWithNarrowerAccessibility_Reports()
        {
            string source = @"public class C
{
    public void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g, int h) { }
    private void M(int a, int b, int c, int d, int e, int f, int g) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a wider smaller overload clears an internal method.
        /// </summary>
        [Fact]
        public async Task SmallerOverloadWithWiderAccessibility_NoReport()
        {
            string source = @"public class C
{
    internal void M(int a, int b, int c, int d, int e, int f, int g, int h) { }
    public void M(int a, int b, int c, int d, int e, int f, int g) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a smaller method with another name is not an overload.
        /// </summary>
        [Fact]
        public async Task SmallerOverloadWithOtherName_Reports()
        {
            string source = @"class C
{
    void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g, int h) { }
    void N(int a, int b, int c, int d, int e, int f, int g) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves an accessible overload inherited from a base type counts.
        /// </summary>
        [Fact]
        public async Task SmallerOverloadInBaseType_NoReport()
        {
            string source = @"class B
{
    protected void M(int a, int b, int c, int d, int e, int f, int g) { }
}
class C : B
{
    protected void M(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a base overload the type cannot access does not count.
        /// </summary>
        [Fact]
        public async Task PrivateOverloadInBaseType_Reports()
        {
            string source = @"class B
{
    private void M(int a, int b, int c, int d, int e, int f, int g) { }
}
class C : B
{
    private void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a constructor with 8 parameters and no other constructor reports.
        /// </summary>
        [Fact]
        public async Task ConstructorEightParametersNoOverload_Reports()
        {
            string source = @"class C
{
    public {|AA0019:C|}(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves another constructor with at most 7 parameters clears the report.
        /// </summary>
        [Fact]
        public async Task ConstructorWithSmallerConstructor_NoReport()
        {
            string source = @"class C
{
    public C(int a, int b, int c, int d, int e, int f, int g, int h) { }
    public C(int a) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a private smaller constructor does not clear a public one.
        /// </summary>
        [Fact]
        public async Task ConstructorSmallerOverloadNarrower_Reports()
        {
            string source = @"class C
{
    public {|AA0019:C|}(int a, int b, int c, int d, int e, int f, int g, int h) { }
    private C(int a) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a class primary constructor with 8 parameters and no other constructor reports.
        /// </summary>
        [Fact]
        public async Task PrimaryConstructorEightParameters_Reports()
        {
            string source = @"class {|AA0019:R|}(int a, int b, int c, int d, int e, int f, int g, int h);";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves an override is skipped: only the base declaration that fixes the signature is reported.
        /// </summary>
        [Fact]
        public async Task Override_Skipped()
        {
            string source = @"abstract class B
{
    public abstract void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g, int h);
}
class C : B
{
    public override void M(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a method that implements an interface member is skipped.
        /// </summary>
        [Fact]
        public async Task ImplicitInterfaceImplementation_Skipped()
        {
            string source = @"interface I
{
    void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g, int h);
}
class C : I
{
    public void M(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves an explicit interface implementation is skipped.
        /// </summary>
        [Fact]
        public async Task ExplicitInterfaceImplementation_Skipped()
        {
            string source = @"interface I
{
    void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g, int h);
}
class C : I
{
    void I.M(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves the interface declaration that fixes the signature is itself reported.
        /// </summary>
        [Fact]
        public async Task InterfaceMemberItself_Reports()
        {
            string source = @"interface I
{
    void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g, int h);
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves 7 parameters is within the limit.
        /// </summary>
        [Fact]
        public async Task ExactlySevenParameters_NoReport()
        {
            string source = @"class C
{
    void M(int a, int b, int c, int d, int e, int f, int g) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves optional and caller-info parameters count toward the maximum.
        /// </summary>
        [Fact]
        public async Task CallerInfoParametersCounted_Reports()
        {
            string source = @"using System.Runtime.CompilerServices;
class C
{
    void {|AA0019:M|}(int a, int b, int c, int d, [CallerMemberName] string member = null, [CallerFilePath] string path = null, [CallerLineNumber] int line = 0, int h = 0) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a local function has no overloads, so 8 parameters reports.
        /// </summary>
        [Fact]
        public async Task LocalFunctionEightParameters_Reports()
        {
            string source = @"class C
{
    void M()
    {
        void {|AA0019:Local|}(int a, int b, int c, int d, int e, int f, int g, int h) { }
        Local(1, 2, 3, 4, 5, 6, 7, 8);
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves a delegate with 8 parameters reports on the delegate name.
        /// </summary>
        [Fact]
        public async Task DelegateEightParameters_Reports()
        {
            string source = @"delegate void {|AA0019:Callback|}(int a, int b, int c, int d, int e, int f, int g, int h);";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source);
        }

        /// <summary>
        /// Proves nothing is reported in generated code.
        /// </summary>
        [Fact]
        public async Task GeneratedFile_Skipped()
        {
            string source = @"class C
{
    void M(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<ParameterCountAnalyzer>("C.g.cs", source);
        }

        /// <summary>
        /// Proves aa0019.max_parameters raises the maximum.
        /// </summary>
        [Fact]
        public async Task OptionRaisesMaximum_NoReport()
        {
            string source = @"class C
{
    void M(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source, settings: "aa0019.max_parameters = 8");
        }

        /// <summary>
        /// Proves aa0019.max_parameters can lower the maximum.
        /// </summary>
        [Fact]
        public async Task OptionLowersMaximum_Reports()
        {
            string source = @"class C
{
    void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g) { }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<ParameterCountAnalyzer>(source, settings: "aa0019.max_parameters = 6");
        }

        /// <summary>
        /// Proves a malformed option keeps the default of 7 and reports AA9000 with the key and the value.
        /// </summary>
        [Fact]
        public async Task OptionMalformed_ReportsInvalidOptionAndKeepsDefault()
        {
            string source = @"class C
{
    void {|AA0019:M|}(int a, int b, int c, int d, int e, int f, int g, int h) { }
}";

            CSharpAnalyzerTest<ParameterCountAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<ParameterCountAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader + "aa0019.max_parameters = many"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(ParameterCountAnalyzer.MaxParametersKey, "many"));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }
    }
}
