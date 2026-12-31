// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0008: a type or member has no XML doc comment. AA0009: a doc comment element is blank. AA0010: a doc comment
    /// is incomplete.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class DocCommentAnalyzer : DiagnosticAnalyzer
    {
        private const string HelpLinkRoot = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/";

        private static readonly DiagnosticDescriptor BlankDescriptor = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule9,
            title: "XML doc comment element is blank",
            messageFormat: "XML doc comment element is blank: {0}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An XML doc comment element exists but its text is blank or whitespace-only.",
            helpLinkUri: HelpLinkRoot + "AA0009.md");

        // The text that names the tag in an AA0009 or AA0010 message; {0} is the parameter or type parameter name.
        private static readonly ImmutableDictionary<DocCommentFindingKind, string> Details = new Dictionary<DocCommentFindingKind, string>
        {
            [DocCommentFindingKind.BlankSummary] = "<summary>",
            [DocCommentFindingKind.BlankParam] = "<param name=\"{0}\">",
            [DocCommentFindingKind.BlankTypeParam] = "<typeparam name=\"{0}\">",
            [DocCommentFindingKind.BlankReturns] = "<returns>",
            [DocCommentFindingKind.MissingParam] = "missing <param name=\"{0}\">",
            [DocCommentFindingKind.MissingTypeParam] = "missing <typeparam name=\"{0}\">",
            [DocCommentFindingKind.MissingReturns] = "missing <returns>",
            [DocCommentFindingKind.StaleParam] = "<param name=\"{0}\"> names no parameter",
            [DocCommentFindingKind.StaleTypeParam] = "<typeparam name=\"{0}\"> names no type parameter",
            [DocCommentFindingKind.UnexpectedReturns] = "<returns> on a member that returns no value",
            [DocCommentFindingKind.OrphanInheritDoc] = "<inheritdoc/> has no base or interface member"
        }.ToImmutableDictionary();

        private static readonly DiagnosticDescriptor IncompleteDescriptor = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule10,
            title: "XML doc comment is incomplete",
            messageFormat: "XML doc comment is incomplete: {0}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An XML doc comment is incomplete: a parameter or type parameter is missing a tag, names nothing, <returns> is used incorrectly, or <inheritdoc/> has nothing to inherit.",
            helpLinkUri: HelpLinkRoot + "AA0010.md");

        private static readonly DiagnosticDescriptor MissingDescriptor = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule8,
            title: "XML doc comment is missing",
            messageFormat: "XML doc comment is missing",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A type or member declared in source has no /// doc comment.",
            helpLinkUri: HelpLinkRoot + "AA0008.md");

        /// <summary>Gets the descriptors this analyzer reports.</summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(MissingDescriptor, BlankDescriptor, IncompleteDescriptor);

        /// <summary>
        /// Registers the type and member symbols, with one generated-code answer per tree and compilation.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                ConcurrentDictionary<SyntaxTree, bool> generated = new ConcurrentDictionary<SyntaxTree, bool>();
                startContext.RegisterSymbolAction(
                    symbolContext => Analyze(symbolContext, generated),
                    SymbolKind.NamedType,
                    SymbolKind.Method,
                    SymbolKind.Property,
                    SymbolKind.Event);
            });
        }

        /// <summary>Inspects one symbol and reports its findings.</summary>
        /// <param name="context">The symbol to analyze.</param>
        /// <param name="generated">The generated-code answer of each tree.</param>
        private static void Analyze(SymbolAnalysisContext context, ConcurrentDictionary<SyntaxTree, bool> generated)
        {
            ISymbol symbol = context.Symbol;
            if (symbol.IsImplicitlyDeclared || PartialSymbols.IsImplementation(symbol))
            {
                return;
            }

            SyntaxNode? declaration = SelectDeclaration(symbol, context.CancellationToken);
            if (declaration == null || generated.GetOrAdd(declaration.SyntaxTree, GeneratedCode.IsGenerated))
            {
                return;
            }

            foreach (DocCommentFinding finding in DocCommentInspector.Inspect(declaration, symbol))
            {
                context.ReportDiagnostic(ToDiagnostic(finding));
            }
        }

        /// <summary>
        /// Gets the declaration of a reference. A field-like event is declared by its variable, while the doc comment
        /// is on the whole event declaration.
        /// </summary>
        /// <param name="reference">The declaring reference.</param>
        /// <param name="token">Cancels the analysis.</param>
        /// <returns>The declaration.</returns>
        private static SyntaxNode Declaration(SyntaxReference reference, CancellationToken token)
        {
            SyntaxNode node = reference.GetSyntax(token);
            VariableDeclaratorSyntax? variable = node as VariableDeclaratorSyntax;
            if (variable == null)
            {
                return node;
            }

            return variable.Ancestors().OfType<EventFieldDeclarationSyntax>().First();
        }

        /// <summary>
        /// Picks the part that carries the doc comment, or the first one. A primary constructor is skipped, since its
        /// declaration is the type.
        /// </summary>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <param name="token">Cancels the analysis.</param>
        /// <returns>The declaration, or null when there is nothing to inspect.</returns>
        private static SyntaxNode? SelectDeclaration(ISymbol symbol, CancellationToken token)
        {
            bool isType = symbol.Kind == SymbolKind.NamedType;
            List<SyntaxNode> declarations = PartialSymbols.WithImplementation(symbol)
                .SelectMany(part => part.DeclaringSyntaxReferences)
                .Select(reference => Declaration(reference, token))
                .Where(node => DocCommentInspector.IsDocumentable(node)
                    && isType == (node is BaseTypeDeclarationSyntax || node is DelegateDeclarationSyntax))
                .ToList();
            SyntaxNode? documented = declarations.FirstOrDefault(node => DocComment.Read(node) != null);
            return documented != null ? documented : declarations.FirstOrDefault();
        }

        /// <summary>Creates the diagnostic of a finding.</summary>
        /// <param name="finding">The finding.</param>
        /// <returns>The diagnostic.</returns>
        private static Diagnostic ToDiagnostic(DocCommentFinding finding)
        {
            if (finding.kind == DocCommentFindingKind.Missing)
            {
                return Diagnostic.Create(MissingDescriptor, finding.Location);
            }

            bool blank = string.Equals(finding.RuleId, DiagnosticIds.Rule9, StringComparison.Ordinal);
            string detail = string.Format(CultureInfo.InvariantCulture, Details[finding.kind], finding.TagName);
            return Diagnostic.Create(blank ? BlankDescriptor : IncompleteDescriptor, finding.Location, detail);
        }
    }
}
