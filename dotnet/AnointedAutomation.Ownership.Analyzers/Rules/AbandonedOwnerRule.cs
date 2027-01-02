// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// Rule checker for AA1008: Abandoned owner at exit.
    /// Reports when an owned resource is not disposed at method exit.
    /// </summary>
    internal sealed class AbandonedOwnerRule : IOwnershipRule
    {
        /// <inheritdoc />
        public DiagnosticDescriptor Descriptor => OwnershipDescriptors.AbandonedOwner;

        /// <inheritdoc />
        public IEnumerable<Diagnostic> Check(OwnershipFlowResult result)
        {
            return result.Findings
                .Where(finding => string.Equals(finding.Id, OwnershipDiagnosticIds.AbandonedOwner, StringComparison.Ordinal))
                .Select(finding => Diagnostic.Create(Descriptor, finding.Location));
        }
    }
}
