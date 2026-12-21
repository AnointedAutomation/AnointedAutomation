// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Linq;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// Decides whether an inferred type can be written out, and renders it the way a developer would.
    /// </summary>
    /// <remarks>
    /// The code-fix project links this file, so AA0001 reports only the <c>var</c> declarations it can also fix
    /// (except the deconstruction form, which is reported but not fixed).
    /// </remarks>
    internal static class TypeNames
    {
        /// <summary>
        /// The display format every rendered type uses: minimal name, generic arguments, and the nullable reference
        /// type modifier when the type is annotated.
        /// </summary>
        internal static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.MinimallyQualifiedFormat
            .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

        /// <summary>
        /// Decides whether a type can be written in source. An anonymous type, a type that contains one, an error
        /// type, a pointer or a function pointer cannot (or should not) be written, so the declaration keeps <c>var</c>.
        /// </summary>
        /// <param name="type">The inferred type, or null.</param>
        /// <returns>True when the type can be written out.</returns>
        internal static bool CanBeWritten(ITypeSymbol? type)
        {
            if (type == null)
            {
                return false;
            }

            if (type.TypeKind == TypeKind.Error)
            {
                return false;
            }

            return !ContainsAnonymousType(type);
        }

        /// <summary>
        /// Renders a type for a message. A type that could not be resolved is shown as <c>var</c>.
        /// </summary>
        /// <param name="type">The type to render, or null.</param>
        /// <returns>The display string, or <c>var</c> when there is no type.</returns>
        internal static string Display(ITypeSymbol? type)
        {
            if (type == null)
            {
                return "var";
            }

            return type.ToDisplayString(Format);
        }

        private static bool ContainsAnonymousType(ITypeSymbol type)
        {
            switch (type)
            {
                case IArrayTypeSymbol array:
                    return ContainsAnonymousType(array.ElementType);
                case IPointerTypeSymbol pointer:
                    return ContainsAnonymousType(pointer.PointedAtType);
                case ITypeParameterSymbol parameter:
                    return parameter.ConstraintTypes.Any(ContainsAnonymousType);
                case INamedTypeSymbol named:
                    return ContainsAnonymousTypeInNamedType(named);
                default:
                    return false;
            }
        }

        private static bool ContainsAnonymousTypeInNamedType(INamedTypeSymbol named)
        {
            if (named.IsAnonymousType)
            {
                return true;
            }

            if (named.TypeArguments.Any(ContainsAnonymousType))
            {
                return true;
            }

            return named.IsTupleType && named.TupleElements.Any(element => ContainsAnonymousType(element.Type));
        }
    }
}
