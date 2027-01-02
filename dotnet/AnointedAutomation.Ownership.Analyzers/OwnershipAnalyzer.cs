// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using AnointedAutomation.Ownership.Analyzers.Flow;
using AnointedAutomation.Ownership.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Ownership analyzer that runs the shared flow engine once per method body
    /// and dispatches to rule checkers.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class OwnershipAnalyzer : DiagnosticAnalyzer
    {
        private static readonly ImmutableArray<IOwnershipRule> Rules =
            ImmutableArray.Create<IOwnershipRule>(
                new UseAfterMoveRule(),
                new UseAfterReleaseRule(),
                new DoubleReleaseRule(),
                new AbandonedOwnerRule());

        /// <inheritdoc />
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(
                OwnershipDescriptors.UseAfterMove,
                OwnershipDescriptors.UseAfterRelease,
                OwnershipDescriptors.DoubleRelease,
                OwnershipDescriptors.AbandonedOwner);

        /// <inheritdoc />
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
        }

        private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
        {
            MethodDeclarationSyntax methodDeclaration = (MethodDeclarationSyntax)context.Node;
            if (methodDeclaration.Body == null)
            {
                return;
            }

            IMethodSymbol? methodSymbol = context.SemanticModel.GetDeclaredSymbol(methodDeclaration, context.CancellationToken);
            if (methodSymbol == null)
            {
                return;
            }

            OwnershipFlowResult result = OwnershipFlowAnalysis.AnalyzeMethod(
                methodDeclaration,
                methodSymbol,
                context.SemanticModel,
                context.CancellationToken);

            foreach (IOwnershipRule rule in Rules)
            {
                foreach (Diagnostic diagnostic in rule.Check(result))
                {
                    context.ReportDiagnostic(diagnostic);
                }
            }
        }
    }

    /// <summary>
    /// Interface for ownership rule checkers.
    /// Each rule gets one check against the flow result.
    /// </summary>
    internal interface IOwnershipRule
    {
        /// <summary>The descriptor this rule reports.</summary>
        DiagnosticDescriptor Descriptor { get; }

        /// <summary>Builds the diagnostics this rule reports for a flow result.</summary>
        IEnumerable<Diagnostic> Check(OwnershipFlowResult result);
    }

    /// <summary>
    /// Result of flowing ownership analysis through a method body.
    /// Hands off to one internal rule checker per rule.
    /// </summary>
    internal sealed class OwnershipFlowResult
    {
        /// <summary>Findings collected by the flow analysis.</summary>
        public List<OwnershipFinding> Findings { get; } = new List<OwnershipFinding>();

        /// <summary>Adds one finding for a diagnostic id at a location.</summary>
        public void AddFinding(string id, Location location)
        {
            Findings.Add(new OwnershipFinding(id, location));
        }
    }

    /// <summary>
    /// One finding reported by the flow analysis.
    /// </summary>
    internal sealed class OwnershipFinding
    {
        /// <summary>Creates a finding with its diagnostic id and location.</summary>
        public OwnershipFinding(string id, Location location)
        {
            Id = id;
            Location = location;
        }

        /// <summary>The diagnostic id of the finding.</summary>
        public string Id { get; }

        /// <summary>The location of the finding.</summary>
        public Location Location { get; }
    }

    /// <summary>
    /// States an owned resource can be in during flow analysis. Multiple flags may be set at once when control
    /// flow joins paths that disagree about the resource's state.
    /// </summary>
    [Flags]
    internal enum OwnershipState
    {
        /// <summary>No information is known about the resource.</summary>
        None = 0,

        /// <summary>Resource is live and valid.</summary>
        Live = 1,

        /// <summary>Resource has been moved from.</summary>
        Moved = 2,

        /// <summary>Resource has been released (disposed).</summary>
        Released = 4
    }
}
