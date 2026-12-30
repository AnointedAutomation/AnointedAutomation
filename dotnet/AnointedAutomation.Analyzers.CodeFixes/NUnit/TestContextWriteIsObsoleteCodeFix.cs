// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers.codefixes/TestContextWriteIsObsolete/TestContextWriteIsObsoleteCodeFix.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Immutable;
using System.Composition;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.CodeFixes
{
    /// <summary>
    /// The AA0133 code fix: replaces <c>TestContext.Write</c> with <c>TestContext.Out.Write</c>.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp)]
    [Shared]
    public class TestContextWriteIsObsoleteCodeFix : CodeFixProvider
    {
        private const string InsertOutDescription = "Replace TestContext.Write with TestContext.Out.Write";

        /// <inheritdoc />
        public override ImmutableArray<string> FixableDiagnosticIds { get; }
            = ImmutableArray.Create(DiagnosticIds.Rule133);

        /// <inheritdoc />
        public sealed override FixAllProvider GetFixAllProvider()
        {
            return WellKnownFixAllProviders.BatchFixer;
        }

        /// <inheritdoc />
        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            SyntaxNode? root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

            if (root == null)
            {
                return;
            }

            context.CancellationToken.ThrowIfCancellationRequested();

            SyntaxNode node = root.FindNode(context.Span);
            if (node is not InvocationExpressionSyntax invocationNode)
            {
                return;
            }

            if (invocationNode.Expression is not MemberAccessExpressionSyntax memberAccessExpression)
            {
                return;
            }

            MemberAccessExpressionSyntax updatedMemberAccessExpression =
                SyntaxFactory.MemberAccessExpression(
                    memberAccessExpression.Kind(),
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        memberAccessExpression.Expression,
                        SyntaxFactory.IdentifierName("Out")),
                    memberAccessExpression.Name);

            SyntaxNode newRoot = root.ReplaceNode(memberAccessExpression, updatedMemberAccessExpression);

            CodeAction codeAction = CodeAction.Create(
                InsertOutDescription,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(newRoot)),
                InsertOutDescription);

            context.RegisterCodeFix(codeAction, context.Diagnostics);
        }
    }
}
