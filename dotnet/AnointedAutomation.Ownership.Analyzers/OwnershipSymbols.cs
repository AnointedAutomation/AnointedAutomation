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
        internal const string ReadLeaseTypeMetadataName = "AnointedAutomation.Ownership.ReadLease`1";
        internal const string ReturnsOwnershipAttributeMetadataName = "AnointedAutomation.Ownership.ReturnsOwnershipAttribute";
        internal const string ThreadShareableAttributeMetadataName = "AnointedAutomation.Ownership.ThreadShareableAttribute";
        internal const string TransfersOwnershipAttributeMetadataName = "AnointedAutomation.Ownership.TransfersOwnershipAttribute";
        internal const string WriteLeaseTypeMetadataName = "AnointedAutomation.Ownership.WriteLease`1";

        /// <summary>
        /// The recognized concurrent operations, resolved once per compilation.
        /// </summary>
        internal ConcurrentOperations ConcurrentOperations { get; private set; } = null!;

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
        /// The resolved ReadLease`1 type, or null when the compilation does not reference it.
        /// </summary>
        internal INamedTypeSymbol? ReadLeaseType { get; private set; }

        /// <summary>
        /// The resolved ReturnsOwnershipAttribute type, or null when absent.
        /// </summary>
        internal INamedTypeSymbol? ReturnsOwnershipAttributeType { get; private set; }

        /// <summary>
        /// The resolved ThreadShareableAttribute type, or null when absent.
        /// </summary>
        internal INamedTypeSymbol? ThreadShareableAttributeType { get; private set; }

        /// <summary>
        /// The resolved TransfersOwnershipAttribute type, or null when absent.
        /// </summary>
        internal INamedTypeSymbol? TransfersOwnershipAttributeType { get; private set; }

        /// <summary>
        /// The resolved WriteLease`1 type, or null when the compilation does not reference it.
        /// </summary>
        internal INamedTypeSymbol? WriteLeaseType { get; private set; }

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
        /// True when <paramref name="type"/> has <c>ThreadShareableAttribute</c>.
        /// </summary>
        internal bool HasThreadShareable(ITypeSymbol type)
        {
            if (ThreadShareableAttributeType == null)
            {
                return false;
            }

            return HasAttribute(type.GetAttributes(), ThreadShareableAttributeType);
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
        /// True when <paramref name="type"/> is Owner`1.
        /// </summary>
        internal bool IsOwnerType(ITypeSymbol? type)
        {
            return type != null
                && OwnerType != null
                && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, OwnerType);
        }

        /// <summary>
        /// True when <paramref name="type"/> is ReadLease`1.
        /// </summary>
        internal bool IsReadLeaseType(ITypeSymbol? type)
        {
            return type != null
                && ReadLeaseType != null
                && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, ReadLeaseType);
        }

        /// <summary>
        /// True when <paramref name="type"/> is WriteLease`1.
        /// </summary>
        internal bool IsWriteLeaseType(ITypeSymbol? type)
        {
            return type != null
                && WriteLeaseType != null
                && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, WriteLeaseType);
        }

        /// <summary>
        /// Resolves the ownership types and attributes from the compilation.
        /// </summary>
        /// <param name="compilation">The compilation to search.</param>
        internal void Resolve(Compilation compilation)
        {
            OwnerType = compilation.GetTypeByMetadataName(OwnerTypeMetadataName);
            ReadLeaseType = compilation.GetTypeByMetadataName(ReadLeaseTypeMetadataName);
            ReturnsOwnershipAttributeType = compilation.GetTypeByMetadataName(ReturnsOwnershipAttributeMetadataName);
            ThreadShareableAttributeType = compilation.GetTypeByMetadataName(ThreadShareableAttributeMetadataName);
            TransfersOwnershipAttributeType = compilation.GetTypeByMetadataName(TransfersOwnershipAttributeMetadataName);
            WriteLeaseType = compilation.GetTypeByMetadataName(WriteLeaseTypeMetadataName);
            ConcurrentOperations = new ConcurrentOperations(compilation);
        }

        private static bool HasAttribute(ImmutableArray<AttributeData> attributes, INamedTypeSymbol attributeType)
        {
            return attributes.Any(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType));
        }
    }
}
