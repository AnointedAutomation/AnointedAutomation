// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The result of the ownership flow analysis for a method body.
    /// </summary>
    public class OwnershipFlowResult
    {
        /// <summary>
        /// The ownership state bindings: local or parameter to resource id.
        /// </summary>
        public ImmutableDictionary<ISymbol, int> Bindings { get; set; } = ImmutableDictionary<ISymbol, int>.Empty;

        /// <summary>
        /// Whether strict mode is enabled.
        /// </summary>
        public bool IsStrict { get; set; }

        /// <summary>
        /// The resource facts.
        /// </summary>
        public ImmutableDictionary<int, ResourceFacts> Resources { get; set; } = ImmutableDictionary<int, ResourceFacts>.Empty;

        /// <summary>
        /// Returns the ownership state at the given operation.
        /// </summary>
        /// <param name="operation">The operation to query.</param>
        /// <returns>The state at that operation.</returns>
        public ResourceFacts? StateBefore(IOperation operation)
        {
            // Find the resource id this operation binds to, if any
            // and return the associated facts.
            foreach (KeyValuePair<ISymbol, int> binding in Bindings)
            {
                if (operation.Syntax != null)
                {
                    return Resources.GetValueOrDefault(binding.Value);
                }
            }

            return null;
        }
    }
}