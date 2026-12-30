// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Extensions/ITypeSymbolExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.Extensions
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
                   string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, StringComparison.Ordinal) &&
                   string.Equals(@this.Name, NUnitFrameworkConstants.NameOfAssert, StringComparison.Ordinal);
        }

        internal static bool IsAssume(this ITypeSymbol? @this)
        {
            return @this != null &&
                   string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, StringComparison.Ordinal) &&
                   string.Equals(@this.Name, NUnitFrameworkConstants.NameOfAssume, StringComparison.Ordinal);
        }

        internal static bool IsClassicAssert(this ITypeSymbol? @this)
        {
            return @this != null &&
                   string.Equals(@this.ContainingAssembly.Name, NUnitLegacyFrameworkConstants.NUnitFrameworkLegacyAssemblyName, StringComparison.Ordinal) &&
                   string.Equals(@this.Name, NUnitLegacyFrameworkConstants.NameOfClassicAssert, StringComparison.Ordinal);
        }

        internal static bool IsStringAssert(this ITypeSymbol? @this)
        {
            return @this != null &&
                   (string.Equals(@this.ContainingAssembly.Name, NUnitLegacyFrameworkConstants.NUnitFrameworkLegacyAssemblyName, StringComparison.Ordinal) ||
                    string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, StringComparison.Ordinal)) &&
                   string.Equals(@this.Name, NUnitLegacyFrameworkConstants.NameOfStringAssert, StringComparison.Ordinal);
        }

        internal static bool IsCollectionAssert(this ITypeSymbol? @this)
        {
            return @this != null &&
                   (string.Equals(@this.ContainingAssembly.Name, NUnitLegacyFrameworkConstants.NUnitFrameworkLegacyAssemblyName, StringComparison.Ordinal) ||
                    string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, StringComparison.Ordinal)) &&
                   string.Equals(@this.Name, NUnitLegacyFrameworkConstants.NameOfCollectionAssert, StringComparison.Ordinal);
        }

        internal static bool IsConstraint(this ITypeSymbol? @this)
        {
            return @this != null && @this.GetAllBaseTypes()
                .Any(t => string.Equals(t.Name, NUnitFrameworkConstants.NameOfConstraint, StringComparison.Ordinal)
                    && string.Equals(@this.ContainingAssembly.Name, NUnitFrameworkConstants.NUnitFrameworkAssemblyName, StringComparison.Ordinal));
        }

        internal static bool IsType([NotNullWhen(true)] this ITypeSymbol? @this, string fullMetadataName, Compilation compilation)
        {
            INamedTypeSymbol? typeSymbol = compilation.GetTypeByMetadataName(fullMetadataName);

            return SymbolEqualityComparer.Default.Equals(typeSymbol, @this);
        }

        internal static string GetFullMetadataName(this ITypeSymbol @this)
        {
            Stack<string>? names = new Stack<string>();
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
            IEnumerable<ISymbol> inheritedMembers =
                (@this is ITypeParameterSymbol typeParameter)
                ? typeParameter.ConstraintTypes.SelectMany(t => t.GetAllMembers())
                : @this.TypeKind == TypeKind.Interface
                ? @this.AllInterfaces.SelectMany(i => i.GetMembers())
                : @this.GetAllBaseTypes().SelectMany(t => t.GetMembers());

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
            => typeSymbol.TypeKind == TypeKind.TypeParameter &&
               (typeSymbol as ITypeParameterSymbol)?.DeclaringMethod != null;

        internal static bool IsAwaitable(this ITypeSymbol @this,
            [NotNullWhen(true)] out ITypeSymbol? returnType)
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

        /// <summary>
        /// Return value indicates whether type implements IEnumerable interface.
        /// </summary>
        /// <param name="this">The <see cref="ITypeSymbol"/> to check.</param>
        /// <param name="elementType">Contains IEnumerable generic argument, or null, if type implements
        /// only non-generic IEnumerable interface, or no IEnumerable interface at all.</param>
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

        /// <summary>
        /// Return value indicates whether type implements I(Async)Enumerable{T} interface.
        /// </summary>
        /// <param name="this">The <see cref="ITypeSymbol"/> to check.</param>
        /// <param name="elementType">Contains I(Async)Enumerable generic argument, or null, if type implements
        /// only non-generic IEnumerable interface, or no I(Async)Enumerable interface at all.</param>
        internal static bool IsIEnumerableOrIAsyncEnumerable(this ITypeSymbol @this, out ITypeSymbol? elementType)
        {
            elementType = null;

            IEnumerable<INamedTypeSymbol> allInterfaces = @this.AllInterfaces;

            if (@this is INamedTypeSymbol namedType && namedType.TypeKind == TypeKind.Interface)
            {
                allInterfaces = allInterfaces.Append(namedType);
            }

            INamedTypeSymbol? genericIEnumerableInterface = allInterfaces.FirstOrDefault(i =>
                string.Equals(i.GetFullMetadataName(), "System.Collections.Generic.IEnumerable`1", StringComparison.Ordinal) ||
                string.Equals(i.GetFullMetadataName(), "System.Collections.Generic.IAsyncEnumerable`1", StringComparison.Ordinal));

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

        /// <summary>
        /// Return value indicates whether type implements IDisposable.
        /// </summary>
        internal static bool IsDisposable(this ITypeSymbol @this)
        {
            if (@this is ITypeParameterSymbol typeParameter)
            {
                return typeParameter.ConstraintTypes.Any(t => t.IsDisposable());
            }

            string fullName = @this.GetFullMetadataName();
            return fullName.IsDisposable() ||
                   @this.AllInterfaces.Any(i => i.GetFullMetadataName().IsDisposable());
        }

        internal static bool IsDisposable(this string fullName)
        {
            return string.Equals(fullName, "System.IDisposable", StringComparison.Ordinal)
                || string.Equals(fullName, "System.IAsyncDisposable", StringComparison.Ordinal);
        }
    }
}
