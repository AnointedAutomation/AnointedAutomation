// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Resolves the metadata names for ownership types once per compilation.
    /// </summary>
    internal sealed class OwnershipSymbols
    {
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
        /// True when the type is AnointedAutomation.Ownership.Owner`1.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <returns>True for an Owner`1 type.</returns>
        internal static bool IsOwnerType(ITypeSymbol? type)
        {
            if (type is INamedTypeSymbol named)
            {
                INamedTypeSymbol definition = named.OriginalDefinition;
                return definition.Arity == 1
                    && string.Equals(definition.Name, "Owner", StringComparison.Ordinal)
                    && string.Equals(definition.ContainingNamespace.ToDisplayString(), "AnointedAutomation.Ownership", StringComparison.Ordinal);
            }

            return false;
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
    }
}
