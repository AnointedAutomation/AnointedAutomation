// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0034: report unnecessary async/await (method can be made synchronous).
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class UnnecessaryAsyncAnalyzer : DiagnosticAnalyzer
    {

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0034.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule32,
            title: "Unnecessary async/await",
            messageFormat: "Consider making this method synchronous: {0}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "The method can be made synchronous without changing behaviour.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the syntax node analysis.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.MethodDeclaration);
        }

        private static void Analyze(SyntaxNodeAnalysisContext context)
        {
            var method = (MethodDeclarationSyntax)context.Node;
            if (GeneratedCode.IsGenerated(method.SyntaxTree))
            {
                return;
            }

            // Check if method has async keyword and returns Task/Task<void>
            bool hasAsync = method.Modifiers.Any(m => m.Kind() == SyntaxKind.AsyncKeyword);
            if (!hasAsync) { return; }

            // Get the return type
            var returnType = method.ReturnType;
            if (returnType is PredefinedTypeSyntax pts)
            {
                string keyword = pts.Keyword.ValueText;
                if (keyword == "Task" || keyword == "void")
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, method.Identifier.GetLocation()));
                }
            }
            else if (returnType is GenericNameSyntax gns && gns.Identifier.ValueText == "Task`1")
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, method.Identifier.GetLocation()));
            }
        }
    }
}