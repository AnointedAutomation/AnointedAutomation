// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>Checks each declaration independently, including each part of a partial type.</summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MemberOrderAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor Sections =
            new DiagnosticDescriptor(DiagnosticIds.Rule11, "Order sections, accessibility groups and events",
                "Order sections, accessibility groups and events in '{0}'", DiagnosticIds.Category, DiagnosticSeverity.Info, true);

        private static readonly DiagnosticDescriptor Fields =
            new DiagnosticDescriptor(DiagnosticIds.Rule12, "Alphabetize fields within each group",
                "Alphabetize fields within each group in '{0}'", DiagnosticIds.Category, DiagnosticSeverity.Info, true);

        private static readonly DiagnosticDescriptor Properties =
            new DiagnosticDescriptor(DiagnosticIds.Rule13, "Alphabetize properties within each accessibility group",
                "Alphabetize properties within each accessibility group in '{0}'", DiagnosticIds.Category, DiagnosticSeverity.Info, true);

        private static readonly DiagnosticDescriptor Methods =
            new DiagnosticDescriptor(DiagnosticIds.Rule14, "Alphabetize methods within each accessibility group",
                "Alphabetize methods within each accessibility group in '{0}'", DiagnosticIds.Category, DiagnosticSeverity.Info, true);

        private static readonly DiagnosticDescriptor FieldTypes =
            new DiagnosticDescriptor(DiagnosticIds.Rule15, "Place instance value fields before reference fields",
                "Place instance value fields before reference fields in '{0}'", DiagnosticIds.Category, DiagnosticSeverity.Info, true);

        private static readonly DiagnosticDescriptor Constructors =
            new DiagnosticDescriptor(DiagnosticIds.Rule16, "Order constructors by increasing parameter count",
                "Order constructors by increasing parameter count in '{0}'", DiagnosticIds.Category, DiagnosticSeverity.Info, true);

        private static readonly DiagnosticDescriptor Overloads =
            new DiagnosticDescriptor(DiagnosticIds.Rule17, "Keep overloads together within each accessibility group",
                "Keep overloads together within each accessibility group in '{0}'", DiagnosticIds.Category, DiagnosticSeverity.Info, true);

        private static readonly DiagnosticDescriptor NestedTypes =
            new DiagnosticDescriptor(DiagnosticIds.Rule18, "Alphabetize nested types",
                "Alphabetize nested types in '{0}'", DiagnosticIds.Category, DiagnosticSeverity.Info, true);

        private static readonly ImmutableArray<DiagnosticDescriptor> Rules = ImmutableArray.Create(
            Sections, Fields, Properties, Methods, FieldTypes, Constructors, Overloads, NestedTypes);

        /// <inheritdoc/>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => Rules;

        /// <inheritdoc/>
        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.ClassDeclaration, SyntaxKind.InterfaceDeclaration,
                SyntaxKind.StructDeclaration, SyntaxKind.RecordDeclaration, SyntaxKind.RecordStructDeclaration);
        }

        private static void Analyze(SyntaxNodeAnalysisContext context)
        {
            TypeDeclarationSyntax type = (TypeDeclarationSyntax)context.Node;
            foreach (int rule in MemberOrder.Violations(MemberOrder.Read(type, context.SemanticModel, context.CancellationToken)).Distinct())
            {
                context.ReportDiagnostic(Diagnostic.Create(Rules[rule], type.Identifier.GetLocation(), type.Identifier.ValueText));
            }
        }
    }
}
