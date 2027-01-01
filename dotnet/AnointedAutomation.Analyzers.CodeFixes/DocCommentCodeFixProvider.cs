// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AnointedAutomation.Analyzers.CodeFixes
{
    /// <summary>
    /// The AA0008 and AA0010 code fixes: insert an empty XML doc skeleton, or repair the tag set of a doc comment.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DocCommentCodeFixProvider)), Shared]
    public sealed class DocCommentCodeFixProvider : CodeFixProvider
    {
        private const string InsertTitle = "Add XML doc skeleton";
        private const string RepairTitle = "Repair XML doc tags";

        /// <summary>
        /// Gets the ids this fix handles.
        /// </summary>
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(DiagnosticIds.Rule8, DiagnosticIds.Rule10);

        /// <summary>
        /// Gets the batch fixer, so a document, project or solution can be fixed at once.
        /// </summary>
        /// <returns>The well-known batch fixer.</returns>
        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        /// <summary>
        /// Registers the fix for the member the diagnostic sits on, when <see cref="DocCommentInspector"/> finds the
        /// reported problem on it. Fields and enum members get no action.
        /// </summary>
        /// <param name="context">The code-fix context.</param>
        /// <returns>A task that completes when the actions are registered.</returns>
        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            SyntaxNode? root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            SemanticModel? model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
            if (root == null || model == null)
            {
                return;
            }

            MemberDeclarationSyntax? declaration = root.FindNode(context.Span, getInnermostNodeForTie: true)
                .AncestorsAndSelf()
                .OfType<MemberDeclarationSyntax>()
                .FirstOrDefault();
            if (declaration == null || !DocCommentInspector.IsDocumentable(declaration))
            {
                return;
            }

            ISymbol? symbol = DeclaredSymbol(model, declaration, context.CancellationToken);
            if (symbol == null)
            {
                return;
            }

            Diagnostic diagnostic = context.Diagnostics[0];
            if (!DocCommentInspector.Inspect(declaration, symbol).Any(finding => string.Equals(finding.RuleId, diagnostic.Id, StringComparison.Ordinal)))
            {
                return;
            }

            bool insert = string.Equals(diagnostic.Id, DiagnosticIds.Rule8, StringComparison.Ordinal);
            context.RegisterCodeFix(
                CodeAction.Create(
                    title: insert ? InsertTitle : RepairTitle,
                    createChangedDocument: cancellationToken => insert
                        ? InsertAsync(context.Document, declaration, symbol, cancellationToken)
                        : Task.FromResult(Repair(context.Document, declaration, symbol)),
                    equivalenceKey: diagnostic.Id),
                diagnostic);
        }

        /// <summary>Gets the symbol a documentable declaration declares.</summary>
        private static ISymbol? DeclaredSymbol(SemanticModel model, MemberDeclarationSyntax declaration, CancellationToken cancellationToken)
        {
            // A field-like event declares its symbols on its variables, not on the declaration.
            EventFieldDeclarationSyntax? field = declaration as EventFieldDeclarationSyntax;
            SyntaxNode declarator = field == null ? (SyntaxNode)declaration : field.Declaration.Variables[0];
            return model.GetDeclaredSymbol(declarator, cancellationToken);
        }

        /// <summary>Puts an empty doc comment in front of the declaration.</summary>
        private static async Task<Document> InsertAsync(Document document, SyntaxNode declaration, ISymbol symbol, CancellationToken cancellationToken)
        {
            SourceText text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
            SyntaxTriviaList skeleton = DocCommentSkeleton.Build(declaration, symbol, ImmutableDictionary<string, string>.Empty);

            // A text change, not a new tree, so Fix All can merge the insertions for a type and for its members.
            return document.WithText(text.WithChanges(DocCommentSkeleton.Insertion(declaration, skeleton.ToFullString())));
        }

        /// <summary>Repairs the tags of the declaration's doc comment.</summary>
        private static Document Repair(Document document, SyntaxNode declaration, ISymbol symbol)
        {
            return document.WithText(DocCommentSkeleton.Repair(declaration, symbol).SyntaxTree.GetText());
        }
    }
}
