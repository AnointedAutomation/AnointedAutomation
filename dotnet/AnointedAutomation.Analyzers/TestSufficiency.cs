// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// Shared exemption rules for the test-sufficiency gates. A type that is exempt is not required to have a paired
    /// test type or foundation-tagged tests. Generated code, records and plain data types (only auto-properties, no
    /// logic-bearing members) are exempt.
    /// </summary>
    public static class TestSufficiency
    {
        /// <summary>The build property that enables test-sufficiency analyzers for a project.</summary>
        public const string EnforcePropertyKey = "build_property.EnforceTestSufficiency";

        /// <summary>The .editorconfig/globalconfig option that enables test-sufficiency analyzers.</summary>
        public const string EnforceOptionKey = "anointed_automation.test_sufficiency";

        /// <summary>
        /// Decides whether test-sufficiency rules are enabled for the compilation.
        /// </summary>
        /// <param name="options">The analyzer options.</param>
        /// <param name="compilation">The compilation.</param>
        /// <returns>True when the enforcement property or option is set to true.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static bool IsEnforced(AnalyzerOptions options, Compilation compilation)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (compilation == null)
            {
                throw new ArgumentNullException(nameof(compilation));
            }

            if (options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(EnforcePropertyKey, out string? configured)
                && configured != null
                && bool.TryParse(configured, out bool enabled)
                && enabled)
            {
                return true;
            }

            SyntaxTree? tree = compilation.SyntaxTrees.FirstOrDefault();
            if (tree == null)
            {
                return false;
            }

            return options.AnalyzerConfigOptionsProvider.GetOptions(tree).TryGetValue(EnforceOptionKey, out string? option)
                && option != null
                && bool.TryParse(option, out bool optionEnabled)
                && optionEnabled;
        }

        /// <summary>
        /// Decides whether a named type is exempt from test-presence requirements.
        /// </summary>
        /// <param name="symbol">The type symbol.</param>
        /// <returns>True when the type is generated, a record, or plain data with no logic.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="symbol"/> is null.</exception>
        public static bool IsExempt(INamedTypeSymbol symbol)
        {
            if (symbol == null)
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            if (symbol.TypeKind == TypeKind.Delegate || symbol.TypeKind == TypeKind.Enum)
            {
                return true;
            }

            if (symbol.IsImplicitlyDeclared)
            {
                return true;
            }

            if (IsRecord(symbol))
            {
                return true;
            }

            if (HasGeneratedCodeAttribute(symbol))
            {
                return true;
            }

            foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
            {
                if (GeneratedCode.IsGenerated(reference.SyntaxTree))
                {
                    return true;
                }
            }

            if (symbol.DeclaringSyntaxReferences.Length == 0)
            {
                return true;
            }

            return IsPlainData(symbol);
        }

        /// <summary>
        /// Decides whether a member is logic-bearing and should be considered for test presence.
        /// </summary>
        /// <param name="symbol">The member symbol.</param>
        /// <returns>True when the member has logic worth requiring a test for.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="symbol"/> is null.</exception>
        public static bool IsLogicBearingMember(ISymbol symbol)
        {
            if (symbol == null)
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            if (symbol.IsImplicitlyDeclared || symbol.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }

            switch (symbol)
            {
                case IMethodSymbol method:
                    return IsLogicBearingMethod(method);
                case IPropertySymbol property:
                    return IsLogicBearingProperty(property);
                default:
                    return false;
            }
        }

        private static bool HasGeneratedCodeAttribute(INamedTypeSymbol symbol)
        {
            foreach (AttributeData attribute in symbol.GetAttributes())
            {
                string? name = attribute.AttributeClass?.Name;
                if (string.Equals(name, "GeneratedCodeAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "GeneratedCode", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAutoProperty(IPropertySymbol property)
        {
            foreach (SyntaxReference reference in property.DeclaringSyntaxReferences)
            {
                SyntaxNode node = reference.GetSyntax();
                if (!(node is PropertyDeclarationSyntax propertyDeclaration))
                {
                    return false;
                }

                if (propertyDeclaration.ExpressionBody != null)
                {
                    return false;
                }

                AccessorListSyntax? accessors = propertyDeclaration.AccessorList;
                if (accessors == null)
                {
                    return false;
                }

                foreach (AccessorDeclarationSyntax accessor in accessors.Accessors)
                {
                    if (accessor.Body != null || accessor.ExpressionBody != null)
                    {
                        return false;
                    }
                }

                return true;
            }

            return false;
        }

        private static bool IsLogicBearingMethod(IMethodSymbol method)
        {
            if (method.MethodKind != MethodKind.Ordinary && method.MethodKind != MethodKind.Constructor)
            {
                return false;
            }

            if (method.IsAbstract || method.IsExtern)
            {
                return false;
            }

            foreach (SyntaxReference reference in method.DeclaringSyntaxReferences)
            {
                SyntaxNode node = reference.GetSyntax();
                if (node is MethodDeclarationSyntax methodDeclaration)
                {
                    if (methodDeclaration.ExpressionBody != null)
                    {
                        return !IsTrivialExpression(methodDeclaration.ExpressionBody.Expression);
                    }

                    return methodDeclaration.Body != null && HasLogic(methodDeclaration.Body);
                }

                if (node is ConstructorDeclarationSyntax constructorDeclaration)
                {
                    if (constructorDeclaration.ExpressionBody != null)
                    {
                        return !IsTrivialExpression(constructorDeclaration.ExpressionBody.Expression);
                    }

                    return constructorDeclaration.Body != null && HasLogic(constructorDeclaration.Body);
                }
            }

            return false;
        }

        private static bool IsLogicBearingProperty(IPropertySymbol property)
        {
            if (property.IsAbstract || property.IsExtern)
            {
                return false;
            }

            if (IsAutoProperty(property))
            {
                return false;
            }

            foreach (SyntaxReference reference in property.DeclaringSyntaxReferences)
            {
                SyntaxNode node = reference.GetSyntax();
                if (!(node is PropertyDeclarationSyntax propertyDeclaration))
                {
                    continue;
                }

                if (propertyDeclaration.ExpressionBody != null)
                {
                    return !IsTrivialExpression(propertyDeclaration.ExpressionBody.Expression);
                }

                AccessorListSyntax? accessors = propertyDeclaration.AccessorList;
                if (accessors == null)
                {
                    return false;
                }

                foreach (AccessorDeclarationSyntax accessor in accessors.Accessors)
                {
                    if (accessor.Body != null && HasLogic(accessor.Body))
                    {
                        return true;
                    }

                    if (accessor.ExpressionBody != null && !IsTrivialExpression(accessor.ExpressionBody.Expression))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsPlainData(INamedTypeSymbol symbol)
        {
            bool hasMember = false;
            foreach (ISymbol member in symbol.GetMembers())
            {
                if (member.IsImplicitlyDeclared)
                {
                    continue;
                }

                if (member is IFieldSymbol field)
                {
                    if (field.IsConst)
                    {
                        hasMember = true;
                        continue;
                    }

                    return false;
                }

                if (member is IPropertySymbol property)
                {
                    hasMember = true;
                    if (!IsAutoProperty(property))
                    {
                        return false;
                    }

                    continue;
                }

                if (member is IMethodSymbol method)
                {
                    if (method.MethodKind == MethodKind.PropertyGet || method.MethodKind == MethodKind.PropertySet
                        || method.MethodKind == MethodKind.Constructor)
                    {
                        if (method.MethodKind == MethodKind.Constructor && IsLogicBearingMethod(method))
                        {
                            return false;
                        }

                        continue;
                    }

                    if (method.MethodKind == MethodKind.Ordinary)
                    {
                        return false;
                    }

                    continue;
                }

                if (member is INamedTypeSymbol)
                {
                    continue;
                }

                if (member is IEventSymbol)
                {
                    return false;
                }
            }

            return hasMember;
        }

        private static bool IsRecord(INamedTypeSymbol symbol)
        {
            foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax() is RecordDeclarationSyntax)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsTrivialExpression(ExpressionSyntax expression)
        {
            switch (expression)
            {
                case LiteralExpressionSyntax _:
                case IdentifierNameSyntax _:
                    return true;
                case MemberAccessExpressionSyntax memberAccess:
                    return memberAccess.Expression is ThisExpressionSyntax || memberAccess.Expression is IdentifierNameSyntax;
                default:
                    return false;
            }
        }

        private static bool HasLogic(BlockSyntax body)
        {
            foreach (StatementSyntax statement in body.Statements)
            {
                if (statement is LocalFunctionStatementSyntax)
                {
                    return true;
                }

                if (!(statement is ReturnStatementSyntax) && !(statement is ThrowStatementSyntax))
                {
                    return true;
                }

                // return/throw only is still logic when there is branching potential? keep conservative: one simple return of literal/identifier is not logic.
            }

            if (body.Statements.Count == 0)
            {
                return false;
            }

            if (body.Statements.Count == 1)
            {
                StatementSyntax only = body.Statements[0];
                if (only is ReturnStatementSyntax returnStatement)
                {
                    return returnStatement.Expression != null && !IsTrivialExpression(returnStatement.Expression);
                }

                if (only is ThrowStatementSyntax)
                {
                    return false;
                }

                if (only is ExpressionStatementSyntax expressionStatement)
                {
                    return !IsTrivialExpression(expressionStatement.Expression);
                }
            }

            return body.Statements.Count > 1;
        }
    }
}
