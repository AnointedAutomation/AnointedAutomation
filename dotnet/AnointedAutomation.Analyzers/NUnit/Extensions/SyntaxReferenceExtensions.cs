// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Extensions/SyntaxReferenceExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.NUnit.Extensions
{
    internal static class SyntaxReferenceExtensions
    {
        public static Location GetLocation(this SyntaxReference? @this)
        {
            if (@this == null)
            {
                return Location.None;
            }

            return @this.SyntaxTree.GetLocation(@this.Span);
        }
    }
}
