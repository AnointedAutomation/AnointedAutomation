// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers.codefixes/TestMethodAccessibilityLevel/TestMethodAccessibilityLevelCodeFix.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Generic;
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
    /// The AA0126 code fix: makes a non-public test, setup or teardown method public.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp)]
    [Shared]
    public class TestMethodAccessibilityLevelCodeFix : CodeFixProvider
    {
        private const string MakeTestMethodPublic = "Make test method public";

        /// <inheritdoc />
        public override ImmutableArray<string> FixableDiagnosticIds
            => ImmutableArray.Create(DiagnosticIds.Rule126);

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

            if (node is not MethodDeclarationSyntax originalExpression)
            {
                return;
            }

            MethodDeclarationSyntax newExpression;
            if (HasExplicitNonPublicAccessModifier(originalExpression))
            {
                SyntaxTokenList replacedModifiers = ReplaceModifiersWithPublic(originalExpression);
                newExpression = originalExpression.WithModifiers(replacedModifiers);
            }
            else
            {
                SyntaxTokenList addedPublicModifier = AddPublicModifier(originalExpression);
                TypeSyntax returnTypeWithoutLeadingTrivia = StripLeadingTriviaFromReturnType(originalExpression);
                newExpression = originalExpression
                    .WithModifiers(addedPublicModifier)
                    .WithReturnType(returnTypeWithoutLeadingTrivia);
            }

            SyntaxNode newRoot = root.ReplaceNode(originalExpression, newExpression);

            CodeAction codeAction = CodeAction.Create(
                MakeTestMethodPublic,
                _ => Task.FromResult(context.Document.WithSyntaxRoot(newRoot)),
                MakeTestMethodPublic);

            context.RegisterCodeFix(codeAction, context.Diagnostics);
        }

        private static SyntaxTokenList ReplaceModifiersWithPublic(MethodDeclarationSyntax originalExpression)
        {
            bool firstAccessModifier = true;
            List<SyntaxToken> newSyntaxTokens = new List<SyntaxToken>();

            foreach (SyntaxToken syntaxToken in originalExpression.Modifiers)
            {
                if (IsNonPublicAccessModifier(syntaxToken))
                {
                    if (firstAccessModifier)
                    {
                        firstAccessModifier = false;
                        SyntaxToken newPublicToken = SyntaxFactory.Token(
                            syntaxToken.LeadingTrivia,
                            SyntaxKind.PublicKeyword,
                            syntaxToken.TrailingTrivia);
                        newSyntaxTokens.Add(newPublicToken);
                    }
                }
                else
                {
                    newSyntaxTokens.Add(syntaxToken);
                }
            }

            return new SyntaxTokenList(newSyntaxTokens);
        }

        private static SyntaxTokenList AddPublicModifier(MethodDeclarationSyntax originalExpression)
        {
            SyntaxTokenList modifiers = originalExpression.Modifiers;
            SyntaxTriviaList syntaxTriviaList = modifiers.Any()
                ? modifiers.First().LeadingTrivia
                : originalExpression.ReturnType.GetLeadingTrivia();

            SyntaxToken publicSyntax = SyntaxFactory.Token(
                        syntaxTriviaList,
                        SyntaxKind.PublicKeyword,
                        SyntaxTriviaList.Create(SyntaxFactory.Whitespace(" ")));

            SyntaxTokenList publicModifierInserted = modifiers.Insert(0, publicSyntax);

            if (modifiers.Any())
            {
                SyntaxToken nextModifier = publicModifierInserted[1];
                SyntaxToken nextModifierWithNoLeadingTrivia = nextModifier.WithLeadingTrivia(SyntaxTriviaList.Empty);
                publicModifierInserted = publicModifierInserted.Replace(nextModifier, nextModifierWithNoLeadingTrivia);
            }

            return publicModifierInserted;
        }

        private static TypeSyntax StripLeadingTriviaFromReturnType(MethodDeclarationSyntax methodDeclarationSyntax)
        {
            if (methodDeclarationSyntax.ReturnType.HasLeadingTrivia)
            {
                return methodDeclarationSyntax.ReturnType.WithLeadingTrivia(SyntaxTriviaList.Empty);
            }

            return methodDeclarationSyntax.ReturnType;
        }

        private static bool HasExplicitNonPublicAccessModifier(MethodDeclarationSyntax methodDeclarationSyntax)
        {
            return methodDeclarationSyntax.Modifiers.Any(m => IsNonPublicAccessModifier(m));
        }

        private static bool IsNonPublicAccessModifier(SyntaxToken syntaxToken) =>
            syntaxToken.IsKind(SyntaxKind.PrivateKeyword) ||
            syntaxToken.IsKind(SyntaxKind.ProtectedKeyword) ||
            syntaxToken.IsKind(SyntaxKind.InternalKeyword);
    }
}
