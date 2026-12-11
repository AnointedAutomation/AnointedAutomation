// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Composition;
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
    /// The AA0001 code fix: replaces the <c>var</c> keyword with the type the compiler inferred.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ExplicitTypeCodeFixProvider)), Shared]
    public sealed class ExplicitTypeCodeFixProvider : CodeFixProvider
    {
        private const string Title = "Use the explicit type";

        /// <summary>
        /// Gets the id this fix handles.
        /// </summary>
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(DiagnosticIds.Rule1);

        /// <summary>
        /// Gets the batch fixer, so a document, project or solution can be fixed at once.
        /// </summary>
        /// <returns>The well-known batch fixer.</returns>
        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        /// <summary>
        /// Registers the fix for a reported <c>var</c>. The deconstruction form <c>var (a, b)</c> and a type that
        /// cannot be named (anonymous, error) keep the diagnostic and get no action.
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

            SyntaxNode node = root.FindNode(context.Span, getInnermostNodeForTie: true);
            if (!(node is IdentifierNameSyntax identifier) || !identifier.IsVar)
            {
                return;
            }

            if (identifier.Parent is DeclarationExpressionSyntax declaration && declaration.Designation is ParenthesizedVariableDesignationSyntax)
            {
                return;
            }

            Diagnostic diagnostic = context.Diagnostics[0];
            context.RegisterCodeFix(
                CodeAction.Create(
                    title: Title,
                    createChangedDocument: cancellationToken => FixAsync(context.Document, identifier, cancellationToken),
                    equivalenceKey: DiagnosticIds.Rule1),
                diagnostic);
        }

        private static async Task<Document> FixAsync(Document document, IdentifierNameSyntax identifier, CancellationToken cancellationToken)
        {
            SemanticModel? model = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (model == null || root == null)
            {
                return document;
            }

            ITypeSymbol? type = ResolveType(model, identifier);
            if (!TypeNames.CanBeWritten(type) || type == null)
            {
                return document;
            }

            string text = type.ToMinimalDisplayString(model, identifier.SpanStart, TypeNames.Format);
            TypeSyntax replacement = Microsoft.CodeAnalysis.CSharp.SyntaxFactory.ParseTypeName(text)
                .WithTriviaFrom(identifier)
                .WithAdditionalAnnotations(Simplifier.Annotation, Formatter.Annotation);

            return document.WithSyntaxRoot(root.ReplaceNode(identifier, replacement));
        }

        private static ITypeSymbol? ResolveType(SemanticModel model, IdentifierNameSyntax identifier)
        {
            switch (identifier.Parent)
            {
                case VariableDeclarationSyntax declaration:
                    if (declaration.Variables.Count == 0)
                    {
                        return null;
                    }

                    return TypeOf(model.GetDeclaredSymbol(declaration.Variables[0]));
                case ForEachStatementSyntax statement:
                    return model.GetForEachStatementInfo(statement).ElementType;
                case DeclarationExpressionSyntax expression:
                    return TypeOfDesignation(model, expression.Designation);
                case DeclarationPatternSyntax pattern:
                    return TypeOfDesignation(model, pattern.Designation);
                case VarPatternSyntax varPattern:
                    return TypeOfDesignation(model, varPattern.Designation);
                default:
                    return null;
            }
        }

        private static ITypeSymbol? TypeOfDesignation(SemanticModel model, VariableDesignationSyntax? designation)
        {
            if (designation is SingleVariableDesignationSyntax single)
            {
                return TypeOf(model.GetDeclaredSymbol(single));
            }

            return null;
        }

        private static ITypeSymbol? TypeOf(ISymbol? symbol)
        {
            switch (symbol)
            {
                case ILocalSymbol local:
                    return local.Type;
                case IFieldSymbol field:
                    return field.Type;
                case IPropertySymbol property:
                    return property.Type;
                case IParameterSymbol parameter:
                    return parameter.Type;
                case IEventSymbol eventSymbol:
                    return eventSymbol.Type;
                default:
                    return null;
            }
        }
    }
}
