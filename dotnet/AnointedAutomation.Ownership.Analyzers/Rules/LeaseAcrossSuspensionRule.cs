// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1009: a lease must not stay live across an <c>await</c> or a <c>yield return</c>/<c>yield break</c>. Runtime
    /// leases are not async-aware, so a borrow held across a suspension point would outlive the point at which it can
    /// be released. A lease disposed before the suspension and a new lease acquired after it are clean. Owners may
    /// cross await; only leases are scoped.
    /// </summary>
    internal sealed class LeaseAcrossSuspensionRule : IOwnershipRule
    {
        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Ownership.Analyzers/docs/AA1009.md";

        public static readonly LeaseAcrossSuspensionRule Instance = new();

        private LeaseAcrossSuspensionRule()
        {
        }

        public DiagnosticDescriptor Descriptor { get; } = new DiagnosticDescriptor(
            id: OwnershipDiagnosticIds.LeaseAcrossSuspension,
            title: "A lease must not stay live across 'await' or 'yield'",
            messageFormat: "The lease '{0}' stays live across {1}; dispose it before the suspension or acquire it after.",
            category: OwnershipDiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A lease is a borrow held until it is disposed. Runtime leases are not async-aware, so a lease "
                + "that is still live at an await or a yield would outlive the point at which it can be released. Dispose "
                + "the lease before suspending, or acquire it after the suspension.",
            helpLinkUri: HelpLink);

        public string Id => OwnershipDiagnosticIds.LeaseAcrossSuspension;

        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (KeyValuePair<IOperation, IReadOnlyCollection<ILocalSymbol>> kv in result.LiveLeasesBefore)
            {
                IOperation operation = kv.Key;
                IReadOnlyCollection<ILocalSymbol> liveLeases = kv.Value;
                if (liveLeases.Count == 0 || operation.Kind == OperationKind.Invalid)
                {
                    continue;
                }

                string? suspension = operation.Kind switch
                {
                    OperationKind.Await => "await",
                    OperationKind.YieldReturn => "yield return",
                    OperationKind.YieldBreak => "yield break",
                    _ => null
                };

                if (suspension == null)
                {
                    continue;
                }

                string names = string.Join(", ", liveLeases.Select(static local => local.Name));
                Location location = operation.Syntax.GetLocation();
                context.ReportDiagnostic(Diagnostic.Create(Descriptor, location, names, suspension));
            }

            foreach ((Location location, ILocalSymbol lease) in result.LeaseAcrossSuspensionDeclarations)
            {
                context.ReportDiagnostic(Diagnostic.Create(Descriptor, location, lease.Name, "await using"));
            }
        }
    }
}
