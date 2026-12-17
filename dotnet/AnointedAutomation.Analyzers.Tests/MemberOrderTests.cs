// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;
using Xunit;
using Fix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.MemberOrderCodeFixProvider;

namespace AnointedAutomation.Analyzers.Tests
{
    public sealed class MemberOrderTests
    {
        [Fact]
        public Task FixAllOrdersIndependentDeclarations()
        {
            const string source = "class {|AA0014:C|} { void B() { } void A() { } }\nclass {|AA0014:D|} { void Y() { } void X() { } }";
            const string expected = "class C { void A() { } void B() { } }\nclass D { void X() { } void Y() { } }";
            return AnalyzerTest.VerifyFixAllAsync<MemberOrderAnalyzer, Fix>(source, expected);
        }

        [Fact]
        public Task IgnoresGeneratedTypes() =>
            AnalyzerTest.VerifyAnalyzerInFileAsync<MemberOrderAnalyzer>("Auto.g.cs", "class C { void Z() {} void A() {} }");

        [Theory]
        [InlineData("AA0011", "public int Z;", "public readonly object B;")]
        [InlineData("AA0011", "public static int A;", "public static readonly int B;")]
        [InlineData("AA0011", "public readonly int A;", "public static int B;")]
        [InlineData("AA0011", "private int A => 2;", "internal int Z => 1;")]
        [InlineData("AA0011", "public event System.Action Z { add { } remove { } }", "public event System.Action A { add { } remove { } }")]
        [InlineData("AA0015", "public readonly string A;", "public readonly int Z;")]
        [InlineData("AA0011", "private void A() { }", "public void Z() { }")]
        [InlineData("AA0011", "protected void A() { }", "public void Z() { }")]
        [InlineData("AA0011", "public int X { get; }", "public C() { }")]
        [InlineData("AA0011", "public int Z;", "public const int Zed = 1;")]
        [InlineData("AA0012", "public int Zebra;", "public int apple;")]
        [InlineData("AA0013", "protected int Z => 1;", "protected int A => 2;")]
        [InlineData("AA0014", "protected void Z() { }", "protected void A() { }")]
        [InlineData("AA0015", "public object A;", "public System.DateTime Z;")]
        [InlineData("AA0016", "public C(int a) { }", "public C() { }")]
        [InlineData("AA0018", "class Z { }", "class A { }")]
        public Task OrdersWholeType(string id, string first, string second)
        {
            string source = "class {|" + id + ":C|}\n{\n    " + first + "\n    " + second + "\n}";
            string expected = "class C\n{\n    " + second + "\n    " + first + "\n}";
            return AnalyzerTest.VerifyCodeFixAsync<MemberOrderAnalyzer, Fix>(source, expected);
        }

        [Fact]
        public Task OverloadsStayStableAndKeepComments()
        {
            const string source = "class {|AA0014:{|AA0017:C|}|}\n{\n    void A(int i) { }\n    void B() { }\n    // overload\n    void A() { }\n}";
            const string expected = "class C\n{\n    void A(int i) { }\n    // overload\n    void A() { }\n    void B() { }\n}";
            return AnalyzerTest.VerifyCodeFixAsync<MemberOrderAnalyzer, Fix>(source, expected);
        }

        [Fact]
        public Task PartialDeclarationsHaveSeparateOrder() =>
            AnalyzerTest.VerifyAnalyzerAsync<MemberOrderAnalyzer>("partial class C { void Z() {} } partial class C { public void A() {} }");

        [Theory]
        [InlineData("class C { static int Z = 2; static int A = Z; }")]
        [InlineData("class C { int Z = F(); int A = F(); static int F() => 0; }")]
        [InlineData("struct C { public int Z; public int A; }")]
        [InlineData("class C { int Z, A; }")]
        [InlineData("partial class C { public int Z; public int A; }")]
        [InlineData("class C { public int Z { get; } = 1; public int A { get; } = 2; }")]
        [InlineData("class C {\n#region order\nvoid Z() {}\nvoid A() {}\n#endregion\n}")]
        public async Task UnsafeMovesHaveNoAction(string source)
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Project project = workspace.AddProject("Probe", LanguageNames.CSharp);
            Document document = workspace.AddDocument(project.Id, "C.cs", SourceText.From(source));
            SyntaxNode root = (await document.GetSyntaxRootAsync())!;
            Diagnostic diagnostic = Diagnostic.Create(new MemberOrderAnalyzer().SupportedDiagnostics[1],
                root.FindToken(source.IndexOf('C')).GetLocation(), "C");
            List<CodeAction> actions = new List<CodeAction>();
            await new Fix().RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic,
                (action, _) => actions.Add(action), CancellationToken.None));
            Assert.Empty(actions);
        }
    }
}
