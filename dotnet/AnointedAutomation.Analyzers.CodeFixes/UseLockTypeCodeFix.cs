// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from Meziantou.Analyzer MA0158 code fix, Copyright (c) Meziantou, licensed under MIT. Modified by Anointed Automation.

using System;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.Formatting;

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
            SyntaxNode? nodeToFix = null;
            if (root != null)
            {
                nodeToFix = root.FindNode(context.Span, getInnermostNodeForTie: true);
            }
            if (nodeToFix == null)
            {
                return;
            }

            SemanticModel? semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
            if (semanticModel == null)
            {
                return;
            }

            INamedTypeSymbol? lockType = semanticModel.Compilation.GetTypeByMetadataName("System.Threading.Lock");
            if (lockType == null)
            {
                return;
            }

            VariableDeclaratorSyntax? variableDeclarator = nodeToFix.FirstAncestorOrSelf<VariableDeclaratorSyntax>();
            if (variableDeclarator == null)
            {
                return;
            }

            ISymbol? symbol = semanticModel.GetDeclaredSymbol(variableDeclarator, context.CancellationToken);
            if (symbol == null)
            {
                return;
            }

            if (!(variableDeclarator.Parent is VariableDeclarationSyntax declaration) || declaration.Variables.Count != 1)
            {
                return;
            }

            context.RegisterCodeFix(
                CodeAction.Create(Title, ct => UseLockType(context.Document, declaration, symbol, lockType, ct), equivalenceKey: Title),
                context.Diagnostics);
        }

        private static async Task<Solution> UseLockType(Document document, VariableDeclarationSyntax declaration, ISymbol symbol, INamedTypeSymbol lockType, CancellationToken cancellationToken)
        {
            Solution solution = document.Project.Solution;
            SolutionEditor solutionEditor = new SolutionEditor(solution);
            DocumentEditor editor = await solutionEditor.GetDocumentEditorAsync(document.Id, cancellationToken).ConfigureAwait(false);

            editor.ReplaceNode(
                declaration.Type,
                editor.Generator.TypeExpression(lockType).WithTriviaFrom(declaration.Type).WithAdditionalAnnotations(Formatter.Annotation));

            VariableDeclaratorSyntax variableDeclarator = declaration.Variables[0];
            if (variableDeclarator.Initializer != null && IsObjectCreation(editor.SemanticModel, variableDeclarator.Initializer.Value, cancellationToken))
            {
                editor.ReplaceNode(variableDeclarator.Initializer.Value, ImplicitObjectCreationExpression().WithTriviaFrom(variableDeclarator.Initializer.Value));
            }

            await UpdateReferenceAssignmentsAsync(solution, solutionEditor, symbol, cancellationToken).ConfigureAwait(false);
            return solutionEditor.GetChangedSolution();
        }

        private static async Task UpdateReferenceAssignmentsAsync(Solution solution, SolutionEditor solutionEditor, ISymbol symbol, CancellationToken cancellationToken)
        {
            System.Collections.Generic.IEnumerable<ReferencedSymbol> references = await SymbolFinder.FindReferencesAsync(symbol, solution, cancellationToken).ConfigureAwait(false);
            foreach (ReferencedSymbol reference in references)
            {
                foreach (ReferenceLocation location in reference.Locations)
                {
                    await UpdateReferenceLocationAsync(solution, solutionEditor, location, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        private static async Task UpdateReferenceLocationAsync(Solution solution, SolutionEditor solutionEditor, ReferenceLocation location, CancellationToken cancellationToken)
        {
            if (solution.GetDocument(location.Document.Id) == null)
            {
                return;
            }

            DocumentEditor referenceEditor = await solutionEditor.GetDocumentEditorAsync(location.Document.Id, cancellationToken).ConfigureAwait(false);
            SyntaxNode? referenceNode = referenceEditor.OriginalRoot.FindNode(location.Location.SourceSpan, getInnermostNodeForTie: true);
            if (referenceNode == null)
            {
                return;
            }

            if (referenceNode.Parent is MemberAccessExpressionSyntax memberAccess && memberAccess.Name == referenceNode)
            {
                referenceNode = memberAccess;
            }

            if (!(referenceNode.Parent is AssignmentExpressionSyntax assignment) || assignment.Left != referenceNode)
            {
                return;
            }

            if (!IsObjectCreation(referenceEditor.SemanticModel, assignment.Right, cancellationToken))
            {
                return;
            }

            referenceEditor.ReplaceNode(assignment.Right, ImplicitObjectCreationExpression().WithTriviaFrom(assignment.Right));
        }

        private static bool IsObjectCreation(SemanticModel semanticModel, ExpressionSyntax expression, CancellationToken cancellationToken)
        {
            return semanticModel.GetOperation(expression, cancellationToken) is IObjectCreationOperation { Type.SpecialType: SpecialType.System_Object };
        }
    }
}
