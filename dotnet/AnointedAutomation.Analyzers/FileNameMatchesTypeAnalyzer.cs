// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from Meziantou.Analyzer MA0048, src/Meziantou.Analyzer/Rules/FileNameMustMatchTypeNameAnalyzer.cs, Copyright (c) Meziantou, licensed under MIT. Modified by Anointed Automation: ported as AA0032.
using System;
using System.IO;
using System.Linq;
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
            defaultSeverity: DiagnosticSeverity.Error,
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
            context.RegisterSyntaxNodeAction(AnalyzeBaseType, SyntaxKind.ClassDeclaration);
            context.RegisterSyntaxNodeAction(AnalyzeBaseType, SyntaxKind.StructDeclaration);
            context.RegisterSyntaxNodeAction(AnalyzeBaseType, SyntaxKind.InterfaceDeclaration);
            context.RegisterSyntaxNodeAction(AnalyzeBaseType, SyntaxKind.RecordDeclaration);
            context.RegisterSyntaxNodeAction(AnalyzeBaseType, SyntaxKind.EnumDeclaration);
            context.RegisterSyntaxNodeAction(AnalyzeDelegate, SyntaxKind.DelegateDeclaration);
        }

        private static void AnalyzeBaseType(SyntaxNodeAnalysisContext context)
        {
            BaseTypeDeclarationSyntax declaration = (BaseTypeDeclarationSyntax)context.Node;
            if (GeneratedCode.IsGenerated(declaration.SyntaxTree))
            {
                return;
            }

            // Only check top-level types: a nested type cannot match the file name by design.
            if (declaration.Parent is BaseTypeDeclarationSyntax)
            {
                return;
            }

            // Skip file-local types.
            if (declaration.Modifiers.Any(m => m.IsKind(SyntaxKind.FileKeyword)))
            {
                return;
            }

            string fileName = Path.GetFileNameWithoutExtension(context.Node.SyntaxTree.FilePath);
            string typeName = declaration.Identifier.ValueText;

            // Partial-class files use a dotted name (Type.Part.cs); the leading segment is the type name.
            string baseName = fileName.Split('.')[0];
            if (IsMatchingFileName(baseName, typeName, declaration))
            {
                return;
            }

            if (!string.Equals(baseName, typeName, StringComparison.OrdinalIgnoreCase))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, declaration.Identifier.GetLocation(), typeName));
            }
        }

        private static void AnalyzeDelegate(SyntaxNodeAnalysisContext context)
        {
            DelegateDeclarationSyntax declaration = (DelegateDeclarationSyntax)context.Node;
            if (GeneratedCode.IsGenerated(declaration.SyntaxTree))
            {
                return;
            }

            if (declaration.Parent is BaseTypeDeclarationSyntax)
            {
                return;
            }

            if (declaration.Modifiers.Any(m => m.IsKind(SyntaxKind.FileKeyword)))
            {
                return;
            }

            string fileName = Path.GetFileNameWithoutExtension(context.Node.SyntaxTree.FilePath);
            string typeName = declaration.Identifier.ValueText;
            string baseName = fileName.Split('.')[0];
            if (IsMatchingFileName(baseName, typeName, declaration))
            {
                return;
            }

            if (!string.Equals(baseName, typeName, StringComparison.OrdinalIgnoreCase))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, declaration.Identifier.GetLocation(), typeName));
            }
        }

        private static bool IsMatchingFileName(string baseName, string typeName, SyntaxNode declaration)
        {
            if (string.Equals(baseName, typeName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            int arity = 0;
            SyntaxNode? typeParamList = null;
            if (declaration is TypeDeclarationSyntax tds)
            {
                typeParamList = tds.TypeParameterList;
            }
            else if (declaration is DelegateDeclarationSyntax dds)
            {
                typeParamList = dds.TypeParameterList;
            }

            if (typeParamList is TypeParameterListSyntax tpls)
            {
                arity = tpls.Parameters.Count;
            }

            if (arity > 0)
            {
                return IsGenericFileNameMatch(baseName, typeName, arity, typeParamList);
            }

            return false;
        }

        private static bool IsGenericFileNameMatch(string baseName, string typeName, int arity, SyntaxNode? typeParamList)
        {
            // Type`1
            if (string.Equals(baseName, typeName + "`" + arity.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Type{T} / Type{TKey,TValue}
            string[] names = new string[arity];
            TypeParameterListSyntax? tpl = typeParamList as TypeParameterListSyntax;
            if (tpl != null)
            {
                int i = 0;
                foreach (TypeParameterSyntax p in tpl.Parameters)
                {
                    names[i++] = p.Identifier.ValueText;
                }
            }
            string braces = "{" + string.Join(",", names) + "}";
            if (string.Equals(baseName, typeName + braces, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // TypeOfT (arity 1 only by default)
            if (arity == 1 && string.Equals(baseName, typeName + "OfT", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }
    }
}
