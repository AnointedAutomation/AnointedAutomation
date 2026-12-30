// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/Extensions/IMethodSymbolExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.NUnit
{
    internal static class IMethodSymbolExtensions
    {
        internal static (uint requiredParameters, uint optionalParameters, uint paramsCount) GetParameterCounts(
            this IMethodSymbol @this,
            bool hasCancelAfterAttribute,
            INamedTypeSymbol? cancellationTokenType)
        {
            ImmutableArray<IParameterSymbol> parameters = @this.Parameters;

            uint requiredParameters = 0;
            uint optionalParameters = 0;
            uint paramsParameters = 0;

            foreach (IParameterSymbol parameter in parameters)
            {
                if (parameter.IsOptional)
                {
                    optionalParameters++;
                }
                else if (parameter.IsParams)
                {
                    paramsParameters++;
                }
                else
                {
                    requiredParameters++;
                }
            }

            bool hasCancellationToken = parameters.Length > 0 &&
                                       SymbolEqualityComparer.Default.Equals(parameters[parameters.Length - 1].Type, cancellationTokenType);
            if (hasCancelAfterAttribute && hasCancellationToken)
            {
                optionalParameters++;
                requiredParameters--;
            }

            return (requiredParameters, optionalParameters, paramsParameters);
        }

        internal static bool IsInterfaceImplementation(this IMethodSymbol @this, string interfaceFullName)
        {
            INamedTypeSymbol? interfaceType = @this.ContainingType.AllInterfaces.FirstOrDefault(i => string.Equals(i.GetFullMetadataName(), interfaceFullName, System.StringComparison.Ordinal));

            if (interfaceType == null)
            {
                return false;
            }

            return interfaceType.GetMembers().OfType<IMethodSymbol>()
                .Any(interfaceMethod => string.Equals(interfaceMethod.Name, @this.Name, System.StringComparison.Ordinal)
                    && SymbolEqualityComparer.Default.Equals(@this.ContainingType.FindImplementationForInterfaceMember(interfaceMethod), @this));
        }

        internal static bool IsTestRelatedMethod(this IMethodSymbol methodSymbol, Compilation compilation)
        {
            return methodSymbol.HasTestRelatedAttributes(compilation) ||
                (methodSymbol.OverriddenMethod != null && methodSymbol.OverriddenMethod.IsTestRelatedMethod(compilation));
        }

        internal static bool HasTestRelatedAttributes(this IMethodSymbol methodSymbol, Compilation compilation)
        {
            return methodSymbol.GetAttributes().Any(
                a => a.IsTestMethodAttribute(compilation) || a.IsSetUpOrTearDownMethodAttribute(compilation));
        }

        internal static bool HasAttribute(this IMethodSymbol method, string attributeName)
        {
            for (IMethodSymbol? declaredMethod = method;
                declaredMethod != null;
                declaredMethod = declaredMethod.OverriddenMethod)
            {
                if (declaredMethod.GetAttributes().Any(attribute =>
                    {
                        INamedTypeSymbol? attributeClass = attribute.AttributeClass;
                        return attributeClass != null && string.Equals(attributeClass.Name, attributeName, System.StringComparison.Ordinal);
                    }))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool IsTestFixture(this ITypeSymbol typeSymbol, Compilation compilation)
        {
            return typeSymbol.GetAllAttributes().Any(a => a.IsTestFixtureAttribute(compilation)) ||
                   typeSymbol.GetMembers().OfType<IMethodSymbol>().Any(m => m.IsTestRelatedMethod(compilation));
        }

        internal static bool IsInstancePerTestCaseFixture(this ITypeSymbol typeSymbol, Compilation compilation)
        {
            AttributeData? fixtureLifeCycleAttribute = typeSymbol.GetAllAttributes()
                .FirstOrDefault(x => x.IsFixtureLifeCycleAttribute(compilation));

            if (fixtureLifeCycleAttribute == null)
            {
                fixtureLifeCycleAttribute = compilation.Assembly.GetAttributes()
                    .FirstOrDefault(x => x.IsFixtureLifeCycleAttribute(compilation));
            }

            if (fixtureLifeCycleAttribute == null)
            {
                return false;
            }

            if (fixtureLifeCycleAttribute.ConstructorArguments.Length != 1)
            {
                return false;
            }

            TypedConstant typeConstant = fixtureLifeCycleAttribute.ConstructorArguments[0];

            if (typeConstant.Kind != TypedConstantKind.Enum)
            {
                return false;
            }

            if (!typeConstant.Type.IsType(NUnitFrameworkConstants.FullNameOfLifeCycle, compilation))
            {
                return false;
            }

            return typeConstant.Value is int value && value == 1;
        }
    }
}
