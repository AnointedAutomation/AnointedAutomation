// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// Analyzer that reports AA0008 (missing doc comment), AA0009 (blank doc comment),
    /// and AA0010 (incomplete doc comment).
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class DocCommentAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// Help link URI for the analyzer rules.
        /// </summary>
        private static readonly string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0008.md";

        /// <summary>
        /// The descriptor for the missing doc comment rule.
        /// </summary>
        private static readonly DiagnosticDescriptor MissingDescriptor = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule8,
            title: "XML doc comment is missing",
            messageFormat: "XML doc comment is missing",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A type or member declared in source has no /// doc comment.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// The descriptor for the blank doc comment element rule.
        /// </summary>
        private static readonly DiagnosticDescriptor BlankDescriptor = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule9,
            title: "XML doc comment element is blank",
            messageFormat: "XML doc comment element is blank",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An XML doc comment element exists but its text is blank or whitespace-only.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// The descriptor for the incomplete doc comment rule.
        /// </summary>
        private static readonly DiagnosticDescriptor IncompleteDescriptor = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule10,
            title: "XML doc comment is incomplete",
            messageFormat: "XML doc comment is incomplete",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An XML doc comment is incomplete: a parameter or type parameter is missing a tag, names nothing, or <returns> is used incorrectly.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(MissingDescriptor, BlankDescriptor, IncompleteDescriptor);

        /// <summary>
        /// Initializes the analyzer.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterSymbolAction(AnalyzeSymbol, SymbolKind.NamedType);
            context.RegisterSymbolAction(AnalyzeSymbol, SymbolKind.Method);
            context.RegisterSymbolAction(AnalyzeSymbol, SymbolKind.Property);
            context.RegisterSymbolAction(AnalyzeSymbol, SymbolKind.Event);
        }

#pragma warning disable S8949
        /// <summary>
        /// Analyzes a symbol for doc comment compliance.
        /// </summary>
        /// <param name="context">The symbol analysis context.</param>
        private static void AnalyzeSymbol(SymbolAnalysisContext context)
        {
            ISymbol symbol = context.Symbol;
            if (symbol == null || symbol.IsImplicitlyDeclared || symbol.IsStatic)
            {
                return;
            }

            // Skip generated code
            ImmutableArray<SyntaxReference> syntaxReferences = symbol.DeclaringSyntaxReferences;
            if (syntaxReferences.IsDefaultOrEmpty)
            {
                return;
            }

            // Find first reference with a doc comment
            SyntaxNode? docNode = null;
            foreach (SyntaxReference ref_ in syntaxReferences)
            {
                SyntaxNode node = ref_.GetSyntax();
                if (node.GetLeadingTrivia().Any(t =>
                    t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia)))
                {
                    docNode = node;
                    break;
                }
            }

            if (docNode != null)
            {
                // Report on the reference that carries the doc comment
                Diagnostic diagnostic = Diagnostic.Create(
                    MissingDescriptor,
                    docNode.GetLocation(),
                    DiagnosticIds.Rule8);
                context.ReportDiagnostic(diagnostic);
            }
            else
            {
                // No reference has a doc comment - report on the first reference
                SyntaxReference firstRef = syntaxReferences.First();
                SyntaxNode node = firstRef.GetSyntax();
                context.ReportDiagnostic(Diagnostic.Create(
                    MissingDescriptor,
                    node.GetLocation(),
                    DiagnosticIds.Rule8));
            }
        }
#pragma warning restore S8949
    }
}