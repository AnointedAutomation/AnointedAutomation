// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Extensions, src/nunit.analyzers/Helpers and src/nunit.analyzers/Operations, Copyright (c) NUnit Project, licensed under MIT. Modified by Anointed Automation: renamed to AA0301-AA0304, adapted to repository style.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// The NUnit attribute, syntax and diagnostic helpers shared by the ported suppressors.
    /// </summary>
    internal static class NUnitHelpers
    {
        private static readonly PropertyInfo? ArgumentsProperty =
            typeof(Diagnostic).GetProperty("Arguments", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static object[] Arguments(this Diagnostic diagnostic)
        {
            return (object[]?)ArgumentsProperty?.GetValue(diagnostic) ?? Array.Empty<object>();
        }

        internal static bool IsType(this ITypeSymbol? symbol, string fullMetadataName, Compilation compilation)
        {
            ITypeSymbol? typeSymbol = compilation.GetTypeByMetadataName(fullMetadataName);
            return SymbolEqualityComparer.Default.Equals(typeSymbol, symbol);
        }

        internal static IEnumerable<AttributeData> GetAllAttributes(this ITypeSymbol? symbol)
        {
            for (ITypeSymbol? current = symbol; current != null; current = current.BaseType)
            {
                foreach (AttributeData data in current.GetAttributes())
                {
                    yield return data;
                }
            }
        }

        internal static bool HasAttribute(this IMethodSymbol method, string attributeName)
        {
            for (IMethodSymbol? declaredMethod = method;
                declaredMethod != null;
                declaredMethod = declaredMethod.OverriddenMethod)
            {
                foreach (AttributeData attribute in declaredMethod.GetAttributes())
                {
                    if (attribute.AttributeClass != null
                        && string.Equals(attribute.AttributeClass.Name, attributeName, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        internal static bool IsTestFixtureAttribute(this AttributeData attribute, Compilation compilation)
        {
            return DerivesFromInterface(compilation, attribute, NUnitConstants.FullNameOfTypeIFixtureBuilder);
        }

        internal static bool IsTestMethodAttribute(this AttributeData attribute, Compilation compilation)
        {
            return DerivesFromInterface(compilation, attribute, NUnitConstants.FullNameOfTypeITestBuilder)
                || DerivesFromInterface(compilation, attribute, NUnitConstants.FullNameOfTypeISimpleTestBuilder);
        }

        internal static bool IsSetUpOrTearDownMethodAttribute(this AttributeData attribute, Compilation compilation)
        {
            ITypeSymbol? attributeType = attribute.AttributeClass;
            if (attributeType == null)
            {
                return false;
            }

            return attributeType.IsType(NUnitConstants.FullNameOfTypeOneTimeSetUpAttribute, compilation)
                || attributeType.IsType(NUnitConstants.FullNameOfTypeOneTimeTearDownAttribute, compilation)
                || attributeType.IsType(NUnitConstants.FullNameOfTypeSetUpAttribute, compilation)
                || attributeType.IsType(NUnitConstants.FullNameOfTypeTearDownAttribute, compilation);
        }

        internal static bool IsFixtureLifeCycleAttribute(this AttributeData attribute, Compilation compilation)
        {
            ITypeSymbol? attributeType = attribute.AttributeClass;
            if (attributeType == null)
            {
                return false;
            }

            return attributeType.IsType(NUnitConstants.FullNameOfFixtureLifeCycleAttribute, compilation);
        }

        internal static bool IsTestRelatedMethod(this IMethodSymbol method, Compilation compilation)
        {
            return method.HasTestRelatedAttributes(compilation)
                || (method.OverriddenMethod != null && method.OverriddenMethod.IsTestRelatedMethod(compilation));
        }

        internal static bool HasTestRelatedAttributes(this IMethodSymbol method, Compilation compilation)
        {
            return method.GetAttributes().Any(
                attribute => attribute.IsTestMethodAttribute(compilation) || attribute.IsSetUpOrTearDownMethodAttribute(compilation));
        }

        internal static bool IsTestFixture(this ITypeSymbol typeSymbol, Compilation compilation)
        {
            return typeSymbol.GetAllAttributes().Any(attribute => attribute.IsTestFixtureAttribute(compilation))
                || typeSymbol.GetMembers().OfType<IMethodSymbol>().Any(method => method.IsTestRelatedMethod(compilation));
        }

        internal static bool IsInstancePerTestCaseFixture(this ITypeSymbol typeSymbol, Compilation compilation)
        {
            AttributeData? fixtureLifeCycleAttribute = typeSymbol.GetAllAttributes()
                .FirstOrDefault(attribute => attribute.IsFixtureLifeCycleAttribute(compilation));

            fixtureLifeCycleAttribute ??= compilation.Assembly.GetAttributes()
                .FirstOrDefault(attribute => attribute.IsFixtureLifeCycleAttribute(compilation));

            return fixtureLifeCycleAttribute != null
                && fixtureLifeCycleAttribute.ConstructorArguments.Length == 1
                && fixtureLifeCycleAttribute.ConstructorArguments[0] is TypedConstant typeConstant
                && typeConstant.Kind == TypedConstantKind.Enum
                && typeConstant.Type.IsType(NUnitConstants.FullNameOfLifeCycle, compilation)
                && typeConstant.Value is int lifeCycle
                && lifeCycle == 1;
        }

        internal static void GetAdditionalSetUpTearDownMethods(
            this AnalyzerConfigOptions options,
            out ImmutableHashSet<string> additionalOneTimeSetUpMethods,
            out ImmutableHashSet<string> additionalOneTimeTearDownMethods,
            out ImmutableHashSet<string> additionalSetUpMethods,
            out ImmutableHashSet<string> additionalTearDownMethods)
        {
            additionalOneTimeSetUpMethods = ImmutableHashSet<string>.Empty;
            additionalOneTimeTearDownMethods = ImmutableHashSet<string>.Empty;
            additionalSetUpMethods = ImmutableHashSet<string>.Empty;
            additionalTearDownMethods = ImmutableHashSet<string>.Empty;

            if (options.TryGetValue(NUnitConstants.AdditionalOneTimeSetUpKey, out string? value))
            {
                additionalOneTimeSetUpMethods = additionalOneTimeSetUpMethods.Union(value.Split(
                    NUnitConstants.AdditionalMethodsSeparators,
                    StringSplitOptions.RemoveEmptyEntries));
            }

            if (options.TryGetValue(NUnitConstants.AdditionalOneTimeTearDownKey, out value))
            {
                additionalOneTimeTearDownMethods = additionalOneTimeTearDownMethods.Union(value.Split(
                    NUnitConstants.AdditionalMethodsSeparators,
                    StringSplitOptions.RemoveEmptyEntries));
            }

            if (options.TryGetValue(NUnitConstants.AdditionalSetUpKey, out value))
            {
                additionalSetUpMethods = additionalSetUpMethods.Union(value.Split(
                    NUnitConstants.AdditionalMethodsSeparators,
                    StringSplitOptions.RemoveEmptyEntries));
            }

            if (options.TryGetValue(NUnitConstants.AdditionalTearDownKey, out value))
            {
                additionalTearDownMethods = additionalTearDownMethods.Union(value.Split(
                    NUnitConstants.AdditionalMethodsSeparators,
                    StringSplitOptions.RemoveEmptyEntries));
            }
        }

        internal static bool IsInsideAssertMultiple(SyntaxNode node)
        {
            SyntaxNode currentNode = node;
            InvocationExpressionSyntax? possibleAssertMultipleInvocation;
            while ((possibleAssertMultipleInvocation = currentNode.Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault()) != null)
            {
                if (IsAssert(possibleAssertMultipleInvocation, NUnitConstants.NameOfMultiple, NUnitConstants.NameOfMultipleAsync))
                {
                    return true;
                }

                currentNode = possibleAssertMultipleInvocation;
            }

            currentNode = node;
            UsingStatementSyntax? usingStatement;
            while ((usingStatement = currentNode.Ancestors().OfType<UsingStatementSyntax>().FirstOrDefault()) != null)
            {
                if (usingStatement.Expression is InvocationExpressionSyntax usingInvocation
                    && IsAssert(usingInvocation, NUnitConstants.NameOfEnterMultipleScope))
                {
                    return true;
                }

                currentNode = usingStatement;
            }

            currentNode = node;
            ExpressionStatementSyntax? currentStatement = currentNode.Ancestors().OfType<ExpressionStatementSyntax>().FirstOrDefault();
            BlockSyntax? blockSyntax;
            while ((blockSyntax = currentNode.Ancestors().OfType<BlockSyntax>().FirstOrDefault()) != null)
            {
                foreach (StatementSyntax statement in blockSyntax.Statements)
                {
                    if (statement is LocalDeclarationStatementSyntax localDeclarationStatement)
                    {
                        foreach (VariableDeclaratorSyntax variable in localDeclarationStatement.Declaration.Variables)
                        {
                            if (variable.Initializer?.Value is InvocationExpressionSyntax initializer
                                && IsAssert(initializer, NUnitConstants.NameOfEnterMultipleScope))
                            {
                                if (localDeclarationStatement.UsingKeyword != default)
                                {
                                    return true;
                                }
                            }
                        }
                    }

                    if (statement == currentStatement)
                    {
                        break;
                    }
                }

                currentNode = blockSyntax;
            }

            return false;
        }

        internal static bool IsAssert(ExpressionSyntax? expression, params string[] requestedMembers)
        {
            return IsAssert(expression, out string member, out _)
                && requestedMembers.Contains(member, StringComparer.Ordinal);
        }

        internal static bool IsAssert(
            ExpressionSyntax? expression,
            out string member,
            out ArgumentListSyntax? argumentList)
        {
            return IsAssert(
                expression,
                name => string.Equals(name, NUnitConstants.NameOfAssert, StringComparison.Ordinal),
                out member,
                out argumentList);
        }

        internal static bool IsAssertClassicAssertOrAssume(
            ExpressionSyntax? expression,
            out string member,
            out ArgumentListSyntax? argumentList)
        {
            return IsAssert(
                expression,
                name => string.Equals(name, NUnitConstants.NameOfAssert, StringComparison.Ordinal)
                    || string.Equals(name, NUnitConstants.NameOfClassicAssert, StringComparison.Ordinal)
                    || string.Equals(name, NUnitConstants.NameOfAssume, StringComparison.Ordinal),
                out member,
                out argumentList);
        }

        private static bool IsAssert(
            ExpressionSyntax? expression,
            Func<string, bool> isNameOfAssert,
            out string member,
            out ArgumentListSyntax? argumentList)
        {
            if (expression is InvocationExpressionSyntax invocationExpression
                && invocationExpression.Expression is MemberAccessExpressionSyntax memberAccessExpression)
            {
                SimpleNameSyntax? className = GetClassName(memberAccessExpression);
                if (className != null && isNameOfAssert(className.Identifier.Text))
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

        private static bool DerivesFromInterface(Compilation compilation, AttributeData attributeData, string interfaceTypeFullName)
        {
            if (attributeData.AttributeClass == null)
            {
                return false;
            }

            INamedTypeSymbol? interfaceType = compilation.GetTypeByMetadataName(interfaceTypeFullName);
            if (interfaceType == null)
            {
                return false;
            }

            return attributeData.AttributeClass.AllInterfaces.Any(
                implemented => SymbolEqualityComparer.Default.Equals(implemented, interfaceType));
        }
    }
}
