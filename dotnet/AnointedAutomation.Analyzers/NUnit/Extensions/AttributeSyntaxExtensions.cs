// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Extensions/AttributeSyntaxExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.NUnit.Extensions
{
    internal static class AttributeSyntaxExtensions
    {
        /// <summary>
        /// Gets the arguments into positional and named arrays.
        /// </summary>
        /// <param name="this">The <see cref="AttributeSyntax"/> reference to get parameters from.</param>
        /// <returns>
        /// The first array are the positional arguments, and the second contains the named arguments.
        /// </returns>
        internal static (ImmutableArray<AttributeArgumentSyntax> positionalArguments, ImmutableArray<AttributeArgumentSyntax> namedArguments)
            GetArguments(this AttributeSyntax @this)
        {
            List<AttributeArgumentSyntax> positionalArguments = new List<AttributeArgumentSyntax>();
            List<AttributeArgumentSyntax> namedArguments = new List<AttributeArgumentSyntax>();

            if (@this.ArgumentList != null)
            {
                foreach (AttributeArgumentSyntax argument in @this.ArgumentList.Arguments)
                {
                    if (argument.DescendantNodes().OfType<NameEqualsSyntax>().Any())
                    {
                        namedArguments.Add(argument);
                    }
                    else
                    {
                        positionalArguments.Add(argument);
                    }
                }
            }

            return (positionalArguments.ToImmutableArray(), namedArguments.ToImmutableArray());
        }
    }
}
