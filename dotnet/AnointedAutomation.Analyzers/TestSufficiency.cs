// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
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

            if (IsEnforcedByProperty(options))
            {
                return true;
            }

            SyntaxTree? tree = compilation.SyntaxTrees.FirstOrDefault();
            if (tree == null)
            {
                return false;
            }

            return IsEnforcedByOption(options, tree);
        }

        private static bool IsEnforcedByProperty(AnalyzerOptions options)
        {
            if (!options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue(EnforcePropertyKey, out string? configured))
            {
                return false;
            }

            if (configured == null)
            {
                return false;
            }

            if (!bool.TryParse(configured, out bool enabled))
            {
                return false;
            }

            return enabled;
        }

        private static bool IsEnforcedByOption(AnalyzerOptions options, SyntaxTree tree)
        {
            if (!options.AnalyzerConfigOptionsProvider.GetOptions(tree).TryGetValue(EnforceOptionKey, out string? option))
            {
                return false;
            }

            if (option == null)
            {
                return false;
            }

            if (!bool.TryParse(option, out bool optionEnabled))
            {
                return false;
            }

            return optionEnabled;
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

            if (symbol.DeclaringSyntaxReferences.Any(reference => GeneratedCode.IsGenerated(reference.SyntaxTree)))
            {
                return true;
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
            return symbol.GetAttributes().Any(attribute =>
            {
                INamedTypeSymbol? attributeClass = attribute.AttributeClass;
                if (attributeClass == null)
                {
                    return false;
                }

                string? name = attributeClass.Name;
                return string.Equals(name, "GeneratedCodeAttribute", StringComparison.Ordinal)
                    || string.Equals(name, "GeneratedCode", StringComparison.Ordinal);
            });
        }

        private static bool IsAutoProperty(IPropertySymbol property)
        {
            PropertyDeclarationSyntax? propertyDeclaration = property.DeclaringSyntaxReferences
                .Select(reference => reference.GetSyntax())
                .OfType<PropertyDeclarationSyntax>()
                .FirstOrDefault();

            if (propertyDeclaration == null)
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

            return accessors.Accessors.All(accessor => accessor.Body == null && accessor.ExpressionBody == null);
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

            SyntaxNode? node = method.DeclaringSyntaxReferences
                .Select(reference => reference.GetSyntax())
                .FirstOrDefault(candidate => candidate is MethodDeclarationSyntax || candidate is ConstructorDeclarationSyntax);

            if (node is MethodDeclarationSyntax methodDeclaration)
            {
                return IsLogicBearingMethodDeclaration(methodDeclaration);
            }

            if (node is ConstructorDeclarationSyntax constructorDeclaration)
            {
                return IsLogicBearingConstructorDeclaration(constructorDeclaration);
            }

            return false;
        }

        private static bool IsLogicBearingMethodDeclaration(MethodDeclarationSyntax methodDeclaration)
        {
            if (methodDeclaration.ExpressionBody != null)
            {
                return !IsTrivialExpression(methodDeclaration.ExpressionBody.Expression);
            }

            return methodDeclaration.Body != null && HasLogic(methodDeclaration.Body);
        }

        private static bool IsLogicBearingConstructorDeclaration(ConstructorDeclarationSyntax constructorDeclaration)
        {
            if (constructorDeclaration.ExpressionBody != null)
            {
                return !IsTrivialExpression(constructorDeclaration.ExpressionBody.Expression);
            }

            return constructorDeclaration.Body != null && HasLogic(constructorDeclaration.Body);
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

            return property.DeclaringSyntaxReferences.Any(reference =>
            {
                SyntaxNode node = reference.GetSyntax();
                if (!(node is PropertyDeclarationSyntax propertyDeclaration))
                {
                    return false;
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

                return accessors.Accessors.Any(accessor =>
                    accessor.Body != null && HasLogic(accessor.Body)
                    || accessor.ExpressionBody != null && !IsTrivialExpression(accessor.ExpressionBody.Expression));
            });
        }

        private static bool IsPlainData(INamedTypeSymbol symbol)
        {
            if (HasNonPlainDataMember(symbol))
            {
                return false;
            }

            return HasPlainDataMember(symbol);
        }

        private static bool HasNonPlainDataMember(INamedTypeSymbol symbol)
        {
            foreach (ISymbol member in symbol.GetMembers())
            {
                if (member.IsImplicitlyDeclared)
                {
                    continue;
                }

                if (member is IFieldSymbol field && !field.IsConst)
                {
                    return true;
                }

                if (member is IPropertySymbol property && !IsAutoProperty(property))
                {
                    return true;
                }

                if (member is IMethodSymbol method && !IsPlainDataMethod(method))
                {
                    return true;
                }

                if (member is IEventSymbol)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasPlainDataMember(INamedTypeSymbol symbol)
        {
            foreach (ISymbol member in symbol.GetMembers())
            {
                if (member.IsImplicitlyDeclared)
                {
                    continue;
                }

                if (member is IFieldSymbol field && field.IsConst)
                {
                    return true;
                }

                if (member is IPropertySymbol)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsPlainDataMethod(IMethodSymbol method)
        {
            if (method.MethodKind == MethodKind.PropertyGet || method.MethodKind == MethodKind.PropertySet
                || method.MethodKind == MethodKind.Constructor)
            {
                if (method.MethodKind == MethodKind.Constructor && IsLogicBearingMethod(method))
                {
                    return false;
                }

                return true;
            }

            if (method.MethodKind == MethodKind.Ordinary)
            {
                return false;
            }

            return true;
        }

        private static bool IsRecord(INamedTypeSymbol symbol)
        {
            return symbol.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax() is RecordDeclarationSyntax);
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
            if (HasNonReturnThrowStatement(body))
            {
                return true;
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

        private static bool HasNonReturnThrowStatement(BlockSyntax body)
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
            }

            return false;
        }
    }
}
