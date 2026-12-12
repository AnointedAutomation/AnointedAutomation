// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Rename;

namespace AnointedAutomation.Analyzers.CodeFixes
{
    /// <summary>
    /// The AA0007 code fix: renames the member to its expected casing with <see cref="Renamer"/>, so every reference
    /// across the solution follows. It offers nothing when the new name is already taken in the containing type.
    /// </summary>
    /// <remarks>
    /// A rename of a persisted member can change its MongoDB element name, so the fix says so in its title and never
    /// runs automatically; the developer checks the stored element names before applying it.
    /// </remarks>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(HybridMemberCasingCodeFixProvider)), Shared]
    public sealed class HybridMemberCasingCodeFixProvider : CodeFixProvider
    {
        private const string ExpectedNameProperty = "expectedName";
        private const string TitleFormat = "Rename to '{0}' (check stored element names)";

        /// <summary>
        /// Gets the id this fix handles.
        /// </summary>
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(DiagnosticIds.Rule7);

        /// <summary>
        /// Gets the batch fixer, so a document, project or solution can be fixed at once.
        /// </summary>
        /// <returns>The well-known batch fixer.</returns>
        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        /// <summary>
        /// Registers the rename when the member is found and the new name does not collide.
        /// </summary>
        /// <param name="context">The code-fix context.</param>
        /// <returns>A task that completes when the action is registered.</returns>
        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            Diagnostic diagnostic = context.Diagnostics[0];
            if (!diagnostic.Properties.TryGetValue(ExpectedNameProperty, out string? expected) || expected == null)
            {
                return;
            }

            SyntaxNode? root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            SemanticModel? model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
            if (root == null || model == null)
            {
                return;
            }

            SyntaxNode node = root.FindNode(context.Span, getInnermostNodeForTie: true);
            ISymbol? symbol = MemberSymbol(model, node, expected);
            if (symbol == null || HasCollision(symbol, expected))
            {
                return;
            }

            string title = string.Format(TitleFormat, expected);
            context.RegisterCodeFix(
                CodeAction.Create(
                    title: title,
                    createChangedDocument: cancellationToken => RenameAsync(context.Document, symbol, expected, cancellationToken),
                    equivalenceKey: DiagnosticIds.Rule7),
                diagnostic);
        }

        private static ISymbol? MemberSymbol(SemanticModel model, SyntaxNode node, string expected)
        {
            if (node is VariableDeclaratorSyntax declarator)
            {
                return model.GetDeclaredSymbol(declarator);
            }

            if (node is PropertyDeclarationSyntax property)
            {
                return model.GetDeclaredSymbol(property);
            }

            // A record positional parameter is checked through the property it declares, so the fix renames that
            // property and the parameter follows.
            if (node is ParameterSyntax parameter)
            {
                IParameterSymbol? parameterSymbol = model.GetDeclaredSymbol(parameter) as IParameterSymbol;
                if (parameterSymbol != null && parameterSymbol.ContainingSymbol is INamedTypeSymbol owner)
                {
                    foreach (ISymbol candidate in owner.GetMembers(parameterSymbol.Name))
                    {
                        if (candidate is IPropertySymbol)
                        {
                            return candidate;
                        }
                    }
                }
            }

            return null;
        }

        private static bool HasCollision(ISymbol symbol, string newName)
        {
            INamedTypeSymbol? containing = symbol.ContainingType;
            if (containing == null)
            {
                return true;
            }

            foreach (ISymbol candidate in containing.GetMembers(newName))
            {
                if (!SymbolEqualityComparer.Default.Equals(candidate, symbol))
                {
                    return true;
                }
            }

            foreach (ISymbol candidate in containing.GetMembers())
            {
                if (candidate is IMethodSymbol method)
                {
                    foreach (IParameterSymbol parameter in method.Parameters)
                    {
                        if (string.Equals(parameter.Name, newName, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static async Task<Document> RenameAsync(Document document, ISymbol symbol, string newName, CancellationToken cancellationToken)
        {
            Solution renamed = await Renamer.RenameSymbolAsync(
                document.Project.Solution,
                symbol,
                new SymbolRenameOptions(),
                newName,
                cancellationToken).ConfigureAwait(false);

            return renamed.GetDocument(document.Id) ?? document;
        }
    }
}
