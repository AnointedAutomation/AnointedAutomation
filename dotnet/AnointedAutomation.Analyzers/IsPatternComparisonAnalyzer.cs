// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0003: report <c>is</c> and <c>is not</c> used as a comparison against a constant. A type test has no
    /// <c>==</c> form and keeps its <c>is</c>; a comparison writes <c>==</c> or <c>!=</c>.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class IsPatternComparisonAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// Whether null checks are reported too. Default <c>true</c>; set it to false in a repository that keeps
        /// <c>is null</c>.
        /// </summary>
        public const string ReportNullChecksKey = "aa0003.report_null_checks";

        private const string CombinedReplacement = "==/!= comparisons";

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0003.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule3,
            title: "Use == or != instead of an 'is' constant comparison",
            messageFormat: "Use '{0}' instead of an 'is' comparison",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A constant 'is' pattern is a comparison written with the wrong operator. Type tests, declaration patterns and property patterns have no '==' form and are not reported.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers the pattern operations.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterOperationAction(
                    operationContext => Analyze(operationContext, reader),
                    OperationKind.IsPattern);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        /// <summary>
        /// Decides whether a pattern compares against a constant: a constant pattern, a relational pattern, a
        /// negation of one, or an <c>and</c> / <c>or</c> combination whose every leaf is one. A type test, a
        /// declaration pattern and a property pattern are not constant-like.
        /// </summary>
        /// <param name="pattern">The pattern to inspect.</param>
        /// <returns>True when the pattern has an <c>==</c> / <c>!=</c> form.</returns>
        internal static bool IsConstantLike(IPatternOperation pattern)
        {
            switch (pattern)
            {
                case IConstantPatternOperation _:
                case IRelationalPatternOperation _:
                    return true;
                case INegatedPatternOperation negated:
                    return IsConstantLike(negated.Pattern);
                case IBinaryPatternOperation binary:
                    return IsConstantLike(binary.LeftPattern) && IsConstantLike(binary.RightPattern);
                default:
                    return false;
            }
        }

        private static void Analyze(OperationAnalysisContext context, AnalyzerOptionsReader reader)
        {
            IIsPatternOperation isPattern = (IIsPatternOperation)context.Operation;
            SyntaxTree tree = isPattern.Syntax.SyntaxTree;
            if (GeneratedCode.IsGenerated(tree))
            {
                return;
            }

            IPatternOperation pattern = isPattern.Pattern;
            if (!IsConstantLike(pattern))
            {
                return;
            }

            if (IsNullComparison(pattern)
                && !reader.GetBool(tree, ReportNullChecksKey, defaultValue: true))
            {
                return;
            }

            context.ReportDiagnostic(
                Diagnostic.Create(Rule, IsKeywordLocation(isPattern), DescribeReplacement(isPattern)));
        }

        private static Location IsKeywordLocation(IIsPatternOperation isPattern)
        {
            // 'x is null' is an is-pattern expression, while 'x is SomeConst' is parsed as the older is-expression
            // (the parser cannot tell a constant from a type name). Both report on the 'is' token.
            if (isPattern.Syntax is IsPatternExpressionSyntax patternSyntax)
            {
                return patternSyntax.IsKeyword.GetLocation();
            }

            if (isPattern.Syntax is BinaryExpressionSyntax binarySyntax)
            {
                return binarySyntax.OperatorToken.GetLocation();
            }

            return isPattern.Syntax.GetLocation();
        }

        private static string DescribeReplacement(IIsPatternOperation isPattern)
        {
            // The suggestion is the whole comparison when there is one to write; a combined or relational pattern
            // has no single == or != form, so the message names both operators instead.
            switch (isPattern.Pattern)
            {
                case IConstantPatternOperation constant:
                    return Text(isPattern.Value) + " == " + Text(constant.Value);
                case INegatedPatternOperation negated when negated.Pattern is IConstantPatternOperation negatedConstant:
                    return Text(isPattern.Value) + " != " + Text(negatedConstant.Value);
                default:
                    return CombinedReplacement;
            }
        }

        private static string Text(IOperation operation)
        {
            return operation.Syntax.WithoutTrivia().ToString();
        }

        private static bool IsNullComparison(IPatternOperation pattern)
        {
            switch (pattern)
            {
                case IConstantPatternOperation constant:
                    return constant.Value.ConstantValue.HasValue && constant.Value.ConstantValue.Value == null;
                case INegatedPatternOperation negated:
                    return IsNullComparison(negated.Pattern);
                case IBinaryPatternOperation binary:
                    return IsNullComparison(binary.LeftPattern) || IsNullComparison(binary.RightPattern);
                default:
                    return false;
            }
        }
    }
}
