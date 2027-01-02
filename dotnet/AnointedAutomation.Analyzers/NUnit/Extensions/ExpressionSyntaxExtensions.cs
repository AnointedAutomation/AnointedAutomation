// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/Extensions/ExpressionSyntaxExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.NUnit
{
    internal static class ExpressionSyntaxExtensions
    {
        public static ExpressionSyntax? GetArgumentExpression(
            this InvocationExpressionSyntax invocationSyntax,
            IMethodSymbol methodSymbol,
            string parameterName)
        {
            foreach (ArgumentSyntax methodArgument in invocationSyntax.ArgumentList.Arguments)
            {
                NameColonSyntax? nameColon = methodArgument.NameColon;
                if (nameColon != null &&
                    string.Equals(nameColon.Name.Identifier.Text, parameterName, StringComparison.Ordinal))
                {
                    return methodArgument.Expression;
                }
            }

            IParameterSymbol? methodParameter = methodSymbol.Parameters.FirstOrDefault(p => string.Equals(p.Name, parameterName, StringComparison.Ordinal));

            if (methodParameter == null)
            {
                return null;
            }

            int parameterIndex = methodSymbol.Parameters.IndexOf(methodParameter);

            ArgumentSyntax? argumentSyntax = invocationSyntax.ArgumentList.Arguments.ElementAtOrDefault(parameterIndex);
            return argumentSyntax == null ? null : argumentSyntax.Expression;
        }

        public static string? GetName(this ExpressionSyntax expression)
        {
            switch (expression)
            {
                case MemberAccessExpressionSyntax memberAccess:
                    return memberAccess.Name.Identifier.Text;
                case InvocationExpressionSyntax invocation:
                    return GetName(invocation.Expression);
                case IdentifierNameSyntax identifierName:
                    return identifierName.Identifier.Text;
                default:
                    return null;
            }
        }

        public static bool IsSuppressNullableWarning(this ExpressionSyntax expression)
        {
            return expression.IsKind(SyntaxKind.SuppressNullableWarningExpression);
        }
    }
}
