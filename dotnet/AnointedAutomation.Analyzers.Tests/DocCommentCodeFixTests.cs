// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

extern alias CodeFixes;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CodeFix = CodeFixes::AnointedAutomation.Analyzers.CodeFixes.DocCommentCodeFixProvider;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves the AA0008 and AA0010 code fixes and <see cref="DocCommentSkeleton"/>. The diagnostics are made from
    /// <see cref="DocCommentInspector"/> findings, so these tests cover the fixes apart from the analyzer.
    /// </summary>
    public class DocCommentCodeFixTests
    {
        /// <summary>
        /// Proves a method gets a summary, one param per parameter and a returns element.
        /// </summary>
        [Fact]
        public async Task MethodWithTwoParamsAndReturn_InsertsFullSkeleton()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    int Add(int left, int right) => left;
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>
    ///
    /// </summary>
    /// <param name=""left""></param>
    /// <param name=""right""></param>
    /// <returns></returns>
    int Add(int left, int right) => left;
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0008"));
        }

        /// <summary>
        /// Proves a void method gets no returns element.
        /// </summary>
        [Fact]
        public async Task VoidMethod_SkeletonHasNoReturns()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    void M() { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>
    ///
    /// </summary>
    void M() { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0008"));
        }

        /// <summary>
        /// Proves a generic type gets a typeparam element.
        /// </summary>
        [Fact]
        public async Task GenericClass_SkeletonHasTypeParam()
        {
            string source = "class Box<T> { }";

            string fixedSource = @"/// <summary>
///
/// </summary>
/// <typeparam name=""T""></typeparam>
class Box<T> { }";

            Assert.Equal(Lines(fixedSource, "\n"), await FixFirstAsync(source, "AA0008"));
        }

        /// <summary>
        /// Proves the skeleton of a nested member is indented like the member.
        /// </summary>
        [Fact]
        public async Task IndentedNestedMember_SkeletonMatchesIndent()
        {
            string source = @"namespace N
{
    /// <summary>Outer.</summary>
    class Outer
    {
        /// <summary>Inner.</summary>
        class Inner
        {
            void M() { }
        }
    }
}";

            string fixedSource = @"namespace N
{
    /// <summary>Outer.</summary>
    class Outer
    {
        /// <summary>Inner.</summary>
        class Inner
        {
            /// <summary>
            ///
            /// </summary>
            void M() { }
        }
    }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0008"));
        }

        /// <summary>
        /// Proves the skeleton uses the line break of the file.
        /// </summary>
        [Fact]
        public async Task CrLfSource_SkeletonUsesCrLf()
        {
            string source = Lines(@"/// <summary>C.</summary>
class C
{
    void M() { }
}", "\r\n");

            string fixedSource = Lines(@"/// <summary>C.</summary>
class C
{
    /// <summary>
    ///
    /// </summary>
    void M() { }
}", "\r\n");

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0008"));
        }

        /// <summary>
        /// Proves a stale param is removed and the text of the other elements is kept.
        /// </summary>
        [Fact]
        public async Task StaleParam_RepairRemovesIt_KeepsOtherText()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    /// <param name=""old"">Renamed.</param>
    /// <param name=""x"">The value.</param>
    void M(string x) { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    /// <param name=""x"">The value.</param>
    void M(string x) { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves missing params are written where the parameter list puts them.
        /// </summary>
        [Fact]
        public async Task MissingParam_RepairInsertsInDeclarationOrder()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    /// <param name=""b"">Second.</param>
    void M(int a, int b, int c) { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    /// <param name=""a""></param>
    /// <param name=""b"">Second.</param>
    /// <param name=""c""></param>
    void M(int a, int b, int c) { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves an inheritdoc with nothing to inherit becomes a blank summary.
        /// </summary>
        [Fact]
        public async Task OrphanInheritDoc_RepairReplacesWithBlankSummary()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <inheritdoc/>
    void M() { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>
    ///
    /// </summary>
    void M() { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves one batch pass documents a type and every member of it.
        /// </summary>
        [Fact]
        public async Task FixAllInDocument_FixesEveryMember()
        {
            string source = @"class C
{
    void M() { }

    void N() { }
}";

            string fixedSource = @"/// <summary>
///
/// </summary>
class C
{
    /// <summary>
    ///
    /// </summary>
    void M() { }

    /// <summary>
    ///
    /// </summary>
    void N() { }
}";

            using AdhocWorkspace workspace = new AdhocWorkspace();
            Document document = AddDocument(workspace, source);
            ImmutableArray<Diagnostic> diagnostics = await DiagnosticsAsync(document, "AA0008");
            CodeFixProvider provider = new CodeFix();
            FixAllContext context = new FixAllContext(
                document,
                provider,
                FixAllScope.Document,
                "AA0008",
                provider.FixableDiagnosticIds,
                new FixedDiagnostics(diagnostics),
                CancellationToken.None);

            CodeAction? action = await provider.GetFixAllProvider()!.GetFixAsync(context);

            Assert.NotNull(action);
            Assert.Equal(Lines(fixedSource, "\n"), Lines(await ApplyAsync(document, action!), "\n"));
        }

        /// <summary>
        /// Proves the given texts are written and an absent key writes an empty element, which is what tools that write
        /// doc comments rely on.
        /// </summary>
        [Fact]
        public async Task Build_WritesTheGivenTexts()
        {
            string source = @"class C
{
    int Add(int left) => left;
}";

            using AdhocWorkspace workspace = new AdhocWorkspace();
            Document document = AddDocument(workspace, source);
            SemanticModel model = (await document.GetSemanticModelAsync())!;
            MethodDeclarationSyntax method = (await document.GetSyntaxRootAsync())!
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Single();
            Dictionary<string, string> texts = new Dictionary<string, string>
            {
                ["summary"] = "Adds.",
                ["returns"] = "The sum."
            };

            SyntaxTriviaList comment = DocCommentSkeleton.Build(method, model.GetDeclaredSymbol(method)!, texts);

            string expected = @"    /// <summary>
    /// Adds.
    /// </summary>
    /// <param name=""left""></param>
    /// <returns>The sum.</returns>
";
            Assert.Equal(Lines(expected, "\n"), Lines(comment.ToFullString(), "\n"));
        }

        /// <summary>
        /// Proves a missing element with nothing in front of it goes before the one that follows it.
        /// </summary>
        [Fact]
        public async Task MissingParamWithoutEarlierElement_RepairInsertsBeforeTheNextOne()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <param name=""b"">Second.</param>
    void M(int a, int b) { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <param name=""a""></param>
    /// <param name=""b"">Second.</param>
    void M(int a, int b) { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves missing typeparam and returns elements are added around the existing param.
        /// </summary>
        [Fact]
        public async Task MissingTypeParamAndReturns_RepairAddsBoth()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <summary>Gets.</summary>
    /// <param name=""x"">Value.</param>
    T Get<T>(T x) => x;
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>Gets.</summary>
    /// <typeparam name=""T""></typeparam>
    /// <param name=""x"">Value.</param>
    /// <returns></returns>
    T Get<T>(T x) => x;
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves a returns element on a void method is removed.
        /// </summary>
        [Fact]
        public async Task UnexpectedReturns_RepairRemovesIt()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    /// <returns>Nothing.</returns>
    void M() { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    void M() { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves a removal leaves what shares its line.
        /// </summary>
        [Fact]
        public async Task StaleParamSharingALine_RepairRemovesOnlyTheElement()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary><param name=""old"">Old.</param>
    void M() { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    void M() { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves an element added after one that does not start its line stays on that line.
        /// </summary>
        [Fact]
        public async Task MissingParamAfterAnInlineElement_RepairStaysOnItsLine()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary><param name=""a"">A.</param>
    void M(int a, int b) { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary><param name=""a"">A.</param><param name=""b""></param>
    void M(int a, int b) { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves an element added to a delimited comment gets the same leading asterisk.
        /// </summary>
        [Fact]
        public async Task DelimitedComment_RepairKeepsItsExterior()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /**
     * <summary>Saves.</summary>
     */
    void M(int a) { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /**
     * <summary>Saves.</summary>
     * <param name=""a""></param>
     */
    void M(int a) { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves a declaration that shares its line is moved below its skeleton.
        /// </summary>
        [Fact]
        public async Task MemberSharingALine_SkeletonStartsANewLine()
        {
            string source = @"/// <summary>C.</summary>
class C { void M() { } }";

            string fixedSource = @"/// <summary>C.</summary>
class C { 
/// <summary>
///
/// </summary>
void M() { } }";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0008"));
        }

        /// <summary>
        /// Proves a field gets no action, because the rules do not cover fields.
        /// </summary>
        [Fact]
        public async Task Field_GetsNoAction()
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Document document = AddDocument(workspace, "class C { int count; }");
            FieldDeclarationSyntax field = (await document.GetSyntaxRootAsync())!
                .DescendantNodes()
                .OfType<FieldDeclarationSyntax>()
                .Single();
            Diagnostic diagnostic = Diagnostic.Create(Descriptor("AA0008"), field.GetLocation());
            List<CodeAction> actions = new List<CodeAction>();

            await new CodeFix().RegisterCodeFixesAsync(
                new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), CancellationToken.None));

            Assert.Empty(actions);
        }

        /// <summary>
        /// Proves a comment with nothing to repair is left as it is.
        /// </summary>
        [Fact]
        public async Task Repair_CompleteComment_ReturnsTheSameDeclaration()
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Document document = AddDocument(workspace, @"class C
{
    /// <summary>Saves.</summary>
    void M() { }
}");
            SemanticModel model = (await document.GetSemanticModelAsync())!;
            MethodDeclarationSyntax method = (await document.GetSyntaxRootAsync())!
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Single();

            Assert.Same(method, DocCommentSkeleton.Repair(method, model.GetDeclaredSymbol(method)!));
        }

        /// <summary>
        /// Proves two elements added at the same place keep declaration order.
        /// </summary>
        [Fact]
        public async Task TwoMissingParams_RepairKeepsTheirOrder()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    void M(int a, int b) { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    /// <param name=""a""></param>
    /// <param name=""b""></param>
    void M(int a, int b) { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves a typeparam that names nothing is removed.
        /// </summary>
        [Fact]
        public async Task StaleTypeParam_RepairRemovesIt()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    /// <typeparam name=""T"">Gone.</typeparam>
    void M() { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    void M() { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves no second summary is added when one remains.
        /// </summary>
        [Fact]
        public async Task OrphanInheritDocBesideASummary_RepairRemovesIt()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    /// <inheritdoc/>
    void M() { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>Saves.</summary>
    void M() { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves a new summary goes in front of the elements that follow it.
        /// </summary>
        [Fact]
        public async Task OrphanInheritDocBeforeAParam_RepairWritesTheSummaryFirst()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <inheritdoc/>
    /// <param name=""a"">A.</param>
    void M(int a) { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>
    ///
    /// </summary>
    /// <param name=""a"">A.</param>
    void M(int a) { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves a delimited comment is repaired in place, not joined by a second comment.
        /// </summary>
        [Fact]
        public async Task OrphanInheritDocInADelimitedComment_RepairWritesInsideIt()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /** <inheritdoc/> */
    void M() { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /** <summary></summary> */
    void M() { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves a field-like event, which declares its symbol on its variable, is fixed.
        /// </summary>
        [Fact]
        public async Task FieldLikeEvent_InsertsSkeleton()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    event System.Action Changed;
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <summary>
    ///
    /// </summary>
    event System.Action Changed;
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0008"));
        }

        /// <summary>
        /// Proves a text with line breaks is written on as many comment lines.
        /// </summary>
        [Fact]
        public async Task Build_MultiLineTexts_WritesEveryLine()
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Document document = AddDocument(workspace, @"class C
{
    void M(int left) { }
}");
            SemanticModel model = (await document.GetSemanticModelAsync())!;
            MethodDeclarationSyntax method = (await document.GetSyntaxRootAsync())!
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Single();
            Dictionary<string, string> texts = new Dictionary<string, string>
            {
                ["summary"] = "One.\nTwo.",
                ["param:left"] = "First\r\nsecond"
            };

            SyntaxTriviaList comment = DocCommentSkeleton.Build(method, model.GetDeclaredSymbol(method)!, texts);

            string expected = @"    /// <summary>
    /// One.
    /// Two.
    /// </summary>
    /// <param name=""left"">First
    /// second</param>
";
            Assert.Equal(Lines(expected, "\n"), Lines(comment.ToFullString(), "\n"));
        }

        /// <summary>
        /// Proves both public members reject a null argument.
        /// </summary>
        [Fact]
        public async Task NullArguments_Throw()
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Document document = AddDocument(workspace, "class C { }");
            SemanticModel model = (await document.GetSemanticModelAsync())!;
            ClassDeclarationSyntax type = (await document.GetSyntaxRootAsync())!
                .DescendantNodes()
                .OfType<ClassDeclarationSyntax>()
                .Single();
            ISymbol symbol = model.GetDeclaredSymbol(type)!;
            Dictionary<string, string> texts = new Dictionary<string, string>();

            Assert.Throws<ArgumentNullException>(() => DocCommentSkeleton.Build(null!, symbol, texts));
            Assert.Throws<ArgumentNullException>(() => DocCommentSkeleton.Build(type, null!, texts));
            Assert.Throws<ArgumentNullException>(() => DocCommentSkeleton.Build(type, symbol, null!));
            Assert.Throws<ArgumentNullException>(() => DocCommentSkeleton.Repair(null!, symbol));
            Assert.Throws<ArgumentNullException>(() => DocCommentSkeleton.Repair(type, null!));
        }

        /// <summary>
        /// Proves a declaration with no doc comment is left to the AA0008 fix.
        /// </summary>
        [Fact]
        public async Task Repair_NoComment_ReturnsTheSameDeclaration()
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Document document = AddDocument(workspace, "class C { }");
            SemanticModel model = (await document.GetSemanticModelAsync())!;
            ClassDeclarationSyntax type = (await document.GetSyntaxRootAsync())!
                .DescendantNodes()
                .OfType<ClassDeclarationSyntax>()
                .Single();

            Assert.Same(type, DocCommentSkeleton.Repair(type, model.GetDeclaredSymbol(type)!));
        }

        /// <summary>
        /// Proves a missing element with no tag to anchor to goes below the comment's other lines.
        /// </summary>
        [Fact]
        public async Task MissingParamWithNoAnchor_RepairAddsItBelowTheComment()
        {
            string source = @"/// <summary>C.</summary>
class C
{
    /// <remarks>Notes.</remarks>
    void M(int a) { }
}";

            string fixedSource = @"/// <summary>C.</summary>
class C
{
    /// <remarks>Notes.</remarks>
    /// <param name=""a""></param>
    void M(int a) { }
}";

            Assert.Equal(fixedSource, await FixFirstAsync(source, "AA0010"));
        }

        /// <summary>
        /// Proves a diagnostic the inspector no longer finds gets no action.
        /// </summary>
        [Fact]
        public async Task DiagnosticWithNoMatchingFinding_GetsNoAction()
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Document document = AddDocument(workspace, @"class C
{
    /// <summary>Saves.</summary>
    void M() { }
}");
            MethodDeclarationSyntax method = (await document.GetSyntaxRootAsync())!
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Single();
            Diagnostic diagnostic = Diagnostic.Create(Descriptor("AA0010"), method.Identifier.GetLocation());
            List<CodeAction> actions = new List<CodeAction>();

            await new CodeFix().RegisterCodeFixesAsync(
                new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), CancellationToken.None));

            Assert.Empty(actions);
        }

        /// <summary>Adds the source to a workspace, with the core library referenced.</summary>
        private static Document AddDocument(AdhocWorkspace workspace, string source)
        {
            Project project = workspace.AddProject("Test", LanguageNames.CSharp)
                .AddMetadataReference(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));
            Assert.True(workspace.TryApplyChanges(project.Solution));
            return workspace.AddDocument(project.Id, "Test.cs", SourceText.From(source));
        }

        /// <summary>Applies a code action and returns the document text.</summary>
        private static async Task<string> ApplyAsync(Document document, CodeAction action)
        {
            ImmutableArray<CodeActionOperation> operations = await action.GetOperationsAsync(CancellationToken.None);
            Solution solution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
            return (await solution.GetDocument(document.Id)!.GetTextAsync()).ToString();
        }

        /// <summary>Gets the symbol of a declaration; a field-like event declares it on its variable.</summary>
        private static ISymbol Declared(SemanticModel model, SyntaxNode node)
        {
            EventFieldDeclarationSyntax? field = node as EventFieldDeclarationSyntax;
            SyntaxNode declarator = field == null ? node : field.Declaration.Variables[0];
            return model.GetDeclaredSymbol(declarator)!;
        }

        /// <summary>Gets the analyzer's descriptor of a rule.</summary>
        private static DiagnosticDescriptor Descriptor(string id)
        {
            return new DocCommentAnalyzer().SupportedDiagnostics
                .Single(supported => string.Equals(supported.Id, id, StringComparison.Ordinal));
        }

        /// <summary>Makes a diagnostic for each inspector finding of one rule.</summary>
        private static async Task<ImmutableArray<Diagnostic>> DiagnosticsAsync(Document document, string id)
        {
            SemanticModel model = (await document.GetSemanticModelAsync())!;
            SyntaxNode root = (await document.GetSyntaxRootAsync())!;
            DiagnosticDescriptor descriptor = Descriptor(id);

            return root.DescendantNodes()
                .Where(DocCommentInspector.IsDocumentable)
                .SelectMany(node => DocCommentInspector.Inspect(node, Declared(model, node)))
                .Where(finding => string.Equals(finding.RuleId, id, StringComparison.Ordinal))
                .Select(finding => Diagnostic.Create(descriptor, finding.Location))
                .ToImmutableArray();
        }

        /// <summary>Applies the fix of the first diagnostic of one rule.</summary>
        private static async Task<string> FixFirstAsync(string source, string id)
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Document document = AddDocument(workspace, source);
            ImmutableArray<Diagnostic> diagnostics = await DiagnosticsAsync(document, id);
            List<CodeAction> actions = new List<CodeAction>();

            await new CodeFix().RegisterCodeFixesAsync(
                new CodeFixContext(document, diagnostics[0], (action, _) => actions.Add(action), CancellationToken.None));

            return await ApplyAsync(document, Assert.Single(actions));
        }

        /// <summary>Rewrites every line break of a text.</summary>
        private static string Lines(string text, string lineBreak)
        {
            return text.Replace("\r\n", "\n").Replace("\n", lineBreak);
        }

        /// <summary>Hands Fix All a fixed set of diagnostics.</summary>
        private sealed class FixedDiagnostics : FixAllContext.DiagnosticProvider
        {
            private readonly ImmutableArray<Diagnostic> diagnostics;

            internal FixedDiagnostics(ImmutableArray<Diagnostic> diagnostics)
            {
                this.diagnostics = diagnostics;
            }

            public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken)
            {
                return Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);
            }

            public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken)
            {
                return Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);
            }

            public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken)
            {
                return Task.FromResult(Enumerable.Empty<Diagnostic>());
            }
        }
    }
}
