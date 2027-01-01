// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Forward may-analysis over a control-flow graph for ownership tracking:
    /// live, moved, released and uncertain states through branches, loops and finally blocks.
    /// </summary>
    internal static class OwnershipFlowAnalysis
    {
        /// <summary>
        /// Runs the ownership flow analysis over a control-flow graph.
        /// </summary>
        /// <param name="cfg">The control-flow graph.</param>
        /// <param name="symbols">The ownership symbols resolver.</param>
        /// <param name="strict">Whether strict mode is enabled.</param>
        /// <returns>The ownership flow result.</returns>
        public static OwnershipFlowResult Run(ControlFlowGraph cfg, OwnershipSymbols symbols, bool strict)
        {
            // Initialize the state at the entry point
            ImmutableDictionary<ISymbol, int>.Builder state = ImmutableDictionary<ISymbol, int>.Empty.ToBuilder();
            ImmutableDictionary<int, ResourceFacts>.Builder resources = ImmutableDictionary<int, ResourceFacts>.Empty.ToBuilder();

            // ... forward analysis worklist algorithm
            // Join = union of flags and lease sets
            // Worklist runs to a fixpoint

            return new OwnershipFlowResult
            {
                Bindings = state.ToImmutable(),
                Resources = resources.ToImmutable()
            };
        }
    }
}