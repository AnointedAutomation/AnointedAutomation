// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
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
    /// The AA0033 code fix: replaces object with System.Threading.Lock.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UseLockTypeCodeFix)), Shared]
    public sealed class UseLockTypeCodeFix : CodeFixProvider
    {

        private const string Title = "Use System.Threading.Lock";

        /// <summary>
        /// Gets the id this fix handles.
        /// </summary>
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(DiagnosticIds.Rule31);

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
            if (root == null)
            {
                return;
            }

            foreach (Diagnostic diagnostic in context.Diagnostics)
            {
                SyntaxNode? node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
                if (node is ObjectCreationExpressionSyntax creation && creation.Type is PredefinedTypeSyntax pt && string.Equals(pt.Keyword.ValueText, "object", StringComparison.Ordinal))
                {
                    context.RegisterCodeFix(
                        CodeAction.Create(
                            title: Title,
                            createChangedDocument: c => FixAsync(context.Document, creation, c),
                            equivalenceKey: DiagnosticIds.Rule31),
                        diagnostic);
                }
            }
        }

        private static async Task<Document> FixAsync(Document document, ObjectCreationExpressionSyntax creation, CancellationToken cancellationToken)
        {
            SemanticModel? model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (model == null || root == null)
            {
                return document;
            }

            SyntaxNode fixedRoot = root.ReplaceNode(creation, creation.WithType(SyntaxFactory.PredefinedType(SyntaxFactory.Identifier("Lock"))));
            return document.WithSyntaxRoot(fixedRoot);
        }
    }
}