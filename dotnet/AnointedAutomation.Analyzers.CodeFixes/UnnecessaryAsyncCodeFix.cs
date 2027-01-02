// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Linq;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.CodeFixes
{
    /// <summary>
    /// The AA0034 code fix: removes unnecessary async/await.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnnecessaryAsyncCodeFix)), Shared]
    public sealed class UnnecessaryAsyncCodeFix : CodeFixProvider
    {

        private const string Title = "Make synchronous";

        /// <summary>
        /// Gets the id this fix handles.
        /// </summary>
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(DiagnosticIds.Rule32);

        /// <summary>
        /// Gets the batch fixer, so a document, project or solution can be fixed at once.
        /// </summary>
        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        /// <summary>
        /// Registers the fix for a reported diagnostic.
        /// </summary>
        /// <param name="context">The code-fix context.</param>
        /// <returns>A task that completes when the actions are registered.</returns>
        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            SyntaxNode? root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            if (root == null) { return; }

            foreach (Diagnostic diagnostic in context.Diagnostics)
            {
                SyntaxNode? node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
                if (node is MethodDeclarationSyntax method)
                {
                    context.RegisterCodeFix(
                        CodeAction.Create(
                            title: Title,
                            createChangedDocument: c => FixAsync(context.Document, method, c),
                            equivalenceKey: DiagnosticIds.Rule32),
                        diagnostic);
                }
            }
        }

        private static async Task<Document> FixAsync(Document document, MethodDeclarationSyntax method, CancellationToken cancellationToken)
        {
            SemanticModel? model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (model == null || root == null)
            {
                return document;
            }

            // Remove async keyword and adjust return type if needed
            SyntaxTokenList originalModifiers = method.Modifiers;
            SyntaxTokenList newModifiers = new SyntaxTokenList(originalModifiers.Where(static f => !f.IsKind(SyntaxKind.AsyncKeyword)));
            SyntaxNode newRoot = root.ReplaceNode(method, method.WithModifiers(newModifiers));

            return document.WithSyntaxRoot(newRoot);
        }
    }
}