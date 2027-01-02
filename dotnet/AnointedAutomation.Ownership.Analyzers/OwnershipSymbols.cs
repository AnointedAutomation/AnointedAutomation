// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Resolves the metadata names for ownership types once per compilation.
    /// </summary>
    internal sealed class OwnershipSymbols
    {
        /// <summary>
        /// The namespace of the ownership contracts.
        /// </summary>
        internal const string OwnershipNamespace = "AnointedAutomation.Ownership";

        /// <summary>
        /// The metadata name for Owner`1.
        /// </summary>
        internal static readonly string OwnerTypeName = "AnointedAutomation.Ownership.Owner`1";

        /// <summary>
        /// The metadata name for ReadLease`1.
        /// </summary>
        internal static readonly string ReadLeaseTypeName = "AnointedAutomation.Ownership.ReadLease`1";

        /// <summary>
        /// The metadata name for WriteLease`1.
        /// </summary>
        internal static readonly string WriteLeaseTypeName = "AnointedAutomation.Ownership.WriteLease`1";

        /// <summary>
        /// True when Owner`1 type was found in the compilation.
        /// </summary>
        internal bool HasOwnerType { get; private set; }

        /// <summary>
        /// True when ReadLease`1 type was found in the compilation.
        /// </summary>
        internal bool HasReadLeaseType { get; private set; }

        /// <summary>
        /// True when WriteLease`1 type was found in the compilation.
        /// </summary>
        internal bool HasWriteLeaseType { get; private set; }

        /// <summary>
        /// Returns true when the symbol carries the named ownership attribute.
        /// </summary>
        /// <param name="symbol">The symbol to check.</param>
        /// <param name="attributeName">The attribute type name without the suffix.</param>
        /// <returns>True when the attribute is present.</returns>
        internal static bool HasOwnershipAttribute(ISymbol? symbol, string attributeName)
        {
            if (symbol == null)
            {
                return false;
            }

            return symbol.GetAttributes().Any(attribute => IsOwnershipAttribute(attribute, attributeName));
        }

        /// <summary>
        /// True when <paramref name="method"/> or its return type has ReturnsOwnershipAttribute.
        /// </summary>
        /// <param name="method">The method to check.</param>
        /// <returns>True when the method returns ownership.</returns>
        internal static bool HasReturnsOwnership(IMethodSymbol method)
        {
            return HasOwnershipAttribute(method, "ReturnsOwnership")
                || method.GetReturnTypeAttributes().Any(attribute => IsOwnershipAttribute(attribute, "ReturnsOwnership"));
        }

        /// <summary>
        /// True when <paramref name="parameter"/> has TransfersOwnershipAttribute.
        /// </summary>
        /// <param name="parameter">The parameter to check.</param>
        /// <returns>True when the parameter transfers ownership.</returns>
        internal static bool HasTransfersOwnership(IParameterSymbol parameter)
        {
            return HasOwnershipAttribute(parameter, "TransfersOwnership");
        }

        /// <summary>
        /// Returns true when the type is an unmanaged type or string, so reading it copies the value.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <returns>True when the value is a copy.</returns>
        internal static bool IsCopyType(ITypeSymbol? type)
        {
            if (type == null)
            {
                return false;
            }

            return type.SpecialType == SpecialType.System_String || type.IsUnmanagedType;
        }

        /// <summary>
        /// Returns true when the type is ReadLease`1 or WriteLease`1 from the ownership namespace.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <returns>True when the type is a lease.</returns>
        internal static bool IsLeaseType(ITypeSymbol? type)
        {
            return IsOwnershipType(type, "ReadLease") || IsOwnershipType(type, "WriteLease");
        }

        /// <summary>
        /// Returns true when the attribute data is the named ownership attribute.
        /// </summary>
        /// <param name="attribute">The attribute data to check.</param>
        /// <param name="attributeName">The attribute type name without the suffix.</param>
        /// <returns>True when the attribute matches.</returns>
        internal static bool IsOwnershipAttribute(AttributeData attribute, string attributeName)
        {
            INamedTypeSymbol? attributeClass = attribute.AttributeClass;
            if (attributeClass == null)
            {
                return false;
            }

            INamespaceSymbol? containingNamespace = attributeClass.ContainingNamespace;
            if (containingNamespace == null)
            {
                return false;
            }

            return string.Equals(attributeClass.Name, attributeName + "Attribute", StringComparison.Ordinal)
                && string.Equals(containingNamespace.ToDisplayString(), OwnershipNamespace, StringComparison.Ordinal);
        }

        /// <summary>
        /// Returns true when the type is Owner`1 from the ownership namespace.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <returns>True when the type is an owner.</returns>
        internal static bool IsOwnerType(ITypeSymbol? type)
        {
            return IsOwnershipType(type, "Owner");
        }

        /// <summary>
        /// Resolves the ownership types from the compilation.
        /// </summary>
        /// <param name="compilation">The compilation to search.</param>
        internal void Resolve(Compilation compilation)
        {
            HasOwnerType = compilation.GetTypeByMetadataName(OwnerTypeName) != null;
            HasReadLeaseType = compilation.GetTypeByMetadataName(ReadLeaseTypeName) != null;
            HasWriteLeaseType = compilation.GetTypeByMetadataName(WriteLeaseTypeName) != null;
        }

        private static bool IsOwnershipType(ITypeSymbol? type, string name)
        {
            INamedTypeSymbol? named = type as INamedTypeSymbol;
            if (named == null)
            {
                return false;
            }

            INamespaceSymbol? containingNamespace = named.ContainingNamespace;
            if (containingNamespace == null)
            {
                return false;
            }

            return named.Arity == 1
                && string.Equals(named.Name, name, StringComparison.Ordinal)
                && string.Equals(containingNamespace.ToDisplayString(), OwnershipNamespace, StringComparison.Ordinal);
        }
    }
}
