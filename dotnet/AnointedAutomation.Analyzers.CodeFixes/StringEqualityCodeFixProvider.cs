// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Simplification;

namespace AnointedAutomation.Analyzers.CodeFixes
{
    /// <summary>
    /// The AA0002 code fix: rewrites <c>a == b</c> to <c>string.Equals(a, b, StringComparison.Ordinal)</c> and
    /// <c>a != b</c> to its negation. <c>string.Equals</c> is null-safe exactly like <c>==</c>, so the behaviour does
    /// not change.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StringEqualityCodeFixProvider)), Shared]
    public sealed class StringEqualityCodeFixProvider : CodeFixProvider
    {
        private const string DefaultComparisonKey = "aa0002.default_comparison";
        private const string DefaultComparison = "Ordinal";
        private const string Title = "Use string.Equals with a StringComparison";

        /// <summary>
        /// Gets the id this fix handles.
        /// </summary>
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(DiagnosticIds.Rule2);

        /// <summary>
        /// Gets the batch fixer, so a document, project or solution can be fixed at once.
        /// </summary>
        /// <returns>The well-known batch fixer.</returns>
        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        /// <summary>
        /// Registers the fix for a reported comparison.
        /// </summary>
        /// <param name="context">The code-fix context.</param>
        /// <returns>A task that completes when the action is registered.</returns>
        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            SyntaxNode? root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            if (root == null)
            {
                return;
            }

            SyntaxNode node = root.FindNode(context.Span, getInnermostNodeForTie: true);
            BinaryExpressionSyntax? binary = node.FirstAncestorOrSelf<BinaryExpressionSyntax>();
            if (binary == null)
            {
                return;
            }

            Diagnostic diagnostic = context.Diagnostics[0];
            context.RegisterCodeFix(
                CodeAction.Create(
                    title: Title,
                    createChangedDocument: cancellationToken => FixAsync(context.Document, binary, cancellationToken),
                    equivalenceKey: DiagnosticIds.Rule2),
                diagnostic);
        }

        private static async Task<Document> FixAsync(Document document, BinaryExpressionSyntax binary, CancellationToken cancellationToken)
        {
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (root == null)
            {
                return document;
            }

            string comparison = ReadComparison(document, binary.SyntaxTree);
            ExpressionSyntax equals = CreateEquals(binary.Left, binary.Right, comparison);

            ExpressionSyntax replacement;
            if (binary.IsKind(SyntaxKind.NotEqualsExpression))
            {
                replacement = SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, equals);
            }
            else
            {
                replacement = equals;
            }

            return document.WithSyntaxRoot(root.ReplaceNode(binary, replacement.WithTriviaFrom(binary)));
        }

        private static ExpressionSyntax CreateEquals(ExpressionSyntax left, ExpressionSyntax right, string comparison)
        {
            ExpressionSyntax comparisonValue = SyntaxFactory.ParseExpression(
                    "System.StringComparison." + comparison)
                .WithAdditionalAnnotations(Simplifier.Annotation);

            SeparatedSyntaxList<ArgumentSyntax> arguments = SyntaxFactory.SeparatedList(
                new[]
                {
                    SyntaxFactory.Argument(left.WithoutTrivia()),
                    SyntaxFactory.Argument(right.WithoutTrivia()),
                    SyntaxFactory.Argument(comparisonValue)
                });

            InvocationExpressionSyntax invocation = SyntaxFactory.InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.StringKeyword)),
                    SyntaxFactory.IdentifierName("Equals")),
                SyntaxFactory.ArgumentList(arguments));

            return invocation;
        }

        private static string ReadComparison(Document document, SyntaxTree tree)
        {
            if (document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree).TryGetValue(DefaultComparisonKey, out string? configured)
                && configured != null)
            {
                foreach (string name in Enum.GetNames(typeof(StringComparison)))
                {
                    if (string.Equals(name, configured.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        return name;
                    }
                }
            }

            return DefaultComparison;
        }
    }
}
