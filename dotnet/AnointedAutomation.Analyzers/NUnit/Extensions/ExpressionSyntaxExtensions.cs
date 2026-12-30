// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Extensions/ExpressionSyntaxExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.NUnit.Extensions
{
    internal static class ExpressionSyntaxExtensions
    {
        /// <summary>
        /// Returns argument expression by parameter name.
        /// </summary>
        public static ExpressionSyntax? GetArgumentExpression(
            this InvocationExpressionSyntax invocationSyntax,
            IMethodSymbol methodSymbol,
            string parameterName)
        {
            foreach (ArgumentSyntax argument in invocationSyntax.ArgumentList.Arguments)
            {
                if (argument.NameColon != null && string.Equals(argument.NameColon.Name.Identifier.Text, parameterName, StringComparison.Ordinal))
                {
                    return argument.Expression;
                }
            }

            IParameterSymbol? methodParameter = methodSymbol.Parameters.FirstOrDefault(p => string.Equals(p.Name, parameterName, StringComparison.Ordinal));

            if (methodParameter == null)
            {
                return null;
            }

            int parameterIndex = methodSymbol.Parameters.IndexOf(methodParameter);

            return invocationSyntax.ArgumentList.Arguments.ElementAtOrDefault(parameterIndex)?.Expression;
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
            return expression.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SuppressNullableWarningExpression);
        }
    }
}
