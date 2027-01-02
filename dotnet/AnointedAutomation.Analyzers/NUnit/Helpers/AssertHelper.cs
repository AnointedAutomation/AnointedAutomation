// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Helpers/AssertHelper.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using AnointedAutomation.Analyzers.NUnit.Constants;
using AnointedAutomation.Analyzers.NUnit.Extensions;
using AnointedAutomation.Analyzers.NUnit.Operations;

namespace AnointedAutomation.Analyzers.NUnit.Helpers
{
    internal static class AssertHelper
    {
        public static bool TryGetActualAndConstraintOperations(
            IInvocationOperation assertOperation,
            [NotNullWhen(true)] out IOperation? actualOperation,
            [NotNullWhen(true)] out ConstraintExpression? constraintExpression)
        {
            if (string.Equals(assertOperation.TargetMethod.Name, NUnitFrameworkConstants.NameOfAssertThat, StringComparison.Ordinal)
                && assertOperation.Arguments.Length >= 1)
            {
                actualOperation = assertOperation.Arguments[0].Value;

                constraintExpression =
                    assertOperation.Arguments.Length == 1 ||
                    string.Equals(assertOperation.TargetMethod.Parameters[0].Name, NUnitFrameworkConstants.NameOfConditionParameter, StringComparison.Ordinal)
                    ? new ConstraintExpression(null)
                    : new ConstraintExpression(assertOperation.Arguments[1].Value);
                return true;
            }
            else
            {
                actualOperation = null;
                constraintExpression = null;

                return false;
            }
        }

        public static ITypeSymbol UnwrapActualType(ITypeSymbol actualType)
        {
            if (actualType is INamedTypeSymbol namedType)
            {
                string fullTypeName = namedType.GetFullMetadataName();
                if (string.Equals(fullTypeName, NUnitPreV5FrameworkConstants.FullNameOfActualValueDelegate, StringComparison.Ordinal)
                    || string.Equals(fullTypeName, "System.Func`1", StringComparison.Ordinal))
                {
                    ITypeSymbol returnType = namedType.DelegateInvokeMethod!.ReturnType;

                    if (returnType.IsAwaitable(out ITypeSymbol? awaitReturnType) && awaitReturnType != null)
                    {
                        returnType = awaitReturnType;
                    }

                    return returnType.SpecialType == SpecialType.System_Void ? actualType : returnType;
                }
            }

            return actualType;
        }

        public static ITypeSymbol? GetUnwrappedActualType(IOperation actualOperation)
        {
            ITypeSymbol? actualType = actualOperation.Type;

            if (actualType == null || actualType.Kind == SymbolKind.ErrorType)
            {
                return null;
            }

            return UnwrapActualType(actualType);
        }

        public static bool IsLiteralOperation(IOperation operation)
        {
            if (operation is ILiteralOperation)
            {
                return true;
            }

            if (operation is IUnaryOperation unary)
            {
                return IsLiteralOperation(unary.Operand);
            }

            if (operation is IBinaryOperation binary)
            {
                return IsLiteralOperation(binary.LeftOperand) && IsLiteralOperation(binary.RightOperand);
            }

            return false;
        }

        public static bool IsInsideAssertMultiple(SyntaxNode node)
        {
            if (IsInsideAssertMultipleInvocation(node))
            {
                return true;
            }

            if (IsInsideUsingStatementWithEnterMultipleScope(node))
            {
                return true;
            }

            return IsInsideBlockWithLocalDeclarationEnterMultipleScope(node);
        }

        private static bool IsInsideAssertMultipleInvocation(SyntaxNode node)
        {
            SyntaxNode currentNode = node;
            InvocationExpressionSyntax? possibleAssertMultipleInvocation;
            while ((possibleAssertMultipleInvocation = FindFirstAncestorOfType<InvocationExpressionSyntax>(currentNode)) != null)
            {
                if (IsAssert(possibleAssertMultipleInvocation, NUnitFrameworkConstants.NameOfMultiple, NUnitV4FrameworkConstants.NameOfMultipleAsync))
                {
                    return true;
                }

                currentNode = possibleAssertMultipleInvocation;
            }

            return false;
        }

        private static bool IsInsideUsingStatementWithEnterMultipleScope(SyntaxNode node)
        {
            SyntaxNode currentNode = node;
            UsingStatementSyntax? usingStatement;
            while ((usingStatement = FindFirstAncestorOfType<UsingStatementSyntax>(currentNode)) != null)
            {
                if (usingStatement.Expression is InvocationExpressionSyntax usingInvocation &&
                    IsAssert(usingInvocation, NUnitV4FrameworkConstants.NameOfEnterMultipleScope))
                {
                    return true;
                }

                currentNode = usingStatement;
            }

            return false;
        }

