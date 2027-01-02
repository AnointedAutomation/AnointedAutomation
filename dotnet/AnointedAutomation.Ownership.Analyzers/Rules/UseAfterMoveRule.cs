// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// Rule checker for AA1001: Use after move.
    /// Reports when a resource is used after it was moved.
    /// </summary>
    internal sealed class UseAfterMoveRule : IOwnershipRule
    {
        /// <inheritdoc />
        public DiagnosticDescriptor Descriptor => OwnershipDescriptors.UseAfterMove;

        /// <inheritdoc />
        public IEnumerable<Diagnostic> Check(OwnershipFlowResult result)
        {
            return result.Findings
                .Where(finding => string.Equals(finding.Id, OwnershipDiagnosticIds.UseAfterMove, StringComparison.Ordinal))
                .Select(finding => Diagnostic.Create(Descriptor, finding.Location));
        }
    }
}
