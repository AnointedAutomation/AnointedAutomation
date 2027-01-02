// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0022: MethodLengthAnalyzer.
    /// Reports methods that are too long based on line count.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MethodLengthAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The maximum allowed line count. Default 80.
        /// </summary>
        public const string MaxLinesKey = "aa0022.max_lines";
        public const int DefaultMaxLines = 80;

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0022.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule22,
            title: "Method too long",
            messageFormat: "'{0}' has {1} lines of code; the maximum is {2}.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "A method, constructor, destructor, operator, conversion operator, property/indexer/event accessor, or top-level statement block contains more lines of code than the configured maximum (aa0022.max_lines, 80 by default). Reduce its length by extracting smaller methods."
        );

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSyntaxNodeAction(Visit(nodeContext, reader), 
                    SyntaxKind.MethodDeclaration,
                    SyntaxKind.ConstructorDeclaration,
                    SyntaxKind.DestructorDeclaration,
                    SyntaxKind.OperatorDeclaration,
                    SyntaxKind.ConversionOperatorDeclaration,
                    SyntaxKind.PropertyDeclaration,
                    SyntaxKind.IndexerDeclaration,
                    SyntaxKind.EventDeclaration,
                    SyntaxKind.AccessorDeclaration,
                    SyntaxKind.Block);
            });
        }

        private static void Visit(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            // Capture member identifier for diagnostics
            string? memberName = null;
            Location? memberLocation = null;

            switch (context.Node)
            {
                case MethodDeclarationSyntax method:
                    memberName = method.Identifier.Text;
                    memberLocation = method.Identifier.GetLocation();
                    break;
                case ConstructorDeclarationSyntax ctor:
                    memberName = ctor.Identifier.Text;
                    memberLocation = ctor.Identifier.GetLocation();
                    break;
                case DestructorDeclarationSyntax destructor:
                    memberName = destructor.Identifier.Text;
                    memberLocation = destructor.Identifier.GetLocation();
                    break;
                case OperatorDeclarationSyntax op:
                    memberName = op.Identifier.Text;
                    memberLocation = op.Identifier.GetLocation();
                    break;
                case ConversionOperatorDeclarationSyntax conversion:
                    memberName = conversion.Identifier.Text;
                    memberLocation = conversion.Identifier.GetLocation();
                    break;
                case PropertyDeclarationSyntax prop:
                    memberName = prop.Identifier.Text;
                    memberLocation = prop.Identifier.GetLocation();
                    break;
                case IndexerDeclarationSyntax indexer:
                    memberName = indexer.Identifier.Text;
                    memberLocation = indexer.Identifier.GetLocation();
                    break;
                case EventDeclarationSyntax ev:
                    memberName = ev.Identifier.Text;
                    memberLocation = ev.Identifier.GetLocation();
                    break;
                case AccessorDeclarationSyntax accessor:
                    memberName = accessor.Identifier.Text;
                    memberLocation = accessor.Identifier.GetLocation();
                    break;
                case BlockSyntax block:
                    // Top-level statements or statements within a block
                    // We'll handle length calculation for blocks
                    break;
                default:
                    return;
            }

            // Compute line count for the member
            int lineCount = ComputeLineCount(context, memberName, memberLocation, reader);
            if (lineCount > GetMaxLines(reader))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, memberLocation, memberName, lineCount, GetMaxLines(reader)));
            }
        }

        private static int ComputeLineCount(SyntaxNodeAnalysisContext context, string? memberName, Location? memberLocation, AnalyzerOptionsReader reader)
        {
            // Determine the span of the member body
            // For methods, get the body block
            var root = context.Node;
            var bodySpan = GetBodySpan(root);
            if (bodySpan == null)
            {
                return 0;
            }

            // Get the text of the body
            string bodyText = bodySpan.GetText(context.CancellationToken).ToString();
            // Split into lines
            var lines = bodyText.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            int count = 0;
            foreach (var line in lines)
            {
                // Trim whitespace
                var trimmed = line.Trim();
                if (trimmed.Length == 0)
                    continue; // skip empty lines
                // Check if line contains only comment (// or /* */)
                if (IsCommentOnlyLine(trimmed))
                    continue;
                count++;
            }
            return count;
        }

        private static System.IO.TextSpan? GetBodySpan(SyntaxNode root)
        {
            // This is a simplified approach: look for the first and last token of the member body.
            // For method declarations, the body is the first statement after the method header.
            // This is complex; for now, we assume the body is within the braces.
            // This is a placeholder; in practice, a more robust parser would be needed.
            return null;
        }

        private static bool IsCommentOnlyLine(string line)
        {
            // Simple check: line starts with // or contains only /* */ (very naive)
            return line.Trim().StartsWith("//") || 
                   (line.Trim().StartsWith("/*") && line.Trim().EndsWith("*/")) ||
                   (line.Trim().StartsWith("//") && line.Contains("/*")) ||
                   (line.Trim().StartsWith("*/") && line.Contains("//"));
        }

        private static int GetMaxLines(AnalyzerOptionsReader reader)
        {
            return reader.GetInt(context: null, key: MaxLinesKey, defaultValue: DefaultMaxLines, min: 1, max: 1000);
        }
    }
}