        private static bool IsInsideBlockWithLocalDeclarationEnterMultipleScope(SyntaxNode node)
        {
            SyntaxNode currentNode = node;
            ExpressionStatementSyntax? currentStatement = currentNode.Ancestors().OfType<ExpressionStatementSyntax>().FirstOrDefault();
            BlockSyntax? blockSyntax;
            while ((blockSyntax = FindFirstAncestorOfType<BlockSyntax>(currentNode)) != null)
            {
                if (ContainsEnterMultipleScopeLocalDeclaration(blockSyntax, currentStatement))
                {
                    return true;
                }

                currentNode = blockSyntax;
            }

            return false;
        }

        private static bool ContainsEnterMultipleScopeLocalDeclaration(BlockSyntax blockSyntax, ExpressionStatementSyntax? currentStatement)
        {
            return blockSyntax.Statements
                .TakeWhile(statement => !ReferenceEquals(statement, currentStatement))
                .OfType<LocalDeclarationStatementSyntax>()
                .Any(IsEnterMultipleScopeLocalDeclaration);
        }

        private static bool IsEnterMultipleScopeLocalDeclaration(LocalDeclarationStatementSyntax localDeclarationStatement)
        {
            if (!localDeclarationStatement.UsingKeyword.IsKind(SyntaxKind.UsingKeyword))
            {
                return false;
            }

            return localDeclarationStatement.Declaration.Variables
                .Any(IsEnterMultipleScopeInitializer);
        }

        private static bool IsEnterMultipleScopeInitializer(VariableDeclaratorSyntax variable)
        {
            EqualsValueClauseSyntax? initializer = variable.Initializer;
            return initializer != null
                && initializer.Value is InvocationExpressionSyntax invocation
                && IsAssert(invocation, NUnitV4FrameworkConstants.NameOfEnterMultipleScope);
        }

        private static T? FindFirstAncestorOfType<T>(SyntaxNode node) where T : SyntaxNode
        {
            return node.Ancestors().OfType<T>().FirstOrDefault();
        }

        public static bool IsAssert(ExpressionSyntax? expression, params string[] requestedMembers)
        {
            return IsAssert(expression, out string member, out _) && requestedMembers.Contains(member);
        }

        public static bool IsAssert(ExpressionSyntax? expression,
                                    out string member,
                                    [NotNullWhen(true)] out ArgumentListSyntax? argumentList)
        {
            return IsAssert(expression, x => IsNameOfAssert(x, NUnitFrameworkConstants.NameOfAssert), out member, out argumentList);
        }

        public static bool IsAssertClassicAssertOrAssume(ExpressionSyntax? expression,
                                           out string member,
                                           [NotNullWhen(true)] out ArgumentListSyntax? argumentList)
        {
            return IsAssert(expression,
                            x => IsNameOfAssert(x, NUnitFrameworkConstants.NameOfAssert)
                                || IsNameOfAssert(x, NUnitLegacyFrameworkConstants.NameOfClassicAssert)
                                || IsNameOfAssert(x, NUnitFrameworkConstants.NameOfAssume),
                            out member, out argumentList);
        }

        private static bool IsNameOfAssert(string name, string requestedName)
        {
            return string.Equals(name, requestedName, StringComparison.Ordinal);
        }

        private static bool IsAssert(ExpressionSyntax? expression,
                                     Func<string, bool> isNameOfAssert,
                                     out string member,
                                     [NotNullWhen(true)] out ArgumentListSyntax? argumentList)
        {
            if (expression is InvocationExpressionSyntax invocationExpression &&
                invocationExpression.Expression is MemberAccessExpressionSyntax memberAccessExpression)
            {
                SimpleNameSyntax? className = GetClassName(memberAccessExpression);

                if (className != null &&
                    isNameOfAssert(className.Identifier.Text))
                {
                    member = memberAccessExpression.Name.Identifier.Text;
                    argumentList = invocationExpression.ArgumentList;
                    return true;
                }
            }

            member = string.Empty;
            argumentList = null;
            return false;
        }

        private static SimpleNameSyntax? GetClassName(MemberAccessExpressionSyntax memberAccessExpression)
        {
            if (memberAccessExpression.Expression is MemberAccessExpressionSyntax nestedMemberAccessExpression)
            {
                return nestedMemberAccessExpression.Name;
            }

            if (memberAccessExpression.Expression is IdentifierNameSyntax identifierName)
            {
                return identifierName;
            }

            return null;
        }
    }
}
