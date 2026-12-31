// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Linq;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// Decides whether a declaration has a base or interface declaration for <c>inheritdoc</c> to copy from.
    /// </summary>
    internal static class InheritedDocSource
    {
        /// <summary>Decides whether there is something for inheritdoc to copy from.</summary>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>True when a base or interface declaration exists.</returns>
        internal static bool Exists(ISymbol symbol)
        {
            INamedTypeSymbol? type = symbol as INamedTypeSymbol;
            return type != null ? TypeHasSource(type) : MemberHasSource(symbol);
        }

        /// <summary>Decides whether a member overrides or implements another.</summary>
        /// <param name="member">The member.</param>
        /// <returns>True when it does.</returns>
        private static bool MemberHasSource(ISymbol member)
        {
            if (member.IsOverride)
            {
                return true;
            }

            INamedTypeSymbol type = member.ContainingType;
            if (type.TypeKind == TypeKind.Interface)
            {
                return type.AllInterfaces.Any(parent => parent.GetMembers(member.Name).Any());
            }

            return type.AllInterfaces
                .SelectMany(parent => parent.GetMembers())
                .Any(declared => SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(declared), member));
        }

        /// <summary>Decides whether a type has a base class or an interface.</summary>
        /// <param name="type">The type.</param>
        /// <returns>True when it does.</returns>
        private static bool TypeHasSource(INamedTypeSymbol type)
        {
            if (type.Interfaces.Length > 0)
            {
                return true;
            }

            // A struct, enum or delegate has a base type the language adds, which documents nothing of theirs.
            return type.TypeKind == TypeKind.Class
                && type.BaseType != null
                && type.BaseType.SpecialType != SpecialType.System_Object;
        }
    }
}
