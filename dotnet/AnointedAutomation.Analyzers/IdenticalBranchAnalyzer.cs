// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0024: report a branch whose statement duplicates an earlier branch in the same construct, including a copy
    /// that differs only in local variable or parameter names: an if/else if/else chain, a switch statement section, a
    /// switch expression arm or the two arms of a conditional. It replaces the SonarAnalyzer S1871 rule.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class IdenticalBranchAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// Whether literals of the same type are normalized to one placeholder. A whole word true or false; default false.
        /// </summary>
        public const string IgnoreLiteralsKey = "aa0024.ignore_literals";

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0024.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule24,
            title: "Identical branch",
            messageFormat: "This branch is identical to the branch on line {0}. Merge the conditions{1}.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "In an if/else if/else chain, a switch statement, a switch expression or a conditional expression, two branches are identical when their statements or expressions are equivalent after consistent alpha-renaming of local variables, parameters, lambda parameters and pattern variables (trivia ignored). Member, type and method names stay; literals are compared by default, and aa0024.ignore_literals normalizes literals of one type to one placeholder. The message adds ' (same logic, different variable names)' when renaming was needed. For switch sections, the trailing break; is excluded and at least one other statement must remain. The case labels (patterns and guards) are part of the comparison, so different pattern types do not match; constant labels of the same type still compare equal. Switch expression discard arms (_) never match. Every later branch is reported on its first token (the else keyword, the case label, the arm or the ?): merge the conditions. A chain whose every branch is a single throw or return of a literal is still reported. Generated code is skipped.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers the outermost if of each chain (an else-if is the statement of an ElseClause and is handled by its
        /// chain root), switch statements, switch expressions and conditional expressions.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeIfStatement(nodeContext, reader), SyntaxKind.IfStatement);
                startContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeSwitchStatement(nodeContext, reader), SyntaxKind.SwitchStatement);
                startContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeSwitchExpression(nodeContext, reader), SyntaxKind.SwitchExpression);
                startContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeConditionalExpression(nodeContext, reader), SyntaxKind.ConditionalExpression);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        private static void AnalyzeIfStatement(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            IfStatementSyntax ifStatement = (IfStatementSyntax)context.Node;
            if (GeneratedCode.IsGenerated(ifStatement.SyntaxTree))
            {
                return;
            }

            // Only the outermost if of a chain runs this action: an else-if is the statement of an ElseClause.
            if (ifStatement.Parent is ElseClauseSyntax && ((ElseClauseSyntax)ifStatement.Parent).Statement == ifStatement)
            {
                return;
            }

            bool ignoreLiterals = reader.GetBool(ifStatement.SyntaxTree, IgnoreLiteralsKey, defaultValue: false);
            List<(SyntaxToken introducer, CloneNormalizer.NormalizedBody body)> branches = new()
            {
                (ifStatement.IfKeyword, Normalize(ifStatement.Statement, context, ignoreLiterals))
            };

            IfStatementSyntax current = ifStatement;
            while (current.Else != null)
            {
                ElseClauseSyntax elseClause = current.Else;
                if (elseClause.Statement is IfStatementSyntax nextIf)
                {
                    branches.Add((elseClause.ElseKeyword, Normalize(nextIf.Statement, context, ignoreLiterals)));
                    current = nextIf;
                }
                else
                {
                    branches.Add((elseClause.ElseKeyword, Normalize(elseClause.Statement, context, ignoreLiterals)));
                    break;
                }
            }

            for (int i = 1; i < branches.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    if (BodiesMatch(branches[i].body, branches[j].body, out bool renamed))
                    {
                        Report(context, branches[i].introducer.GetLocation(), LineOf(branches[j].introducer.GetLocation()), renamed);
                        break;
                    }
                }
            }
        }

        private sealed class SwitchSectionBranch
        {
            public SwitchSectionBranch(
                SwitchSectionSyntax section,
                CloneNormalizer.NormalizedBody labels,
                CloneNormalizer.NormalizedBody body)
            {
                Section = section;
                Labels = labels;
                Body = body;
            }

            public SwitchSectionSyntax Section { get; }

            public CloneNormalizer.NormalizedBody Labels { get; }

            public CloneNormalizer.NormalizedBody Body { get; }
        }

        private sealed class SwitchExpressionBranch
        {
            public SwitchExpressionBranch(
                SwitchExpressionArmSyntax arm,
                CloneNormalizer.NormalizedBody pattern,
                CloneNormalizer.NormalizedBody body)
            {
                Arm = arm;
                Pattern = pattern;
                Body = body;
            }

            public SwitchExpressionArmSyntax Arm { get; }

            public CloneNormalizer.NormalizedBody Pattern { get; }

            public CloneNormalizer.NormalizedBody Body { get; }
        }

        private static void AnalyzeSwitchStatement(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            SwitchStatementSyntax switchStatement = (SwitchStatementSyntax)context.Node;
            if (GeneratedCode.IsGenerated(switchStatement.SyntaxTree))
            {
                return;
            }

            bool ignoreLiterals = reader.GetBool(switchStatement.SyntaxTree, IgnoreLiteralsKey, defaultValue: false);
            List<SwitchSectionBranch> branches = new List<SwitchSectionBranch>();
            foreach (SwitchSectionSyntax section in switchStatement.Sections)
            {
                int count = NonBreakStatementCount(section);
                if (count == 0)
                {
                    continue;
                }

                branches.Add(new SwitchSectionBranch(
                    section,
                    NormalizeLabels(section, context),
                    NormalizeStatements(section, count, context, ignoreLiterals)));
            }

            for (int i = 1; i < branches.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    if (!SameLabels(branches[i].Labels, branches[j].Labels))
                    {
                        continue;
                    }

                    if (BodiesMatch(branches[i].Body, branches[j].Body, out bool renamed))
                    {
                        Report(
                            context,
                            branches[i].Section.Labels[0].Keyword.GetLocation(),
                            LineOf(branches[j].Section.Labels[0].Keyword.GetLocation()),
                            renamed);
                        break;
                    }
                }
            }
        }

        private static CloneNormalizer.NormalizedBody NormalizeLabels(SwitchSectionSyntax section, SyntaxNodeAnalysisContext context)
        {
            List<SyntaxNode> labels = new List<SyntaxNode>(section.Labels.Count);
            foreach (SwitchLabelSyntax label in section.Labels)
            {
                labels.Add(label);
            }

            // Labels are compared with literals ignored so case 1 and case 2 still match, while pattern
            // types (int versus long) and guards stay part of the identity.
            return CloneNormalizer.Normalize(
                labels,
                context.SemanticModel,
                ignoreLiterals: true,
                fixedParameters: null,
                context.CancellationToken);
        }

        private static bool SameLabels(CloneNormalizer.NormalizedBody left, CloneNormalizer.NormalizedBody right)
        {
            return left.Comparison.Count == right.Comparison.Count
                && left.Comparison.SequenceEqual(right.Comparison, StringComparer.Ordinal);
        }

        private static void AnalyzeSwitchExpression(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            SwitchExpressionSyntax switchExpression = (SwitchExpressionSyntax)context.Node;
            if (GeneratedCode.IsGenerated(switchExpression.SyntaxTree))
            {
                return;
            }

            bool ignoreLiterals = reader.GetBool(switchExpression.SyntaxTree, IgnoreLiteralsKey, defaultValue: false);
            List<SwitchExpressionBranch> arms = new List<SwitchExpressionBranch>();
            foreach (SwitchExpressionArmSyntax arm in switchExpression.Arms)
            {
                if (arm.Pattern is DiscardPatternSyntax)
                {
                    continue;
                }

                arms.Add(new SwitchExpressionBranch(
                    arm,
                    NormalizePattern(arm.Pattern, context),
                    Normalize(arm.Expression, context, ignoreLiterals)));
            }

            for (int i = 1; i < arms.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    if (!SameLabels(arms[i].Pattern, arms[j].Pattern))
                    {
                        continue;
                    }

                    if (BodiesMatch(arms[i].Body, arms[j].Body, out bool renamed))
                    {
                        Report(context, arms[i].Arm.Pattern.GetLocation(), LineOf(arms[j].Arm.Pattern.GetLocation()), renamed);
                        break;
                    }
                }
            }
        }

        private static CloneNormalizer.NormalizedBody NormalizePattern(PatternSyntax pattern, SyntaxNodeAnalysisContext context)
        {
            // Pattern labels are compared with literals ignored so constant arms 1 and 2 still match,
            // while pattern types (int versus long) stay part of the identity.
            return CloneNormalizer.Normalize(
                pattern,
                context.SemanticModel,
                ignoreLiterals: true,
                fixedParameters: null,
                context.CancellationToken);
        }

        private static void AnalyzeConditionalExpression(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            ConditionalExpressionSyntax conditional = (ConditionalExpressionSyntax)context.Node;
            if (GeneratedCode.IsGenerated(conditional.SyntaxTree))
            {
                return;
            }

            bool ignoreLiterals = reader.GetBool(conditional.SyntaxTree, IgnoreLiteralsKey, defaultValue: false);
            CloneNormalizer.NormalizedBody whenTrue = Normalize(conditional.WhenTrue, context, ignoreLiterals);
            CloneNormalizer.NormalizedBody whenFalse = Normalize(conditional.WhenFalse, context, ignoreLiterals);
            if (BodiesMatch(whenTrue, whenFalse, out bool renamed))
            {
                Report(context, conditional.QuestionToken.GetLocation(), LineOf(conditional.WhenTrue.GetLocation()), renamed);
            }
        }

        private static int NonBreakStatementCount(SwitchSectionSyntax section)
        {
            int count = section.Statements.Count;
            if (count > 0 && section.Statements[count - 1] is BreakStatementSyntax)
            {
                count--;
            }

            return count;
        }

        private static CloneNormalizer.NormalizedBody Normalize(SyntaxNode node, SyntaxNodeAnalysisContext context, bool ignoreLiterals)
        {
            return CloneNormalizer.Normalize(node, context.SemanticModel, ignoreLiterals, fixedParameters: null, context.CancellationToken);
        }

        private static CloneNormalizer.NormalizedBody NormalizeStatements(
            SwitchSectionSyntax section,
            int count,
            SyntaxNodeAnalysisContext context,
            bool ignoreLiterals)
        {
            List<SyntaxNode> statements = new List<SyntaxNode>(count);
            for (int k = 0; k < count; k++)
            {
                statements.Add(section.Statements[k]);
            }

            return CloneNormalizer.Normalize(statements, context.SemanticModel, ignoreLiterals, fixedParameters: null, context.CancellationToken);
        }

        private static bool BodiesMatch(CloneNormalizer.NormalizedBody later, CloneNormalizer.NormalizedBody earlier, out bool renamed)
        {
            renamed = false;
            if (!later.Comparison.SequenceEqual(earlier.Comparison, StringComparer.Ordinal))
            {
                return false;
            }

            renamed = !later.Spelling.SequenceEqual(earlier.Spelling, StringComparer.Ordinal);
            return true;
        }

        private static void Report(SyntaxNodeAnalysisContext context, Location location, int earlierLine, bool renamed)
        {
            string suffix = renamed ? "." + CloneNormalizer.RenameSuffix : string.Empty;
            context.ReportDiagnostic(Diagnostic.Create(Rule, location, earlierLine, suffix));
        }

        private static int LineOf(Location location)
        {
            return location.GetLineSpan().StartLinePosition.Line + 1;
        }
    }
}
