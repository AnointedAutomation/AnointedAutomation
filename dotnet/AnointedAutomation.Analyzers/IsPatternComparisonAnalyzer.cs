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
        /// Gets the descriptor this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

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

        private static void Analyze(OperationAnalysisContext context, AnalyzerOptionsReader reader)
        {
            IIsPatternOperation isPattern = (IIsPatternOperation)context.Operation;
            IPatternOperation pattern = isPattern.Pattern;
            if (!IsConstantComparison(pattern))
            {
                return;
            }

            if (GeneratedCode.IsGenerated(isPattern.Syntax.SyntaxTree))
            {
                return;
            }

            if (IsNullComparison(pattern) && !reader.GetBool(isPattern.Syntax.SyntaxTree, ReportNullChecksKey, defaultValue: true))
            {
                return;
            }

            // 'x is null' is an is-pattern expression, while 'x is SomeConst' is parsed as the older is-expression
            // (the parser cannot tell a constant from a type name). Both report on the 'is' token.
            Location location;
            if (isPattern.Syntax is IsPatternExpressionSyntax patternSyntax)
            {
                location = patternSyntax.IsKeyword.GetLocation();
            }
            else if (isPattern.Syntax is BinaryExpressionSyntax binarySyntax)
            {
                location = binarySyntax.OperatorToken.GetLocation();
            }
            else
            {
                location = isPattern.Syntax.GetLocation();
            }

            string text = pattern is INegatedPatternOperation ? "!=" : "==";
            context.ReportDiagnostic(Diagnostic.Create(Rule, location, text));
        }

        private static bool IsConstantComparison(IPatternOperation pattern)
        {
            switch (pattern)
            {
                case IConstantPatternOperation _:
                    return true;
                case INegatedPatternOperation negated:
                    return IsConstantComparison(negated.Pattern);
                case IBinaryPatternOperation binary:
                    return IsConstantComparison(binary.LeftPattern) && IsConstantComparison(binary.RightPattern);
                case IRelationalPatternOperation _:
                    return true;
                default:
                    return false;
            }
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
