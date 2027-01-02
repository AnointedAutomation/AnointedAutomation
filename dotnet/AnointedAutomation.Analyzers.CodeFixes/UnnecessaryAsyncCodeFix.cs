// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from AsyncFixer AsyncFixer01 code fix, Copyright (c) AsyncFixer authors, licensed under Apache-2.0. Modified by Anointed Automation.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;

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
            if (root == null)
            {
                return;
            }

            foreach (Diagnostic diagnostic in context.Diagnostics)
            {
                SyntaxNode? node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

                LocalFunctionStatementSyntax? localFunction = null;
                if (node != null)
                {
                    localFunction = node.FirstAncestorOrSelf<LocalFunctionStatementSyntax>();
                }
                if (localFunction != null)
                {
                    context.RegisterCodeFix(
                        CodeAction.Create(
                            title: Title,
                            createChangedDocument: c => RemoveAsyncAwaitFromLocalFunction(context.Document, localFunction, c),
                            equivalenceKey: DiagnosticIds.Rule32),
                        diagnostic);
                    continue;
                }

                MethodDeclarationSyntax? method = null;
                if (node != null)
                {
                    method = node.FirstAncestorOrSelf<MethodDeclarationSyntax>();
                }
                if (method != null)
                {
                    context.RegisterCodeFix(
                        CodeAction.Create(
                            title: Title,
                            createChangedDocument: c => RemoveAsyncAwaitFromMethod(context.Document, method, c),
                            equivalenceKey: DiagnosticIds.Rule32),
                        diagnostic);
                }
            }
        }

        private static Task<Document> RemoveAsyncAwaitFromMethod(Document document, MethodDeclarationSyntax methodDecl, CancellationToken cancellationToken)
            => RemoveAsyncAwaitCore(document, methodDecl, cancellationToken);

        private static Task<Document> RemoveAsyncAwaitFromLocalFunction(Document document, LocalFunctionStatementSyntax localFunc, CancellationToken cancellationToken)
            => RemoveAsyncAwaitCore(document, localFunc, cancellationToken);

        private static async Task<Document> RemoveAsyncAwaitCore(Document document, SyntaxNode functionNode, CancellationToken cancellationToken)
        {
            SemanticModel? semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            if (semanticModel == null)
            {
                return document;
            }

            ArrowExpressionClauseSyntax? expressionBody = null;
            BlockSyntax? body = null;
            if (functionNode is MethodDeclarationSyntax methodNode)
            {
                expressionBody = methodNode.ExpressionBody;
                body = methodNode.Body;
            }
            else if (functionNode is LocalFunctionStatementSyntax localNode)
            {
                expressionBody = localNode.ExpressionBody;
                body = localNode.Body;
            }

            List<SyntaxReplacementPair> pairs = new List<SyntaxReplacementPair>();

            if (expressionBody != null)
            {
                AwaitExpressionSyntax? awaitExpr = functionNode.DescendantNodes().OfType<AwaitExpressionSyntax>().FirstOrDefault();
                if (awaitExpr != null)
                {
                    ExpressionSyntax newExpr = RemoveAwaitFromExpression(awaitExpr);
                    pairs.Add(new SyntaxReplacementPair(awaitExpr, newExpr));
                }
            }
            else
            {
                CollectReplacementsFromBody(semanticModel, body, pairs);
            }

            SyntaxNode newFunctionNode;
            if (functionNode is MethodDeclarationSyntax methodDecl)
            {
                newFunctionNode = UpdateMethodDeclaration(methodDecl, pairs);
            }
            else
            {
                newFunctionNode = UpdateLocalFunction((LocalFunctionStatementSyntax)functionNode, pairs);
            }

            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (root == null)
            {
                return document;
            }

            SyntaxNode newRoot = root.ReplaceNode(functionNode, newFunctionNode);
            return document.WithSyntaxRoot(newRoot);
        }

        private static MethodDeclarationSyntax UpdateMethodDeclaration(MethodDeclarationSyntax methodDecl, List<SyntaxReplacementPair> pairs)
        {
            MethodDeclarationSyntax newMethodDecl = methodDecl.ReplaceNodes(
                pairs.Select(p => p.OldNode),
                (oldNode, _) => pairs.First(p => p.OldNode == oldNode).NewNode);

            SyntaxToken asyncModifier = newMethodDecl.Modifiers.First(m => m.IsKind(SyntaxKind.AsyncKeyword));
            if (asyncModifier.HasLeadingTrivia)
            {
                newMethodDecl = newMethodDecl.WithModifiers(newMethodDecl.Modifiers.Remove(asyncModifier)).WithLeadingTrivia(asyncModifier.LeadingTrivia);
            }
            else
            {
                newMethodDecl = newMethodDecl.WithModifiers(newMethodDecl.Modifiers.Remove(asyncModifier));
            }

            if (ReturnsVoid(newMethodDecl))
            {
                TypeSyntax newType = SyntaxFactory.ParseTypeName("System.Threading.Tasks.Task")
                    .WithAdditionalAnnotations(Simplifier.Annotation)
                    .WithTrailingTrivia(newMethodDecl.ReturnType.GetTrailingTrivia());
                newMethodDecl = newMethodDecl.WithReturnType(newType);
            }

            return newMethodDecl;
        }

        private static LocalFunctionStatementSyntax UpdateLocalFunction(LocalFunctionStatementSyntax localFunc, List<SyntaxReplacementPair> pairs)
        {
            LocalFunctionStatementSyntax newLocalFunc = localFunc.ReplaceNodes(
                pairs.Select(p => p.OldNode),
                (oldNode, _) => pairs.First(p => p.OldNode == oldNode).NewNode);

            SyntaxToken asyncModifier = newLocalFunc.Modifiers.First(m => m.IsKind(SyntaxKind.AsyncKeyword));
            if (asyncModifier.HasLeadingTrivia)
            {
                newLocalFunc = newLocalFunc.WithModifiers(newLocalFunc.Modifiers.Remove(asyncModifier)).WithLeadingTrivia(asyncModifier.LeadingTrivia);
            }
            else
            {
                newLocalFunc = newLocalFunc.WithModifiers(newLocalFunc.Modifiers.Remove(asyncModifier));
            }

            bool returnsVoid = newLocalFunc.ReturnType is PredefinedTypeSyntax predefined &&
                              predefined.Keyword.IsKind(SyntaxKind.VoidKeyword);
            if (returnsVoid)
            {
                TypeSyntax newType = SyntaxFactory.ParseTypeName("System.Threading.Tasks.Task")
                    .WithAdditionalAnnotations(Simplifier.Annotation)
                    .WithTrailingTrivia(newLocalFunc.ReturnType.GetTrailingTrivia());
                newLocalFunc = newLocalFunc.WithReturnType(newType);
            }

            return newLocalFunc;
        }

        private static void CollectReplacementsFromBody(SemanticModel semanticModel, BlockSyntax? body, List<SyntaxReplacementPair> pairs)
        {
            if (body == null)
            {
                return;
            }

            ControlFlowAnalysis? controlFlow = semanticModel.AnalyzeControlFlow(body);
            ImmutableArray<SyntaxNode> returnStatements;
            if (controlFlow == null)
            {
                returnStatements = ImmutableArray<SyntaxNode>.Empty;
            }
            else
            {
                returnStatements = controlFlow.ReturnStatements;
            }
            if (returnStatements.Any())
            {
                foreach (SyntaxNode temp in returnStatements)
                {
                    AwaitExpressionSyntax? awaitExpr = null;
                    if (temp is ReturnStatementSyntax returnStatement && returnStatement.Expression is AwaitExpressionSyntax awaitExpression)
                    {
                        awaitExpr = awaitExpression;
                    }
                    if (awaitExpr != null)
                    {
                        ExpressionSyntax newExpr = RemoveAwaitFromExpression(awaitExpr);
                        pairs.Add(new SyntaxReplacementPair(awaitExpr, newExpr));
                    }
                }
            }
            else
            {
                CollectReplacementsFromLastStatement(body, pairs);
            }
        }

        private static void CollectReplacementsFromLastStatement(BlockSyntax body, List<SyntaxReplacementPair> pairs)
        {
            StatementSyntax? lastStatement = body.Statements.LastOrDefault();
            if (lastStatement is BlockSyntax block)
            {
                lastStatement = block.Statements.LastOrDefault();
            }

            if (lastStatement is ExpressionStatementSyntax exprStmt && exprStmt.Expression is AwaitExpressionSyntax awaitExpr)
            {
                ExpressionSyntax newExpr = RemoveAwaitFromExpression(awaitExpr);
                StatementSyntax newStatement = SyntaxFactory.ReturnStatement(newExpr)
                    .WithAdditionalAnnotations(Formatter.Annotation)
                    .WithLeadingTrivia(lastStatement.GetLeadingTrivia())
                    .WithTrailingTrivia(lastStatement.GetTrailingTrivia());
                pairs.Add(new SyntaxReplacementPair(lastStatement, newStatement));
            }
            else if (lastStatement is IfStatementSyntax ifStatement)
            {
                CollectIfElseReplacements(ifStatement, pairs);
            }
        }

        private static void CollectIfElseReplacements(IfStatementSyntax ifStatement, List<SyntaxReplacementPair> pairs)
        {
            CollectBranchReplacement(ifStatement.Statement, pairs);
            if (ifStatement.Else != null)
            {
                StatementSyntax elseStatement = ifStatement.Else.Statement;
                if (elseStatement is IfStatementSyntax nestedIf)
                {
                    CollectIfElseReplacements(nestedIf, pairs);
                }
                else
                {
                    CollectBranchReplacement(elseStatement, pairs);
                }
            }
        }

        private static void CollectBranchReplacement(StatementSyntax branchStatement, List<SyntaxReplacementPair> pairs)
        {
            StatementSyntax? lastStatement = branchStatement;
            if (branchStatement is BlockSyntax block)
            {
                lastStatement = block.Statements.LastOrDefault();
            }

            if (lastStatement is ExpressionStatementSyntax exprStmt && exprStmt.Expression is AwaitExpressionSyntax awaitExpr)
            {
                ExpressionSyntax newExpr = RemoveAwaitFromExpression(awaitExpr);
                StatementSyntax newStatement = SyntaxFactory.ReturnStatement(newExpr)
                    .WithAdditionalAnnotations(Formatter.Annotation)
                    .WithLeadingTrivia(lastStatement.GetLeadingTrivia())
                    .WithTrailingTrivia(lastStatement.GetTrailingTrivia());
                pairs.Add(new SyntaxReplacementPair(lastStatement, newStatement));
            }
        }

        private static ExpressionSyntax RemoveAwaitFromExpression(AwaitExpressionSyntax awaitExpr)
        {
            ExpressionSyntax trimmedExpr = RemoveConfigureAwait(awaitExpr.Expression);
            SyntaxNode newExpr = awaitExpr.ReplaceNode(awaitExpr.Expression, trimmedExpr);
            AwaitExpressionSyntax awaitExpression = (AwaitExpressionSyntax)newExpr;
            return awaitExpression.Expression.WithAdditionalAnnotations(Simplifier.Annotation);
        }

        private static bool ReturnsVoid(MethodDeclarationSyntax method) => string.Equals(method.ReturnType.ToString(), "void", StringComparison.Ordinal);

        private static ExpressionSyntax RemoveConfigureAwait(ExpressionSyntax expression)
        {
            if (expression is InvocationExpressionSyntax invoc &&
                invoc.Expression is MemberAccessExpressionSyntax expr &&
                string.Equals(expr.Name.Identifier.ValueText, "ConfigureAwait", StringComparison.Ordinal))
            {
                return expr.Expression;
            }

            return expression;
        }

        private sealed class SyntaxReplacementPair
        {
            public readonly SyntaxNode NewNode;
            public readonly SyntaxNode OldNode;

            public SyntaxReplacementPair(SyntaxNode oldNode, SyntaxNode newNode)
            {
                OldNode = oldNode ?? throw new ArgumentNullException(nameof(oldNode));
                NewNode = newNode ?? throw new ArgumentNullException(nameof(newNode));
            }
        }
    }
}
