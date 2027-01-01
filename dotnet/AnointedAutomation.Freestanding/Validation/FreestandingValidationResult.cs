// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Freestanding.Validation
{
    /// <summary>
    /// The result of freestanding validation.
    /// </summary>
    public sealed class FreestandingValidationResult
    {
        /// <summary>
        /// Creates the result.
        /// </summary>
        public FreestandingValidationResult(ImmutableArray<FreestandingDiagnostic> diagnostics, IReadOnlyList<IMethodSymbol> reachableMethods)
        {
            if (reachableMethods == null)
            {
                throw new ArgumentNullException(nameof(reachableMethods));
            }

            Diagnostics = diagnostics;
            ReachableMethods = reachableMethods;
        }

        /// <summary>The diagnostics.</summary>
        public ImmutableArray<FreestandingDiagnostic> Diagnostics { get; }

        /// <summary>The reachable methods.</summary>
        public IReadOnlyList<IMethodSymbol> ReachableMethods { get; }
    }
}
