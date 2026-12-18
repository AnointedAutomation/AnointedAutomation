// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0002: report <c>==</c> and <c>!=</c> between two strings. A string comparison states its
    /// <see cref="StringComparison"/>, so the culture and case rule is visible where the comparison is written.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class StringEqualityAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The comparison the code fix writes. Default <see cref="StringComparisonMode.Ordinal"/>.
        /// </summary>
        public const string DefaultComparisonKey = "aa0002.default_comparison";

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0002.md";

        /// <summary>
        /// Whether a comparison inside a lambda converted to an expression tree is skipped. Default <c>true</c>,
        /// because <c>string.Equals(a, b, StringComparison)</c> does not translate to a LINQ provider query.
        /// </summary>
        public const string SkipExpressionTreesKey = "aa0002.skip_expression_trees";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule2,
            title: "Compare strings with string.Equals and a StringComparison",
            messageFormat: "Compare strings with string.Equals(a, b, StringComparison) instead of '{0}'",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An '==' or '!=' between two strings hides the culture and case rule. string.Equals(a, b, StringComparison) states it, is null-safe exactly like '==', and is the only form the reading of the code can audit.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers the binary operators, then reads the per-tree option when one is reported.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);

                // The code fix reads this key. Reading it here keeps a typo from silently selecting the default
                // comparison: a value that names no StringComparison becomes AA9000 at the end of the compilation.
                startContext.RegisterSyntaxTreeAction(treeContext =>
                {
                    if (GeneratedCode.IsGenerated(treeContext.Tree))
                    {
                        return;
                    }

                    reader.GetEnum(treeContext.Tree, DefaultComparisonKey, StringComparisonMode.Ordinal);
                });

                startContext.RegisterOperationAction(
                    operationContext => Analyze(operationContext, reader),
                    OperationKind.BinaryOperator);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        private static void Analyze(OperationAnalysisContext context, AnalyzerOptionsReader reader)
        {
            IBinaryOperation binary = (IBinaryOperation)context.Operation;
            if (!IsStringComparison(binary))
            {
                return;
            }

            SyntaxTree tree = binary.Syntax.SyntaxTree;
            if (GeneratedCode.IsGenerated(tree))
            {
                return;
            }

            if (reader.GetBool(tree, SkipExpressionTreesKey, defaultValue: true)
                && IsInsideExpressionTree(binary))
            {
                return;
            }

            Report(context, binary);
        }

        private static bool IsStringComparison(IBinaryOperation binary)
        {
            if (binary.OperatorKind != BinaryOperatorKind.Equals && binary.OperatorKind != BinaryOperatorKind.NotEquals)
            {
                return false;
            }

            // Both operands must be strings. Roslyn sets OperatorMethod only for a user-defined operator; a built-in
            // string '==' or '!=' has none, so the operand types identify the string operator. An object and a string
            // compare by reference and keep that comparison, which is not reported.
            if (!IsString(binary.LeftOperand) || !IsString(binary.RightOperand))
            {
                return false;
            }

            // A null check is not a string comparison: 's == null' keeps its meaning and string.Equals would not.
            return !IsNullLiteral(binary.LeftOperand) && !IsNullLiteral(binary.RightOperand);
        }

        private static void Report(OperationAnalysisContext context, IBinaryOperation binary)
        {
            Location location = binary.Syntax.GetLocation();
            if (binary.Syntax is BinaryExpressionSyntax syntax)
            {
                location = syntax.OperatorToken.GetLocation();
            }

            string text = binary.OperatorKind == BinaryOperatorKind.Equals ? "==" : "!=";
            context.ReportDiagnostic(Diagnostic.Create(Rule, location, text));
        }

        private static bool IsString(IOperation operation)
        {
            ITypeSymbol? type = operation.Type;
            return type != null && type.SpecialType == SpecialType.System_String;
        }

        private static bool IsNullLiteral(IOperation operation)
        {
            if (operation is IConversionOperation conversion)
            {
                return IsNullLiteral(conversion.Operand);
            }

            return operation.ConstantValue.HasValue && operation.ConstantValue.Value == null;
        }

        private static bool IsInsideExpressionTree(IOperation operation)
        {
            IOperation? current = operation.Parent;
            while (current != null)
            {
                if (current is IAnonymousFunctionOperation anonymousFunction && IsExpressionTree(anonymousFunction))
                {
                    return true;
                }

                current = current.Parent;
            }

            return false;
        }

        private static bool IsExpressionTree(IAnonymousFunctionOperation anonymousFunction)
        {
            // The operation carries the semantic model of its own tree; no Compilation.GetSemanticModel call is
            // allowed inside an analyzer (RS1030).
            SemanticModel? model = anonymousFunction.SemanticModel;
            if (model == null)
            {
                return false;
            }

            ITypeSymbol? converted = model.GetTypeInfo(anonymousFunction.Syntax).ConvertedType;
            if (!(converted is INamedTypeSymbol named))
            {
                return false;
            }

            INamedTypeSymbol definition = named.OriginalDefinition;
            return definition.Name.Length == "Expression".Length
                && string.Equals(definition.Name, "Expression", StringComparison.Ordinal)
                && definition.ContainingNamespace != null
                && string.Equals(definition.ContainingNamespace.ToDisplayString(), "System.Linq.Expressions", StringComparison.Ordinal);
        }
    }
}
