// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Resolves the ownership types and attributes once per compilation.
    /// </summary>
    internal sealed class OwnershipSymbols
    {
        internal const string OwnerTypeMetadataName = "AnointedAutomation.Ownership.Owner`1";
        internal const string PureAttributeMetadataName = "System.Diagnostics.Contracts.PureAttribute";
        internal const string ReadLeaseTypeMetadataName = "AnointedAutomation.Ownership.ReadLease`1";
        internal const string ReadOnlyAttributeMetadataName = "System.Runtime.CompilerServices.ReadOnlyAttribute";
        internal const string ReturnsOwnershipAttributeMetadataName = "AnointedAutomation.Ownership.ReturnsOwnershipAttribute";
        internal const string TransfersOwnershipAttributeMetadataName = "AnointedAutomation.Ownership.TransfersOwnershipAttribute";
        internal const string WriteLeaseTypeMetadataName = "AnointedAutomation.Ownership.WriteLease`1";

        /// <summary>
        /// True when Owner`1 was found in the compilation.
        /// </summary>
        internal bool HasOwnerType => OwnerType != null;

        /// <summary>
        /// True when ReadLease`1 was found in the compilation.
        /// </summary>
        internal bool HasReadLeaseType => ReadLeaseType != null;

        /// <summary>
        /// True when WriteLease`1 was found in the compilation.
        /// </summary>
        internal bool HasWriteLeaseType => WriteLeaseType != null;

        /// <summary>
        /// The resolved Owner`1 type, or null when the compilation does not reference it.
        /// </summary>
        internal INamedTypeSymbol? OwnerType { get; private set; }

        /// <summary>
        /// The resolved PureAttribute type, or null when absent.
        /// </summary>
        internal INamedTypeSymbol? PureAttributeType { get; private set; }

        /// <summary>
        /// The resolved ReadLease`1 type, or null when the compilation does not reference it.
        /// </summary>
        internal INamedTypeSymbol? ReadLeaseType { get; private set; }

        /// <summary>
        /// The resolved ReadOnlyAttribute type, or null when absent.
        /// </summary>
        internal INamedTypeSymbol? ReadOnlyAttributeType { get; private set; }

        /// <summary>
        /// The resolved ReturnsOwnershipAttribute type, or null when absent.
        /// </summary>
        internal INamedTypeSymbol? ReturnsOwnershipAttributeType { get; private set; }

        /// <summary>
        /// The resolved TransfersOwnershipAttribute type, or null when absent.
        /// </summary>
        internal INamedTypeSymbol? TransfersOwnershipAttributeType { get; private set; }

        /// <summary>
        /// The resolved WriteLease`1 type, or null when the compilation does not reference it.
        /// </summary>
        internal INamedTypeSymbol? WriteLeaseType { get; private set; }

        /// <summary>
        /// True when <paramref name="method"/> has PureAttribute or ReadOnlyAttribute.
        /// </summary>
        internal bool HasPureOrReadOnlyAttribute(IMethodSymbol method)
        {
            return HasAttribute(method.GetAttributes(), PureAttributeType)
                || HasAttribute(method.GetAttributes(), ReadOnlyAttributeType);
        }

        /// <summary>
        /// True when <paramref name="method"/> or its return value has ReturnsOwnershipAttribute.
        /// </summary>
        internal bool HasReturnsOwnership(IMethodSymbol method)
        {
            if (ReturnsOwnershipAttributeType == null)
            {
                return false;
            }

            return HasAttribute(method.GetAttributes(), ReturnsOwnershipAttributeType)
                || HasAttribute(method.GetReturnTypeAttributes(), ReturnsOwnershipAttributeType);
        }

        /// <summary>
        /// True when <paramref name="parameter"/> has TransfersOwnershipAttribute.
        /// </summary>
        internal bool HasTransfersOwnership(IParameterSymbol parameter)
        {
            return TransfersOwnershipAttributeType != null
                && HasAttribute(parameter.GetAttributes(), TransfersOwnershipAttributeType);
        }

        /// <summary>
        /// True when <paramref name="type"/> is ReadLease`1 or WriteLease`1.
        /// </summary>
        internal bool IsLeaseType(ITypeSymbol? type)
        {
            if (type == null)
            {
                return false;
            }

            return (ReadLeaseType != null && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, ReadLeaseType))
                || (WriteLeaseType != null && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, WriteLeaseType));
        }

        /// <summary>
        /// True when <paramref name="type"/> is Owner`1.
        /// </summary>
        internal bool IsOwnerType(ITypeSymbol? type)
        {
            return type != null
                && OwnerType != null
                && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, OwnerType);
        }

        /// <summary>
        /// Resolves the ownership types and attributes from the compilation.
        /// </summary>
        /// <param name="compilation">The compilation to search.</param>
        internal void Resolve(Compilation compilation)
        {
            OwnerType = compilation.GetTypeByMetadataName(OwnerTypeMetadataName);
            PureAttributeType = compilation.GetTypeByMetadataName(PureAttributeMetadataName);
            ReadLeaseType = compilation.GetTypeByMetadataName(ReadLeaseTypeMetadataName);
            ReadOnlyAttributeType = compilation.GetTypeByMetadataName(ReadOnlyAttributeMetadataName);
            ReturnsOwnershipAttributeType = compilation.GetTypeByMetadataName(ReturnsOwnershipAttributeMetadataName);
            TransfersOwnershipAttributeType = compilation.GetTypeByMetadataName(TransfersOwnershipAttributeMetadataName);
            WriteLeaseType = compilation.GetTypeByMetadataName(WriteLeaseTypeMetadataName);
        }

        private static bool HasAttribute(ImmutableArray<AttributeData> attributes, INamedTypeSymbol? attributeType)
        {
            if (attributeType == null)
            {
                return false;
            }

            return attributes.Any(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType));
        }
    }
}