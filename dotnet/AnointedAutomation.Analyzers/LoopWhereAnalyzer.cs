// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0031: report a foreach whose body is only an if that filters the loop variable. Such a loop can be expressed
    /// as a Where filter and is easier to read.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class LoopWhereAnalyzer : DiagnosticAnalyzer
    {

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0031.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule31,
            title: "Filter with Where instead of an if inside the loop",
            messageFormat: "Filter with .Where(...) instead of an if inside the loop",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "A foreach whose only work is an if that filters the loop variable can be expressed as a Where filter.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the foreach analysis.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.ForEachStatement);
        }

        private static void Analyze(SyntaxNodeAnalysisContext context)
        {
            ForEachStatementSyntax forEach = (ForEachStatementSyntax)context.Node;
            if (GeneratedCode.IsGenerated(forEach.SyntaxTree))
            {
                return;
            }

            IfStatementSyntax? ifStatement = GetSingleIf(forEach.Statement);
            if (ifStatement == null)
            {
                return;
            }

            if (ifStatement.Else != null)
            {
                return;
            }

            ILocalSymbol? loopSymbol = context.SemanticModel.GetDeclaredSymbol(forEach, context.CancellationToken);
            if (loopSymbol == null)
            {
                return;
            }

            if (!ConditionReadsLoopVariable(ifStatement.Condition, loopSymbol, context.SemanticModel, context.CancellationToken))
            {
                return;
            }

            if (ConditionDeclaresVariable(ifStatement.Condition))
            {
                return;
            }

            if (ConditionUsesUncapturableValue(ifStatement.Condition, context.SemanticModel, context.CancellationToken))
            {
                return;
            }

            if (!IsFilterableEnumerable(forEach.Expression, context.SemanticModel, context.CancellationToken))
            {
                return;
            }

            if (BodyHasDisqualifyingConstruct(ifStatement.Statement, loopSymbol, context.SemanticModel, context.CancellationToken))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, forEach.ForEachKeyword.GetLocation()));
        }

        private static bool BodyHasDisqualifyingConstruct(StatementSyntax statement, ILocalSymbol loopSymbol, SemanticModel semanticModel, System.Threading.CancellationToken cancellationToken)
        {
            SyntaxNode[] nodes = statement.DescendantNodesAndSelf(descendIntoTrivia: false).ToArray();
            for (int i = 0; i < nodes.Length; i++)
            {
                if (IsDisqualifyingNode(nodes[i], loopSymbol, semanticModel, cancellationToken))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsDisqualifyingNode(SyntaxNode node, ILocalSymbol loopSymbol, SemanticModel semanticModel, System.Threading.CancellationToken cancellationToken)
        {
            if (node is YieldStatementSyntax || node is AwaitExpressionSyntax || node is RefExpressionSyntax)
            {
                return true;
            }

            if (node is LocalDeclarationStatementSyntax localDeclaration)
            {
                return HasRefLocalInitializer(localDeclaration);
            }

            if (node is AssignmentExpressionSyntax assignment)
            {
                return IsLoopVariable(assignment.Left, loopSymbol, semanticModel, cancellationToken);
            }

            if (node is ArgumentSyntax argument && argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword))
            {
                return IsLoopVariable(argument.Expression, loopSymbol, semanticModel, cancellationToken);
            }

            return false;
        }

        private static bool HasRefLocalInitializer(LocalDeclarationStatementSyntax localDeclaration)
        {
            SeparatedSyntaxList<VariableDeclaratorSyntax> variables = localDeclaration.Declaration.Variables;
            for (int i = 0; i < variables.Count; i++)
            {
                EqualsValueClauseSyntax? initializer = variables[i].Initializer;
                if (initializer != null && initializer.Value is RefExpressionSyntax)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ConditionReadsLoopVariable(ExpressionSyntax condition, ILocalSymbol loopSymbol, SemanticModel semanticModel, System.Threading.CancellationToken cancellationToken)
        {
            bool found = false;
            foreach (SyntaxNode node in condition.DescendantNodesAndSelf())
            {
                if (found)
                {
                    break;
                }

                IdentifierNameSyntax? identifier = node as IdentifierNameSyntax;
                if (identifier != null && IsLoopVariable(identifier, loopSymbol, semanticModel, cancellationToken))
                {
                    found = true;
                }
            }

            return found;
        }

        private static bool ConditionDeclaresVariable(ExpressionSyntax condition)
        {
            return condition.DescendantNodesAndSelf().Any(node => node is DeclarationExpressionSyntax || node is DeclarationPatternSyntax);
        }

        private static bool ConditionUsesUncapturableValue(ExpressionSyntax condition, SemanticModel semanticModel, System.Threading.CancellationToken cancellationToken)
        {
            return ConditionHasRefLikeType(condition, semanticModel, cancellationToken)
                || ConditionHasRefSymbol(condition, semanticModel, cancellationToken);
        }

        private static bool ConditionHasRefLikeType(ExpressionSyntax condition, SemanticModel semanticModel, System.Threading.CancellationToken cancellationToken)
        {
            return condition.DescendantNodesAndSelf().OfType<ExpressionSyntax>().Any(expression =>
            {
                ITypeSymbol? type = semanticModel.GetTypeInfo(expression, cancellationToken).Type;
                return type != null && type.IsRefLikeType;
            });
        }

        private static bool ConditionHasRefSymbol(ExpressionSyntax condition, SemanticModel semanticModel, System.Threading.CancellationToken cancellationToken)
        {
            return condition.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(identifier =>
            {
                ISymbol? symbol = semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol;
                return (symbol is IParameterSymbol parameter && parameter.RefKind != RefKind.None)
                    || (symbol is ILocalSymbol local && local.IsRef);
            });
        }

        private static IfStatementSyntax? GetSingleIf(StatementSyntax statement)
        {
            if (statement is IfStatementSyntax direct)
            {
                return direct;
            }

            if (statement is BlockSyntax block)
            {
                if (block.Statements.Count != 1)
                {
                    return null;
                }

                if (block.Statements[0] is IfStatementSyntax nested)
                {
                    return nested;
                }
            }

            return null;
        }

        private static bool ImplementsGenericEnumerable(ITypeSymbol type, INamedTypeSymbol genericEnumerable)
        {
            if (type is INamedTypeSymbol named && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, genericEnumerable))
            {
                return true;
            }

            ImmutableArray<INamedTypeSymbol>.Enumerator enumerator = type.AllInterfaces.GetEnumerator();
            while (enumerator.MoveNext())
            {
                if (SymbolEqualityComparer.Default.Equals(enumerator.Current.OriginalDefinition, genericEnumerable))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsFilterableEnumerable(ExpressionSyntax expression, SemanticModel semanticModel, System.Threading.CancellationToken cancellationToken)
        {
            ITypeSymbol? type = semanticModel.GetTypeInfo(expression, cancellationToken).Type;
            if (type == null)
            {
                return false;
            }

            if (type.TypeKind == TypeKind.Array)
            {
                return true;
            }

            if (IsSpanLike(type))
            {
                return false;
            }

            INamedTypeSymbol? genericEnumerable = semanticModel.Compilation.GetTypeByMetadataName("System.Collections.Generic.IEnumerable`1");
            if (genericEnumerable == null)
            {
                return false;
            }

            return ImplementsGenericEnumerable(type, genericEnumerable);
        }

        private static bool IsLoopVariable(SyntaxNode node, ILocalSymbol loopSymbol, SemanticModel semanticModel, System.Threading.CancellationToken cancellationToken)
        {
            if (!(node is ExpressionSyntax expression))
            {
                return false;
            }

            ISymbol? symbol = semanticModel.GetSymbolInfo(expression, cancellationToken).Symbol;
            return SymbolEqualityComparer.Default.Equals(symbol, loopSymbol);
        }

        private static bool IsSpanLike(ITypeSymbol type)
        {
            string name = type.ToDisplayString();
            return string.Equals(name, "System.Span<T>", StringComparison.Ordinal)
                || string.Equals(name, "System.ReadOnlySpan<T>", StringComparison.Ordinal)
                || (type is INamedTypeSymbol named
                    && (string.Equals(named.OriginalDefinition.ToDisplayString(), "System.Span<T>", StringComparison.Ordinal)
                        || string.Equals(named.OriginalDefinition.ToDisplayString(), "System.ReadOnlySpan<T>", StringComparison.Ordinal)));
        }
    }
}
