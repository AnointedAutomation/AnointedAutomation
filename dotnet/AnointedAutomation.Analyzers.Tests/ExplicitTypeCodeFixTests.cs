// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.ExplicitTypeCodeFixProvider;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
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
        /// Proves a type from another namespace is shortened when its <c>using</c> is already present.
        /// </summary>
        [Fact]
        public async Task OtherNamespaceWithUsing_IsShortened()
        {
            string source = @"using System.Text;

class C
{
    void M()
    {
        {|AA0001:var|} builder = new StringBuilder();
    }
}";

            string fixedSource = @"using System.Text;

class C
{
    void M()
    {
        StringBuilder builder = new StringBuilder();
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
        /// Proves the deconstruction form gets no fix: <c>var (a, b)</c> has no single type token to replace, so the
        /// diagnostic stays rather than the fix writing a tuple type over the keyword.
        /// </summary>
        [Fact]
        public async Task Deconstruction_NoFixOffered()
        {
            string source = @"class C
{
    void M((int, string) pair)
    {
        var (number, text) = pair;
    }
}";

            using AdhocWorkspace workspace = new AdhocWorkspace();
            Project project = workspace.AddProject("Test", LanguageNames.CSharp);
            Document document = workspace.AddDocument(project.Id, "Test.cs", SourceText.From(source));
            SyntaxNode root = (await document.GetSyntaxRootAsync())!;
            IdentifierNameSyntax varType = root.DescendantNodes().OfType<IdentifierNameSyntax>().Single(node => node.IsVar);

            Diagnostic diagnostic = Diagnostic.Create(
                new DiagnosticDescriptor("AA0001", "Use an explicit type", "Use an explicit type", "Test", DiagnosticSeverity.Warning, isEnabledByDefault: true),
                varType.Identifier.GetLocation());

            List<CodeAction> actions = new List<CodeAction>();
            CodeFixProvider provider = new CodeFix();
            await provider.RegisterCodeFixesAsync(
                new CodeFixContext(
                    document,
                    diagnostic,
                    (action, _) => actions.Add(action),
                    CancellationToken.None));

            Assert.Empty(actions);
        }

        /// <summary>
        /// Proves the batch fixer (Fix All over a document) rewrites all five declarations in one pass, not just the
        /// one the single fix was offered for.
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

            await AnalyzerTest.VerifyFixAllAsync<ExplicitTypeAnalyzer, CodeFix>(source, fixedSource);
        }
    }
}
