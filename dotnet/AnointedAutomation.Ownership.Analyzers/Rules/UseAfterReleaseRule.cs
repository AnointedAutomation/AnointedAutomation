// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// Rule checker for AA1004: Use after release.
    /// Reports when a resource is used after it was released.
    /// </summary>
    internal sealed class UseAfterReleaseRule : IOwnershipRule
    {
        /// <inheritdoc />
        public DiagnosticDescriptor Descriptor => OwnershipDescriptors.UseAfterRelease;

        /// <inheritdoc />
        public IEnumerable<Diagnostic> Check(OwnershipFlowResult result)
        {
            return result.Findings
                .Where(finding => string.Equals(finding.Id, OwnershipDiagnosticIds.UseAfterRelease, StringComparison.Ordinal))
                .Select(finding => Diagnostic.Create(Descriptor, finding.Location));
        }
    }
}
