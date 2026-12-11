// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Threading.Tasks;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.ExplicitTypeCodeFixProvider;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves the AA0001 code fix writes the inferred type, keeps usings and formatting, and fixes a document in one
    /// pass.
    /// </summary>
    public class ExplicitTypeCodeFixTests
    {
        /// <summary>
        /// Proves a built-in type is written as its keyword.
        /// </summary>
        [Fact]
        public async Task BuiltInType_IsRewritten()
        {
            string source = @"class C
{
    void M()
    {
        {|AA0001:var|} x = 1;
    }
}";

            string fixedSource = @"class C
{
    void M()
    {
        int x = 1;
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<ExplicitTypeAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves a generic type keeps its type arguments and uses the existing <c>using</c>.
        /// </summary>
        [Fact]
        public async Task GenericType_KeepsTheUsing()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M()
    {
        {|AA0001:var|} list = new List<string>();
    }
}";

            string fixedSource = @"using System.Collections.Generic;

class C
{
    void M()
    {
        List<string> list = new List<string>();
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<ExplicitTypeAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves a missing <c>using</c> produces the fully qualified type instead of an uncompilable short name.
        /// </summary>
        [Fact]
        public async Task MissingUsing_ProducesTheQualifiedType()
        {
            string source = @"class C
{
    void M()
    {
        {|AA0001:var|} list = new System.Collections.Generic.List<string>();
    }
}";

            string fixedSource = @"class C
{
    void M()
    {
        System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<ExplicitTypeAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the nullable reference type annotation is written, so enabling the rule does not change nullability.
        /// </summary>
        [Fact]
        public async Task NullableReferenceType_KeepsTheAnnotation()
        {
            string source = @"#nullable enable

class C
{
    string? GetText() => null;

    void M()
    {
        {|AA0001:var|} text = GetText();
    }
}";

            string fixedSource = @"#nullable enable

class C
{
    string? GetText() => null;

    void M()
    {
        string? text = GetText();
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<ExplicitTypeAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the foreach iteration variable is rewritten to its element type.
        /// </summary>
        [Fact]
        public async Task ForeachVariable_IsRewritten()
        {
            string source = @"using System.Collections.Generic;

class C
{
    void M(List<int> items)
    {
        foreach ({|AA0001:var|} item in items)
        {
        }
    }
}";

            string fixedSource = @"using System.Collections.Generic;

class C
{
    void M(List<int> items)
    {
        foreach (int item in items)
        {
        }
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<ExplicitTypeAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves an <c>out var</c> declaration is rewritten.
        /// </summary>
        [Fact]
        public async Task OutVar_IsRewritten()
        {
            string source = @"class C
{
    void M(string text)
    {
        if (int.TryParse(text, out {|AA0001:var|} number))
        {
        }
    }
}";

            string fixedSource = @"class C
{
    void M(string text)
    {
        if (int.TryParse(text, out int number))
        {
        }
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<ExplicitTypeAnalyzer, CodeFix>(source, fixedSource);
        }

        /// <summary>
        /// Proves the batch fixer rewrites every declaration in the document in one pass.
        /// </summary>
        [Fact]
        public async Task ManyDeclarations_AreAllRewritten()
        {
            string source = @"class C
{
    void M()
    {
        {|AA0001:var|} a = 1;
        {|AA0001:var|} b = ""text"";
        {|AA0001:var|} c = 2.5;
        {|AA0001:var|} d = true;
        {|AA0001:var|} e = 'x';
    }
}";

            string fixedSource = @"class C
{
    void M()
    {
        int a = 1;
        string b = ""text"";
        double c = 2.5;
        bool d = true;
        char e = 'x';
    }
}";

            await AnalyzerTest.VerifyCodeFixAsync<ExplicitTypeAnalyzer, CodeFix>(source, fixedSource);
        }
    }
}
