// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Ownership.Analyzers;

/// <summary>
/// Ownership analyzer that runs the shared flow engine once per method body
/// and dispatches to rule checkers.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class OwnershipAnalyzer : DiagnosticAnalyzer
{
    /// <summary>All rule checkers registered for this analyzer.</summary>
    internal static readonly List<IOwnershipRule> Rules = new();

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(
            UseAfterReleaseRule.Descriptor,
            DoubleReleaseRule.Descriptor,
            AbandonedOwnerRule.Descriptor);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCode(enable: false);

        // Register the syntax action for method declarations
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context)
    {
        var methodDecl = context.Node as MethodDeclarationSyntax;
        if (methodDecl == null) return;

        var semanticModel = context.GetSemanticModel();
        if (semanticModel == null) return;

        // Analyze the method body using the shared flow engine
        var result = OwnershipFlowAnalysis.AnalyzeMethod(methodDecl, semanticModel);

        // Get the method symbol for attribute checks
        var methodSymbol = semanticModel.GetDeclaredSymbol(methodDecl);
        if (methodSymbol == null) return;

        // Dispatch to each rule checker
        foreach (var rule in Rules)
        {
            var blockContext = new OperationBlockAnalysisContext
            {
                Node = methodDecl,
                Model = semanticModel,
                Method = methodSymbol
            };

            rule.Check(result, blockContext);

            // Add any reported diagnostics to the context
            foreach (var diagnostic in blockContext.ReportedDiagnostics)
                context.ReportDiagnostic(diagnostic);
        }
    }
}

/// <summary>
/// Interface for ownership rule checkers.
/// Each rule gets one check against the flow result.
/// </summary>
internal interface IOwnershipRule
{
    void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context);
}

/// <summary>
/// Context passed to rule checkers for reporting diagnostics.
/// </summary>
internal sealed class OperationBlockAnalysisContext
{
    /// <summary>The syntax node at the current position.</summary>
    public SyntaxNode Node { get; set; } = null!;

    /// <summary>The semantic model at the current position.</summary>
    public SemanticModel Model { get; set; } = null!;

    /// <summary>The method being analyzed.</summary>
    public IMethodSymbol? Method { get; set; }

    /// <summary>Diagnostics reported by the rule checker.</summary>
    public List<Diagnostic> ReportedDiagnostics { get; } = new();

    /// <summary>Report a diagnostic for the current operation.</summary>
    public void Report(DiagnosticDescriptor descriptor, Location location, string? message = null)
    {
        var diagnostic = Diagnostic.Create(descriptor, location, message);
        ReportedDiagnostics.Add(diagnostic);
    }
}

/// <summary>
/// Result of flowing ownership analysis through a method body.
/// Hands off to one internal rule checker per rule.
/// </summary>
internal sealed class OwnershipFlowResult
{
    /// <summary>The current state of the resource.</summary>
    public OwnershipState State { get; set; } = OwnershipState.Live;

    /// <summary>Whether the resource was explicitly moved via a return from a [ReturnsOwnership] method.</summary>
    public bool WasExplicitlyMoved { get; set; }
}

/// <summary>
/// States an owned resource can be in during flow analysis.
/// </summary>
internal enum OwnershipState
{
    /// <summary>Resource is live and valid.</summary>
    Live,

    /// <summary>Resource has been moved from.</summary>
    Moved,

    /// <summary>Resource has been released (disposed).</summary>
    Released,

    /// <summary>Resource state is unknown (e.g., compiler error path).</summary>
    Unknown
}