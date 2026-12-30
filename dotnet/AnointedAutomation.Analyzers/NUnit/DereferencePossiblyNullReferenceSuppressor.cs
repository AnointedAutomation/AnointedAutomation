// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/DiagnosticSuppressors/DereferencePossiblyNullReferenceSuppressor.cs, Copyright (c) NUnit Project, licensed under MIT. Modified by Anointed Automation: renamed to AA0301, adapted to repository style.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// AA0301: suppress nullable compiler warnings after a NUnit null assertion on the same expression.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class DereferencePossiblyNullReferenceSuppressor : DiagnosticSuppressor
    {
        private const string Justification = "Expression was checked in an ClassicAssert.NotNull, ClassicAssert.IsNotNull or Assert.That call";

        private static readonly ImmutableDictionary<string, SuppressionDescriptor> SuppressionDescriptors =
            CreateSuppressionDescriptors(
                "CS8600",
                "CS8601",
                "CS8602",
                "CS8603",
                "CS8604",
                "CS8605",
                "CS8606",
                "CS8607",
                "CS8629",
                "CS8634",
                "CS8714");

        /// <summary>
        /// Gets the suppressions this suppressor can report.
        /// </summary>
        public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions
        {
            get { return ImmutableArray.CreateRange(SuppressionDescriptors.Values); }
        }

        /// <summary>
        /// Suppresses a matching nullable diagnostic when the expression was already checked by NUnit.
        /// </summary>
        /// <param name="context">The suppression context.</param>
        public override void ReportSuppressions(SuppressionAnalysisContext context)
        {
            foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
            {
                SyntaxTree? root = diagnostic.Location.SourceTree;
                if (root == null)
                {
                    continue;
                }

                SyntaxNode? node = root.GetRoot(context.CancellationToken)
                    .FindNode(diagnostic.Location.SourceSpan);

                if (node == null)
                {
                    continue;
                }

                bool shouldBeSuppressed;
                if (node is IdentifierNameSyntax
                    && (string.Equals(diagnostic.Id, "CS8634", StringComparison.Ordinal)
                        || string.Equals(diagnostic.Id, "CS8714", StringComparison.Ordinal))
                    && node.Parent is InvocationExpressionSyntax invocationExpression)
                {
                    object[] arguments = diagnostic.Arguments();
                    if (arguments.Length != 3)
                    {
                        continue;
                    }

                    SemanticModel semanticModel = context.GetSemanticModel(root);
                    IMethodSymbol? method = semanticModel.GetSymbolInfo(invocationExpression, context.CancellationToken)
                        .Symbol as IMethodSymbol;
                    if (method == null)
                    {
                        continue;
                    }

                    string typeName = arguments[1].ToString()!;
                    shouldBeSuppressed = ShouldBeSuppressed(method, typeName, invocationExpression);
                }
                else
                {
                    shouldBeSuppressed = ShouldBeSuppressed(node);
                }

                if (shouldBeSuppressed)
                {
                    context.ReportSuppression(Suppression.Create(SuppressionDescriptors[diagnostic.Id], diagnostic));
                }
            }
        }

        private static bool ShouldBeSuppressed(SyntaxNode node)
        {
            if (node is ArgumentSyntax argument)
            {
                node = argument.Expression;
            }

            string possibleNullReference = node.ToString();
            if (node is CastExpressionSyntax castExpression)
            {
                possibleNullReference = castExpression.Expression.ToString();
            }
            else if (node.IsKind(SyntaxKind.CoalesceExpression) && node is BinaryExpressionSyntax binaryExpression)
            {
                possibleNullReference = binaryExpression.Right.ToString();
            }
            else if (node is ConditionalExpressionSyntax conditionalExpression)
            {
                ExpressionSyntax? conditionalExpressionPath = DetermineConditionalExpressionPath(conditionalExpression);
                if (conditionalExpressionPath == null)
                {
                    return false;
                }

                possibleNullReference = conditionalExpressionPath.ToString();
            }

            for (SyntaxNode? currentNode = node; currentNode != null;)
            {
                StatementSyntax? statement = currentNode.AncestorsAndSelf().OfType<StatementSyntax>().FirstOrDefault();
                if (statement == null)
                {
                    break;
                }

                BlockSyntax? block = statement.Parent as BlockSyntax;

                if (!NUnitHelpers.IsInsideAssertMultiple(statement))
                {
                    if (IsKnownToBeNotNull(currentNode)
                        || (block != null && IsValidatedNotNullByPreviousStatementInSameBlock(possibleNullReference, block, statement) == true))
                    {
                        return true;
                    }
                }

                currentNode = statement.Parent;
            }

            return false;
        }

        private static bool ShouldBeSuppressed(IMethodSymbol method, string nonMatchedParameterType, InvocationExpressionSyntax invocationExpression)
        {
            SeparatedSyntaxList<ArgumentSyntax> actualArguments = invocationExpression.ArgumentList.Arguments;

            IMethodSymbol originalMethod = method.OriginalDefinition;
            for (int i = 0; i < originalMethod.Parameters.Length; i++)
            {
                IParameterSymbol parameterSymbol = originalMethod.Parameters[i];
                if (parameterSymbol.IsParams)
                {
                    if (parameterSymbol.Type is IArrayTypeSymbol arrayType
                        && arrayType.ElementType is ITypeParameterSymbol typeParameter
                        && string.Equals(typeParameter.Name, nonMatchedParameterType, StringComparison.Ordinal))
                    {
                        for (int j = i; j < actualArguments.Count; j++)
                        {
                            if (!ShouldBeSuppressed(actualArguments[j]))
                            {
                                return false;
                            }
                        }
                    }
                }
                else
                {
                    if (parameterSymbol.Type is ITypeParameterSymbol typeParameter
                        && string.Equals(typeParameter.Name, nonMatchedParameterType, StringComparison.Ordinal))
                    {
                        if (!ShouldBeSuppressed(invocationExpression.ArgumentList.Arguments[i]))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private static ExpressionSyntax? DetermineConditionalExpressionPath(ConditionalExpressionSyntax conditionalExpression)
        {
            string? testedAgainstNullExpression;
            bool isNot = false;

            if (conditionalExpression.Condition is IsPatternExpressionSyntax patternExpression
                && (patternExpression.Expression is IdentifierNameSyntax || patternExpression.Expression is MemberAccessExpressionSyntax))
            {
                testedAgainstNullExpression = patternExpression.Expression.ToString();
                PatternSyntax pattern = patternExpression.Pattern;
                if (pattern is UnaryPatternSyntax unaryPattern && unaryPattern.IsKind(SyntaxKind.NotPattern))
                {
                    isNot = true;
                    pattern = unaryPattern.Pattern;
                }

                if (pattern is not ConstantPatternSyntax constantPattern
                    || !constantPattern.Expression.IsKind(SyntaxKind.NullLiteralExpression))
                {
                    return null;
                }
            }
            else if (conditionalExpression.Condition is BinaryExpressionSyntax binaryExpression
                && (binaryExpression.IsKind(SyntaxKind.EqualsExpression) || binaryExpression.IsKind(SyntaxKind.NotEqualsExpression)))
            {
                isNot = binaryExpression.IsKind(SyntaxKind.NotEqualsExpression);

                if (binaryExpression.Right.IsKind(SyntaxKind.NullLiteralExpression)
                    && (binaryExpression.Left is IdentifierNameSyntax || binaryExpression.Left is MemberAccessExpressionSyntax))
                {
                    testedAgainstNullExpression = binaryExpression.Left.ToString();
                }
                else if (binaryExpression.Left.IsKind(SyntaxKind.NullLiteralExpression)
                    && (binaryExpression.Right is IdentifierNameSyntax || binaryExpression.Right is MemberAccessExpressionSyntax))
                {
                    testedAgainstNullExpression = binaryExpression.Right.ToString();
                }
                else
                {
                    return null;
                }
            }
            else
            {
                return null;
            }

            ExpressionSyntax notNullPath = isNot ? conditionalExpression.WhenTrue : conditionalExpression.WhenFalse;
            if (string.Equals(notNullPath.ToString(), testedAgainstNullExpression, StringComparison.Ordinal))
            {
                return isNot ? conditionalExpression.WhenFalse : conditionalExpression.WhenTrue;
            }

            return null;
        }

        private static bool? IsValidatedNotNullByPreviousStatementInSameBlock(string possibleNullReference, BlockSyntax block, StatementSyntax? statement)
        {
            SyntaxList<StatementSyntax> siblings = block.Statements;
            int nodeIndex;
            if (statement == null)
            {
                nodeIndex = siblings.Count;
            }
            else
            {
                for (nodeIndex = 0; nodeIndex < siblings.Count; nodeIndex++)
                {
                    if (siblings[nodeIndex] == statement)
                    {
                        break;
                    }
                }
            }

            while (--nodeIndex >= 0)
            {
                StatementSyntax previous = siblings[nodeIndex];
                bool? validationResult = IsValidatedNotNullByStatement(possibleNullReference, previous);
                if (validationResult != null)
                {
                    return validationResult.Value;
                }
            }

            return null;
        }

        private static bool? IsValidatedNotNullByStatement(string possibleNullReference, StatementSyntax statement)
        {
            switch (statement)
            {
                case ExpressionStatementSyntax expressionStatement:
                    if (expressionStatement.Expression is AssignmentExpressionSyntax assignmentExpression)
                    {
                        if (InvalidatedBy(assignmentExpression.Left.ToString(), possibleNullReference))
                        {
                            return IsKnownToBeNotNull(assignmentExpression.Right)
                                || ShouldBeSuppressed(assignmentExpression.Right);
                        }
                    }
                    else
                    {
                        if (IsValidatedNotNullByExpression(possibleNullReference, expressionStatement.Expression))
                        {
                            return true;
                        }
                    }

                    break;

                case LocalDeclarationStatementSyntax localDeclarationStatement:
                    VariableDeclarationSyntax declaration = localDeclarationStatement.Declaration;
                    foreach (VariableDeclaratorSyntax variable in declaration.Variables)
                    {
                        if (string.Equals(variable.Identifier.ToString(), possibleNullReference, StringComparison.Ordinal))
                        {
                            ExpressionSyntax? initializer = variable.Initializer?.Value;
                            return initializer != null
                                && (IsKnownToBeNotNull(initializer) || ShouldBeSuppressed(initializer));
                        }
                    }

                    break;

                case BlockSyntax block:
                    return IsValidatedNotNullByPreviousStatementInSameBlock(possibleNullReference, block, null);

                case UsingStatementSyntax usingStatement:
                    return IsValidatedNotNullByStatement(possibleNullReference, usingStatement.Statement);

                case LockStatementSyntax lockStatement:
                    return IsValidatedNotNullByStatement(possibleNullReference, lockStatement.Statement);

                case TryStatementSyntax tryStatement:
                    if (tryStatement.Finally != null)
                    {
                        return IsValidatedNotNullByStatement(possibleNullReference, tryStatement.Finally.Block);
                    }

                    return false;

                case IfStatementSyntax:
                case SwitchStatementSyntax:
                case WhileStatementSyntax:
                case DoStatementSyntax:
                case ForStatementSyntax:
                case ForEachStatementSyntax:
                case GotoStatementSyntax:
                    return false;

                default:
                    break;
            }

            return null;
        }

        private static bool IsValidatedNotNullByExpression(string possibleNullReference, ExpressionSyntax expression)
        {
            if (NUnitHelpers.IsAssertClassicAssertOrAssume(expression, out string member, out ArgumentListSyntax? argumentList))
            {
                string firstArgument = argumentList.Arguments.First().Expression.ToString();

                if (string.Equals(member, NUnitConstants.NameOfAssertThat, StringComparison.Ordinal))
                {
                    string? secondArgument = argumentList.Arguments.ElementAtOrDefault(1)?.Expression.ToString();

                    if (IsHasValue(firstArgument, possibleNullReference))
                    {
                        if (!string.Equals(secondArgument, "Is.False", StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                    else
                    {
                        if (!string.Equals(secondArgument, "Is.Null", StringComparison.Ordinal))
                        {
                            if (CoveredBy(firstArgument, possibleNullReference))
                            {
                                return true;
                            }
                        }
                    }
                }
                else if (string.Equals(member, NUnitConstants.NameOfAssertNotNull, StringComparison.Ordinal)
                    || string.Equals(member, NUnitConstants.NameOfAssertIsNotNull, StringComparison.Ordinal))
                {
                    if (CoveredBy(firstArgument, possibleNullReference))
                    {
                        return true;
                    }
                }
                else if (string.Equals(member, NUnitConstants.NameOfAssertIsTrue, StringComparison.Ordinal)
                    || string.Equals(member, NUnitConstants.NameOfAssertTrue, StringComparison.Ordinal))
                {
                    if (IsHasValue(firstArgument, possibleNullReference))
                    {
                        return true;
                    }
                }
                else if (string.Equals(member, NUnitConstants.NameOfMultiple, StringComparison.Ordinal)
                    || string.Equals(member, NUnitConstants.NameOfMultipleAsync, StringComparison.Ordinal))
                {
                    if (argumentList.Arguments.FirstOrDefault()?.Expression is AnonymousFunctionExpressionSyntax anonymousFunction)
                    {
                        if (anonymousFunction.Block != null)
                        {
                            if (IsValidatedNotNullByPreviousStatementInSameBlock(possibleNullReference, anonymousFunction.Block, null) == true)
                            {
                                return true;
                            }
                        }
                        else if (anonymousFunction.ExpressionBody != null)
                        {
                            if (IsValidatedNotNullByExpression(possibleNullReference, anonymousFunction.ExpressionBody))
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        private static bool IsKnownToBeNotNull(SyntaxNode? node)
        {
            return (node is ExpressionSyntax expression && IsKnownToBeNotNull(expression))
                || (node is ArgumentSyntax argument && IsKnownToBeNotNull(argument.Expression));
        }

        private static bool IsKnownToBeNotNull(ExpressionSyntax? expression)
        {
            if (expression is AwaitExpressionSyntax awaitExpression)
            {
                expression = awaitExpression.Expression;
            }

            return NUnitHelpers.IsAssert(
                expression,
                NUnitConstants.NameOfAssertThrows,
                NUnitConstants.NameOfAssertCatch,
                NUnitConstants.NameOfAssertThrowsAsync,
                NUnitConstants.NameOfAssertCatchAsync);
        }

        private static bool InvalidatedBy(string assignment, string possibleNullReference)
        {
            if (string.Equals(assignment, possibleNullReference, StringComparison.Ordinal))
            {
                return true;
            }

            return possibleNullReference.StartsWith(assignment, StringComparison.Ordinal)
                && possibleNullReference[assignment.Length] == '.';
        }

        private static bool CoveredBy(string assertedNotNull, string possibleNullReference)
        {
            int exclamation = assertedNotNull.IndexOf('!');
            if (exclamation >= 0)
            {
                assertedNotNull = assertedNotNull.Replace("!", string.Empty);
            }

            if (string.Equals(possibleNullReference, assertedNotNull, StringComparison.Ordinal))
            {
                return true;
            }

            int question = assertedNotNull.IndexOf('?');
            if (question >= 0)
            {
                do
                {
                    string prefix = assertedNotNull.Substring(0, question)
                        .Replace("?", string.Empty);

                    if (string.Equals(possibleNullReference, prefix, StringComparison.Ordinal))
                    {
                        return true;
                    }

                    question = assertedNotNull.IndexOf('?', question + 1);
                }
                while (question > 0);

                return string.Equals(
                    possibleNullReference,
                    assertedNotNull.Replace("?", string.Empty),
                    StringComparison.Ordinal);
            }

            return false;
        }

        private static bool IsHasValue(string argument, string possibleNullReference)
        {
            return string.Equals(argument, possibleNullReference + ".HasValue", StringComparison.Ordinal);
        }

        private static ImmutableDictionary<string, SuppressionDescriptor> CreateSuppressionDescriptors(params string[] suppressionDiagnosticsIds)
        {
            Dictionary<string, SuppressionDescriptor> builder = new Dictionary<string, SuppressionDescriptor>();
            foreach (string suppressionDiagnosticsId in suppressionDiagnosticsIds)
            {
                builder.Add(suppressionDiagnosticsId, CreateSuppressionDescriptor(suppressionDiagnosticsId));
            }

            return builder.ToImmutableDictionary();
        }

        private static SuppressionDescriptor CreateSuppressionDescriptor(string suppressedDiagnosticsId)
        {
            return new SuppressionDescriptor(
                id: DiagnosticIds.Rule301,
                suppressedDiagnosticId: suppressedDiagnosticsId,
                justification: Justification);
        }
    }
}
