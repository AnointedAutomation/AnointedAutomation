// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Extensions/IMethodSymbolExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.Extensions
{
    internal static class IMethodSymbolExtensions
    {
        /// <summary>
        /// Gets the parameters into required, optional, and params counts.
        /// </summary>
        /// <param name="this">The <see cref="IMethodSymbol"/> reference to get parameters from.</param>
        /// <param name="hasCancelAfterAttribute"><see langword="true"/> if <paramref name="this"/> has a <c>CancelAfterAttribute</c>.</param>
        /// <param name="cancellationTokenType">The symbol reference for <see cref="System.Threading.CancellationToken"/>.</param>
        /// <returns>
        /// The first count is the required parameters, the second is the optional count,
        /// and the last is the <see langword="params" /> count.
        /// </returns>
        /// <remarks>
        /// When the <c>CancelAfterAttribute</c> is in play and the last parameter has type <see cref="System.Threading.CancellationToken"/>
        /// this parameter is optional, if not supplied by the user it will be supplied by NUnit.
        /// </remarks>
        internal static (uint requiredParameters, uint optionalParameters, uint paramsCount) GetParameterCounts(
            this IMethodSymbol @this,
            bool hasCancelAfterAttribute,
            INamedTypeSymbol? cancellationTokenType)
        {
            ImmutableArray<IParameterSymbol> parameters = @this.Parameters;

            uint requiredParameters = default;
            uint optionalParameters = default;
            uint paramsParameters = default;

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

        /// <summary>
        /// Returns true if method is implementation of method in interface.
        /// </summary>
        internal static bool IsInterfaceImplementation(this IMethodSymbol @this, string interfaceFullName)
        {
            INamedTypeSymbol? interfaceType = @this.ContainingType.AllInterfaces.FirstOrDefault(i => string.Equals(i.GetFullMetadataName(), interfaceFullName, StringComparison.Ordinal));

            if (interfaceType == null)
            {
                return false;
            }

            return interfaceType.GetMembers().OfType<IMethodSymbol>()
                .Any(interfaceMethod => string.Equals(interfaceMethod.Name, @this.Name, StringComparison.Ordinal)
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
                foreach (AttributeData attribute in declaredMethod.GetAttributes())
                {
                    if (attribute.AttributeClass != null && string.Equals(attribute.AttributeClass.Name, attributeName, StringComparison.Ordinal))
                    {
                        return true;
                    }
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

            return fixtureLifeCycleAttribute != null &&
                fixtureLifeCycleAttribute.ConstructorArguments.Length == 1 &&
                fixtureLifeCycleAttribute.ConstructorArguments[0] is TypedConstant typeConstant &&
                typeConstant.Kind == TypedConstantKind.Enum &&
                typeConstant.Type.IsType(NUnitFrameworkConstants.FullNameOfLifeCycle, compilation) &&
                object.Equals(typeConstant.Value, 1);
        }
    }
}
