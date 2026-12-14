// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.HybridMemberCasingCodeFixProvider;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves the AA0007 code fix renames the member and every reference across the solution, offers nothing when the
    /// new name is taken, and can fix a whole document in one batch.
    /// </summary>
    public class HybridMemberCasingCodeFixTests
    {
        /// <summary>
        /// Proves the rename follows a reference in another file, because the fix renames the symbol rather than the
        /// text.
        /// </summary>
        [Fact]
        public async Task RenameFollowsAReferenceInAnotherFile()
        {
            string first = @"class C
{
    public int {|AA0007:Count|} { get; set; }

    public int Read()
    {
        return Count;
    }
}";

            string fixedFirst = @"class C
{
    public int count { get; set; }

    public int Read()
    {
        return count;
    }
}";

            string second = @"class D
{
    int Read(C c)
    {
        return c.Count;
    }
}";

            string fixedSecond = @"class D
{
    int Read(C c)
    {
        return c.count;
    }
}";

            CSharpCodeFixTest<HybridMemberCasingAnalyzer, CodeFix, DefaultVerifier> test =
                new CSharpCodeFixTest<HybridMemberCasingAnalyzer, CodeFix, DefaultVerifier>
                {
                    TestCode = first,
                    FixedCode = fixedFirst
                };

            test.TestState.Sources.Add(("Other.cs", second));
            test.FixedState.Sources.Add(("Other.cs", fixedSecond));
            test.SolutionTransforms.Add(AnalyzerTest.UseLatestLanguageVersion);
            await test.RunAsync();
        }

        /// <summary>
        /// Proves the fix offers nothing when the new name already names a member of the type, so a rename can never
        /// silently collide.
        /// </summary>
        [Fact]
        public async Task Collision_NoFixOffered()
        {
            string source = @"class C
{
    public int Count { get; set; }

    public int count;
}";

            await AssertNoFixOfferedAsync(source, "count");
        }

        /// <summary>
        /// Proves the fix offers nothing when a base type already has a member with the new name, so the rename cannot
        /// hide an inherited member.
        /// </summary>
        [Fact]
        public async Task InheritedMemberCollision_NoFixOffered()
        {
            string source = @"class Base
{
    public int count;
}

class C : Base
{
    public int Count { get; set; }
}";

            await AssertNoFixOfferedAsync(source, "count");
        }

        /// <summary>
        /// Proves the fix offers nothing when a local in the scope of a reference already has the new name, so the
        /// rename cannot shadow it.
        /// </summary>
        [Fact]
        public async Task LocalInScopeCollision_NoFixOffered()
        {
            string source = @"class C
{
    public int Count { get; set; }

    public int Read()
    {
        int count = 1;
        return Count + count;
    }
}";

            await AssertNoFixOfferedAsync(source, "count");
        }

        private static async Task AssertNoFixOfferedAsync(string source, string expected)
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Project project = workspace.AddProject("Test", LanguageNames.CSharp)
                .AddMetadataReference(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));
            workspace.TryApplyChanges(project.Solution);

            Document document = workspace.AddDocument(project.Id, "Test.cs", SourceText.From(source));
            SyntaxNode root = (await document.GetSyntaxRootAsync())!;
            PropertyDeclarationSyntax property = root.DescendantNodes().OfType<PropertyDeclarationSyntax>().First();
            SemanticModel model = (await document.GetSemanticModelAsync())!;
            ISymbol symbol = model.GetDeclaredSymbol(property)!;

            List<CodeAction> actions = new List<CodeAction>();
            CodeFixProvider provider = new CodeFix();
            await provider.RegisterCodeFixesAsync(
                new CodeFixContext(
                    document,
                    DiagnosticFor(symbol, expected),
                    (action, _) => actions.Add(action),
                    CancellationToken.None));

            Assert.Empty(actions);
        }

        /// <summary>
        /// Proves a document with five members is fixed in one batch pass, so the rule can be adopted on a file at once.
        /// </summary>
        [Fact]
        public async Task FixAll_FiveMembers_AllFixed()
        {
            string source = @"class C
{
    public int {|AA0007:A|};
    public int {|AA0007:B|};
    public int {|AA0007:D|};
    public int {|AA0007:F|};
    public int {|AA0007:G|};
}";

            string fixedSource = @"class C
{
    public int a;
    public int b;
    public int d;
    public int f;
    public int g;
}";

            await AnalyzerTest.VerifyFixAllAsync<HybridMemberCasingAnalyzer, CodeFix>(source, fixedSource);
        }

        private static Diagnostic DiagnosticFor(ISymbol symbol, string expected)
        {
            System.Collections.Immutable.ImmutableDictionary<string, string?>.Builder properties =
                System.Collections.Immutable.ImmutableDictionary.CreateBuilder<string, string?>();
            properties.Add("expectedName", expected);

            return Diagnostic.Create(
                new DiagnosticDescriptor(
                    DiagnosticIds.Rule7,
                    "Use the Anointed hybrid member casing",
                    "Use the Anointed hybrid member casing",
                    "Test",
                    DiagnosticSeverity.Warning,
                    isEnabledByDefault: true),
                symbol.Locations[0],
                properties.ToImmutable());
        }
    }
}
