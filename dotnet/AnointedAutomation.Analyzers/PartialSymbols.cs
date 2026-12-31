// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// A partial method, property or event is two symbols: the definition and the implementation.
    /// </summary>
    internal static class PartialSymbols
    {
        /// <summary>Decides whether a symbol is the implementation part of a partial member.</summary>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>True for an implementation part.</returns>
        internal static bool IsImplementation(ISymbol symbol)
        {
            switch (symbol)
            {
                case IMethodSymbol method:
                    return method.PartialDefinitionPart != null;
                case IPropertySymbol property:
                    return property.PartialDefinitionPart != null;
                case IEventSymbol declared:
                    return declared.PartialDefinitionPart != null;
                default:
                    return false;
            }
        }

        /// <summary>Lists a symbol and, for a partial definition, its implementation part.</summary>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>The parts.</returns>
        internal static IEnumerable<ISymbol> WithImplementation(ISymbol symbol)
        {
            yield return symbol;

            ISymbol? implementation = Implementation(symbol);
            if (implementation != null)
            {
                yield return implementation;
            }
        }

        /// <summary>Gets the implementation part of a partial definition.</summary>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>The implementation part, or null.</returns>
        private static ISymbol? Implementation(ISymbol symbol)
        {
            switch (symbol)
            {
                case IMethodSymbol method:
                    return method.PartialImplementationPart;
                case IPropertySymbol property:
                    return property.PartialImplementationPart;
                case IEventSymbol declared:
                    return declared.PartialImplementationPart;
                default:
                    return null;
            }
        }
    }
}
