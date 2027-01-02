// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves AA0025 reports a string literal that appears at least the configured number of times within one named
    /// type, once at its first occurrence, and skips literals that are configuration-like or inside an interpolated
    /// string.
    /// </summary>
    public class DuplicateStringLiteralAnalyzerTests
    {
        /// <summary>
        /// Proves three copies of a literal report once, at the first occurrence.
        /// </summary>
        [Fact]
        public async Task ThreeCopies_ReportsFirst()
        {
            string source = @"class C
{
    void M()
    {
        string a = {|AA0025:""hello""|};
        string b = ""hello"";
        string c = ""hello"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(source);
        }

        /// <summary>
        /// Proves two copies are below the default minimum of three and are not reported.
        /// </summary>
        [Fact]
        public async Task TwoCopies_NoReport()
        {
            string source = @"class C
{
    void M()
    {
        string a = ""hello"";
        string b = ""hello"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(source);
        }

        /// <summary>
        /// Proves a four-character literal is below the default minimum length of five and is not reported.
        /// </summary>
        [Fact]
        public async Task FourCharLiteral_NoReport()
        {
            string source = @"class C
{
    void M()
    {
        string a = ""abcd"";
        string b = ""abcd"";
        string c = ""abcd"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(source);
        }

        /// <summary>
        /// Proves attribute arguments, const initializers and nameof arguments do not add occurrences.
        /// </summary>
        [Fact]
        public async Task AttributeAndConstAndNameof_Skipped()
        {
            string source = @"using System;

class MarkerAttribute : Attribute
{
    public MarkerAttribute(string text) { }
}

[Marker(""hello"")]
class C
{
    private const string Value = ""hello"";

    void M()
    {
        string name = nameof(C);
        string a = ""hello"";
        string b = ""hello"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(source);
        }

        /// <summary>
        /// Proves case labels, pattern constants and literals inside interpolated strings do not add occurrences.
        /// </summary>
        [Fact]
        public async Task CaseAndPatternAndInterpolated_Skipped()
        {
            string source = @"class C
{
    void M(string value)
    {
        switch (value)
        {
            case ""hello"":
                break;
        }

        bool match = value is ""hello"";
        string interpolated = $""hello and {value}"";
        string a = ""hello"";
        string b = ""hello"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(source);
        }

        /// <summary>
        /// Proves regular, verbatim and raw string literals with the same value count together.
        /// </summary>
        [Fact]
        public async Task VerbatimAndRawLiterals_CountTogether()
        {
            string source = @"class C
{
    void M()
    {
        string a = {|AA0025:""hello""|};
        string b = @""hello"";
        string c = """"""hello"""""";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(source);
        }

        /// <summary>
        /// Proves all parts of a partial type count together and the first occurrence across the parts is reported.
        /// </summary>
        [Fact]
        public async Task PartialType_CountsAcrossParts()
        {
            string source = @"partial class C
{
    void M1()
    {
        string a = {|AA0025:""hello""|};
    }
}

partial class C
{
    void M2()
    {
        string b = ""hello"";
        string c = ""hello"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(source);
        }

        /// <summary>
        /// Proves a nested type is counted on its own, so copies split between an outer and a nested type do not combine.
        /// </summary>
        [Fact]
        public async Task NestedType_CountedSeparately()
        {
            string source = @"class Outer
{
    void M()
    {
        string a = ""hello"";
        string b = ""hello"";
    }

    class Inner
    {
        void M()
        {
            string c = ""hello"";
        }
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(source);
        }

        /// <summary>
        /// Proves aa0025.min_occurrences lowers the minimum to two.
        /// </summary>
        [Fact]
        public async Task Option_MinOccurrences2()
        {
            string source = @"class C
{
    void M()
    {
        string a = {|AA0025:""hello""|};
        string b = ""hello"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(
                source,
                settings: "aa0025.min_occurrences = 2");
        }

        /// <summary>
        /// Proves a malformed option keeps its default and reports AA9000 with the key and the value.
        /// </summary>
        [Fact]
        public async Task Option_Malformed_AA9000()
        {
            string source = @"class C
{
    void M()
    {
        string a = {|AA0025:""hello""|};
        string b = ""hello"";
        string c = ""hello"";
    }
}";

            CSharpAnalyzerTest<DuplicateStringLiteralAnalyzer, DefaultVerifier> test =
                new CSharpAnalyzerTest<DuplicateStringLiteralAnalyzer, DefaultVerifier>
                {
                    TestCode = source
                };

            test.TestState.AnalyzerConfigFiles.Add((
                "/.editorconfig",
                AnalyzerTest.EditorConfigHeader + "aa0025.min_occurrences = many"));
            test.TestState.ExpectedDiagnostics.Add(
                new DiagnosticResult(DiagnosticIds.InvalidOption, DiagnosticSeverity.Error)
                    .WithArguments(DuplicateStringLiteralAnalyzer.MinOccurrencesKey, "many"));
            await AnalyzerTest.VerifyAsync(test, AnalyzerTest.UseLatestLanguageVersion);
        }

        /// <summary>
        /// Proves nothing is reported in generated code.
        /// </summary>
        [Fact]
        public async Task GeneratedCode_NoReport()
        {
            string source = @"class C
{
    void M()
    {
        string a = ""hello"";
        string b = ""hello"";
        string c = ""hello"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerInFileAsync<DuplicateStringLiteralAnalyzer>("C.g.cs", source);
        }

        /// <summary>
        /// Proves a test project is not exempt from the rule.
        /// </summary>
        [Fact]
        public async Task TestProject_StillReports()
        {
            string source = @"class C
{
    void M()
    {
        string a = {|AA0025:""hello""|};
        string b = ""hello"";
        string c = ""hello"";
    }
}";

            await AnalyzerTest.VerifyAnalyzerAsync<DuplicateStringLiteralAnalyzer>(
                source,
                assemblyName: "Company.Product.Tests");
        }
    }
}
