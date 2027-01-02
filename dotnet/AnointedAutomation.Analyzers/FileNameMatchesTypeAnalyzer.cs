// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0032: report a type whose file name does not match the type name.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class FileNameMatchesTypeAnalyzer : DiagnosticAnalyzer
    {

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0032.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule30,
            title: "File name must match type name",
            messageFormat: "The file name must match the type name '{0}'",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "The file name must match the type name of the declared type.",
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
            context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.ClassDeclaration);
            context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.StructDeclaration);
            context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.InterfaceDeclaration);
            context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.RecordDeclaration);
        }

        private static void Analyze(SyntaxNodeAnalysisContext context)
        {
            TypeDeclarationSyntax declaration = (TypeDeclarationSyntax)context.Node;
            if (GeneratedCode.IsGenerated(declaration.SyntaxTree))
            {
                return;
            }

            // Only check top-level types: a nested type cannot match the file name by design.
            if (declaration.Parent is TypeDeclarationSyntax)
            {
                return;
            }

            string fileName = Path.GetFileNameWithoutExtension(context.Node.SyntaxTree.FilePath);
            string typeName = declaration.Identifier.ValueText;

            // Partial-class files use a dotted name (Type.Part.cs); the leading segment is the type name.
            string baseName = fileName.Split('.')[0];
            if (string.Equals(baseName, typeName, StringComparison.Ordinal))
            {
                return;
            }

            if (!string.Equals(fileName, typeName, StringComparison.Ordinal))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, declaration.Identifier.GetLocation(), typeName));
            }
        }
    }
}
