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
    /// The AA0003 code fix: turns <c>x is null</c> into <c>x == null</c>, <c>x is 5</c> into <c>x == 5</c>, and the
    /// <c>is not</c> forms into <c>!=</c>. It offers nothing when the rewrite would change behaviour.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(IsPatternComparisonCodeFixProvider)), Shared]
    public sealed class IsPatternComparisonCodeFixProvider : CodeFixProvider
    {
        private const string Title = "Use == or != instead of an 'is' comparison";

        /// <summary>
        /// Gets the id this fix handles.
        /// </summary>
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(DiagnosticIds.Rule3);

        /// <summary>
        /// Gets the batch fixer, so a document, project or solution can be fixed at once.
        /// </summary>
        /// <returns>The well-known batch fixer.</returns>
        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        /// <summary>
        /// Registers the fix when the pattern is a single constant (optionally negated) and the rewrite keeps the
        /// runtime check the pattern performs.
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
            IsPatternExpressionSyntax? isPattern = node.FirstAncestorOrSelf<IsPatternExpressionSyntax>();
            if (isPattern == null)
            {
                return;
            }

            PatternSyntax pattern = isPattern.Pattern;
            SyntaxKind kind = SyntaxKind.EqualsExpression;
            if (pattern is UnaryPatternSyntax unary && unary.IsKind(SyntaxKind.NotPattern))
            {
                kind = SyntaxKind.NotEqualsExpression;
                pattern = unary.Pattern;
            }

            if (!(pattern is ConstantPatternSyntax constant))
            {
                return;
            }

            SemanticModel? model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
            if (model == null || !CanRewrite(model, isPattern, constant))
            {
                return;
            }

            Diagnostic diagnostic = context.Diagnostics[0];
            context.RegisterCodeFix(
                CodeAction.Create(
                    title: Title,
                    createChangedDocument: cancellationToken => FixAsync(context.Document, isPattern, CreateComparison(isPattern, constant, kind), cancellationToken),
                    equivalenceKey: DiagnosticIds.Rule3),
                diagnostic);
        }

        private static bool CanRewrite(SemanticModel model, IsPatternExpressionSyntax isPattern, ConstantPatternSyntax constant)
        {
            ITypeSymbol? operandType = model.GetTypeInfo(isPattern.Expression).Type;
            if (operandType == null)
            {
                return false;
            }

            bool isNull = constant.Expression is LiteralExpressionSyntax literal
                && literal.IsKind(SyntaxKind.NullLiteralExpression);

            // A user-defined operator == would run instead of the pattern's reference or value check. string and
            // decimal declare one too, so a string or decimal constant keeps its diagnostic and gets no fix.
            if (!isNull && DeclaresEqualityOperator(operandType))
            {
                return false;
            }

            // An unconstrained type parameter cannot use == with a non-null constant.
            if (!isNull
                && operandType is ITypeParameterSymbol parameter
                && !parameter.HasReferenceTypeConstraint
                && !parameter.HasValueTypeConstraint)
            {
                return false;
            }

            // The constant has to reach the operand type, or the rewrite would not compile.
            return model.ClassifyConversion(constant.Expression, operandType).Exists;
        }

        private static BinaryExpressionSyntax CreateComparison(
            IsPatternExpressionSyntax isPattern, ConstantPatternSyntax constant, SyntaxKind kind)
        {
            return SyntaxFactory.BinaryExpression(
                kind,
                isPattern.Expression.WithoutTrivia(),
                constant.Expression.WithoutTrivia());
        }

        private static bool DeclaresEqualityOperator(ITypeSymbol type)
        {
            if (type.GetMembers("op_Equality").Length > 0)
            {
                return true;
            }

            return type.OriginalDefinition.GetMembers("op_Equality").Length > 0;
        }

        private static async Task<Document> FixAsync(
            Document document,
            IsPatternExpressionSyntax isPattern,
            BinaryExpressionSyntax comparison,
            CancellationToken cancellationToken)
        {
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (root == null)
            {
                return document;
            }

            // 'is' binds tighter than '==', so the pattern can sit where a comparison cannot: 'flag == value is null'
            // is 'flag == (value is null)'. Parenthesize every replacement and let the simplifier drop the parentheses
            // the new position does not need.
            ExpressionSyntax replacement = SyntaxFactory.ParenthesizedExpression(comparison)
                .WithTriviaFrom(isPattern)
                .WithAdditionalAnnotations(Simplifier.Annotation, Formatter.Annotation);

            return document.WithSyntaxRoot(root.ReplaceNode(isPattern, replacement));
        }
    }
}
