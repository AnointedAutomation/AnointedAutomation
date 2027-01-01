// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers.codefixes/TestFixtureShouldBeAbstract/TestFixtureShouldBeAbstractCodeFix.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.CodeFixes
{
    /// <summary>
    /// The AA0134 code fix: adds the <c>abstract</c> modifier to a base test fixture.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp)]
    [Shared]
    public class TestFixtureShouldBeAbstractCodeFix : CodeFixProvider
    {
        private const string MakeBaseTestFixtureAbstract = "Make base test fixture abstract";

        /// <inheritdoc />
        public override ImmutableArray<string> FixableDiagnosticIds
            => ImmutableArray.Create(DiagnosticIds.Rule134);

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

            if (node is not ClassDeclarationSyntax originalExpression)
            {
                return;
            }

            SyntaxTokenList updatedModifiers = AddAbstractModifier(originalExpression);

            ClassDeclarationSyntax newExpression = originalExpression.WithoutLeadingTrivia()
                                                                     .WithModifiers(updatedModifiers);

            SyntaxNode newRoot = root.ReplaceNode(originalExpression, newExpression);

            CodeAction codeAction = CodeAction.Create(
                MakeBaseTestFixtureAbstract,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(newRoot)),
                MakeBaseTestFixtureAbstract);

            context.RegisterCodeFix(codeAction, context.Diagnostics);
        }

        private static SyntaxTokenList AddAbstractModifier(ClassDeclarationSyntax originalExpression)
        {
            SyntaxTokenList modifiers = originalExpression.Modifiers;

            SyntaxToken abstractSyntax = SyntaxFactory.Token(SyntaxKind.AbstractKeyword)
                                              .WithTrailingTrivia(SyntaxTriviaList.Create(SyntaxFactory.Whitespace(" ")));

            if (!modifiers.Any())
            {
                abstractSyntax = abstractSyntax.WithLeadingTrivia(originalExpression.GetLeadingTrivia());
            }

            int partialIndex = modifiers.IndexOf(SyntaxKind.PartialKeyword);
            if (partialIndex < 0)
            {
                return modifiers.Add(abstractSyntax);
            }

            SyntaxToken partialToken = modifiers[partialIndex];
            abstractSyntax = abstractSyntax.WithLeadingTrivia(partialToken.LeadingTrivia);

            return modifiers.Replace(partialToken, partialToken.WithLeadingTrivia())
                            .Insert(partialIndex, abstractSyntax);
        }
    }
}
