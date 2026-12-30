// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/Extensions/ITypeSymbolExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.NUnit
{
    internal static class ITypeSymbolExtensions
    {
        internal static bool IsAssignableFrom(this ITypeSymbol? @this, ITypeSymbol? other)
        {
            return @this != null &&
                other != null &&
                (SymbolEqualityComparer.Default.Equals(@this, other) ||
                @this.IsAssignableFrom(other.BaseType) ||
                other.Interfaces.Any(@this.IsAssignableFrom));
        }

        internal static bool IsAssert(this ITypeSymbol? @this)
        {
            return @this != null &&
                   string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, System.StringComparison.Ordinal) &&
                   string.Equals(@this.Name, NUnitFrameworkConstants.NameOfAssert, System.StringComparison.Ordinal);
        }

        internal static bool IsAssume(this ITypeSymbol? @this)
        {
            return @this != null &&
                   string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, System.StringComparison.Ordinal) &&
                   string.Equals(@this.Name, NUnitFrameworkConstants.NameOfAssume, System.StringComparison.Ordinal);
        }

        internal static bool IsClassicAssert(this ITypeSymbol? @this)
        {
            return @this != null &&
                   string.Equals(@this.ContainingAssembly.Name, NUnitLegacyFrameworkConstants.NUnitFrameworkLegacyAssemblyName, System.StringComparison.Ordinal) &&
                   string.Equals(@this.Name, NUnitLegacyFrameworkConstants.NameOfClassicAssert, System.StringComparison.Ordinal);
        }

        internal static bool IsStringAssert(this ITypeSymbol? @this)
        {
            return @this != null &&
                   (string.Equals(@this.ContainingAssembly.Name, NUnitLegacyFrameworkConstants.NUnitFrameworkLegacyAssemblyName, System.StringComparison.Ordinal)
                    || string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, System.StringComparison.Ordinal)) &&
                   string.Equals(@this.Name, NUnitLegacyFrameworkConstants.NameOfStringAssert, System.StringComparison.Ordinal);
        }

        internal static bool IsCollectionAssert(this ITypeSymbol? @this)
        {
            return @this != null &&
                   (string.Equals(@this.ContainingAssembly.Name, NUnitLegacyFrameworkConstants.NUnitFrameworkLegacyAssemblyName, System.StringComparison.Ordinal)
                    || string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, System.StringComparison.Ordinal)) &&
                   string.Equals(@this.Name, NUnitLegacyFrameworkConstants.NameOfCollectionAssert, System.StringComparison.Ordinal);
        }

        internal static bool IsConstraint(this ITypeSymbol? @this)
        {
            return @this != null && @this.GetAllBaseTypes()
                .Any(t => string.Equals(t.Name, NUnitFrameworkConstants.NameOfConstraint, StringComparison.Ordinal)
                    && string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, StringComparison.Ordinal));
        }

        internal static bool IsType(this ITypeSymbol? @this, string fullMetadataName, Compilation compilation)
        {
            INamedTypeSymbol? typeSymbol = compilation.GetTypeByMetadataName(fullMetadataName);

            return SymbolEqualityComparer.Default.Equals(typeSymbol, @this);
        }

        internal static string GetFullMetadataName(this ITypeSymbol @this)
        {
            Stack<string> names = new Stack<string>();
            INamedTypeSymbol? type = @this.ContainingType;

            while (type != null)
            {
                names.Push(type.Name);
                type = type.ContainingType;
            }

            INamespaceSymbol? @namespace = @this.ContainingNamespace;
            if (@namespace != null)
            {
                while (!@namespace.IsGlobalNamespace)
                {
                    names.Push(@namespace.Name);
                    @namespace = @namespace.ContainingNamespace;
                }
            }

            return $"{string.Join(".", names)}.{@this.MetadataName}";
        }

        internal static IEnumerable<INamedTypeSymbol> GetAllBaseTypes(this ITypeSymbol @this)
        {
            ITypeSymbol? current = @this;

            while (current.BaseType != null)
            {
                yield return current.BaseType;
                current = current.BaseType;
            }
        }

        internal static IEnumerable<ISymbol> GetAllMembers(this ITypeSymbol @this)
        {
            IEnumerable<ISymbol> inheritedMembers;

            if (@this is ITypeParameterSymbol typeParameter)
            {
                inheritedMembers = typeParameter.ConstraintTypes.SelectMany(t => t.GetAllMembers());
            }
            else if (@this.TypeKind == TypeKind.Interface)
            {
                inheritedMembers = @this.AllInterfaces.SelectMany(i => i.GetMembers());
            }
            else
            {
                inheritedMembers = @this.GetAllBaseTypes().SelectMany(t => t.GetMembers());
            }

            return @this.GetMembers().Concat(inheritedMembers);
        }

        internal static IEnumerable<AttributeData> GetAllAttributes(this ITypeSymbol? @this)
        {
            for (ITypeSymbol? current = @this; current != null; current = current.BaseType)
            {
                foreach (AttributeData data in current.GetAttributes())
                {
                    yield return data;
                }
            }
        }

        internal static bool IsTypeParameterAndDeclaredOnMethod(this ITypeSymbol typeSymbol)
        {
            if (typeSymbol.TypeKind != TypeKind.TypeParameter)
            {
                return false;
            }

            ITypeParameterSymbol? typeParameter = typeSymbol as ITypeParameterSymbol;
            return typeParameter != null && typeParameter.DeclaringMethod != null;
        }

        internal static bool IsAwaitable(this ITypeSymbol @this, out ITypeSymbol? returnType)
        {
            returnType = null;

            if (@this == null)
            {
                return false;
            }

            IMethodSymbol? getAwaiterMethod = @this
                .GetMembers(nameof(Task.GetAwaiter))
                .OfType<IMethodSymbol>()
                .FirstOrDefault(m => m.Parameters.Length == 0
                    && m.TypeParameters.Length == 0
                    && m.ReturnType != null);

            if (getAwaiterMethod == null)
            {
                return false;
            }

            ITypeSymbol awaiterType = getAwaiterMethod.ReturnType;

            bool hasINotifyCompletionInterface = awaiterType.AllInterfaces.Any(i => string.Equals(i.Name, nameof(INotifyCompletion), StringComparison.Ordinal));

            if (!hasINotifyCompletionInterface)
            {
                return false;
            }

            bool hasIsCompletedProperty = awaiterType
                .GetMembers(nameof(TaskAwaiter.IsCompleted))
                .OfType<IPropertySymbol>()
                .Any(p => p.Type.SpecialType == SpecialType.System_Boolean);

            if (!hasIsCompletedProperty)
            {
                return false;
            }

            IMethodSymbol? getResultMethod = awaiterType
                .GetMembers(nameof(TaskAwaiter.GetResult))
                .OfType<IMethodSymbol>()
                .FirstOrDefault(m => m.TypeParameters.Length == 0
                    && m.Parameters.Length == 0);

            if (getResultMethod == null)
            {
                return false;
            }

            returnType = getResultMethod.ReturnType;
            return true;
        }

        internal static bool IsIEnumerable(this ITypeSymbol @this, out ITypeSymbol? elementType)
        {
            elementType = null;

            IEnumerable<INamedTypeSymbol> allInterfaces = @this.AllInterfaces;

            if (@this is INamedTypeSymbol namedType && namedType.TypeKind == TypeKind.Interface)
            {
                allInterfaces = allInterfaces.Append(namedType);
            }

            INamedTypeSymbol? genericIEnumerableInterface = allInterfaces.FirstOrDefault(i =>
                string.Equals(i.GetFullMetadataName(), "System.Collections.Generic.IEnumerable`1", StringComparison.Ordinal));

            if (genericIEnumerableInterface != null)
            {
                elementType = genericIEnumerableInterface.TypeArguments.FirstOrDefault();
                return true;
            }

            INamedTypeSymbol? nonGenericIEnumerableInterface = allInterfaces.FirstOrDefault(i =>
                string.Equals(i.GetFullMetadataName(), "System.Collections.IEnumerable", StringComparison.Ordinal));

            if (nonGenericIEnumerableInterface != null)
            {
                return true;
            }

            return false;
        }

        internal static bool IsIEnumerableOrIAsyncEnumerable(this ITypeSymbol @this, out ITypeSymbol? elementType)
        {
            elementType = null;

            IEnumerable<INamedTypeSymbol> allInterfaces = @this.AllInterfaces;

            if (@this is INamedTypeSymbol namedType && namedType.TypeKind == TypeKind.Interface)
            {
                allInterfaces = allInterfaces.Append(namedType);
            }

            INamedTypeSymbol? genericIEnumerableInterface = allInterfaces.FirstOrDefault(i => string.Equals(i.GetFullMetadataName(), "System.Collections.Generic.IEnumerable`1", System.StringComparison.Ordinal) || string.Equals(i.GetFullMetadataName(), "System.Collections.Generic.IAsyncEnumerable`1", System.StringComparison.Ordinal));

            if (genericIEnumerableInterface != null)
            {
                elementType = genericIEnumerableInterface.TypeArguments.FirstOrDefault();
                return true;
            }

            INamedTypeSymbol? nonGenericIEnumerableInterface = allInterfaces.FirstOrDefault(i =>
                string.Equals(i.GetFullMetadataName(), "System.Collections.IEnumerable", StringComparison.Ordinal));

            if (nonGenericIEnumerableInterface != null)
            {
                return true;
            }

            return false;
        }

        internal static bool IsDisposable(this ITypeSymbol @this)
        {
            if (@this is ITypeParameterSymbol typeParameter)
            {
                return typeParameter.ConstraintTypes.Any(t => t.IsDisposable());
            }

            return @this.GetFullMetadataName().IsDisposable() ||
                   @this.AllInterfaces.Any(i => i.GetFullMetadataName().IsDisposable());
        }

        internal static bool IsDisposable(this string fullName)
        {
            return string.Equals(fullName, "System.IDisposable", System.StringComparison.Ordinal)
                || string.Equals(fullName, "System.IAsyncDisposable", System.StringComparison.Ordinal);
        }
    }
}
