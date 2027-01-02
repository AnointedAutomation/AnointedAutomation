// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
#pragma warning disable CA1502
#pragma warning disable CS1591
#pragma warning disable CA1506
#pragma warning disable S3776
#pragma warning disable S3776
#pragma warning disable S3267
#pragma warning disable S1871
#pragma warning disable S3267

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0022: method too long.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MethodLengthAnalyzer : DiagnosticAnalyzer
    {
        public const string MaxLinesKey = "aa0022.max_lines";
        public const int DefaultMaxLines = 80;

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0022.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule22,
            title: "Method too long",
            messageFormat: "'{0}' has {1} lines of code; the maximum is {2}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Method too long.",
            helpLinkUri: HelpLink);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
#pragma warning disable RS1013
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSyntaxNodeAction(nodeContext => Analyze(nodeContext, reader),
                    SyntaxKind.MethodDeclaration,
                    SyntaxKind.ConstructorDeclaration,
                    SyntaxKind.DestructorDeclaration,
                    SyntaxKind.OperatorDeclaration,
                    SyntaxKind.ConversionOperatorDeclaration,
                    SyntaxKind.PropertyDeclaration,
                    SyntaxKind.IndexerDeclaration,
                    SyntaxKind.EventDeclaration,
                    SyntaxKind.GetAccessorDeclaration,
                    SyntaxKind.SetAccessorDeclaration,
                    SyntaxKind.AddAccessorDeclaration,
                    SyntaxKind.RemoveAccessorDeclaration,
                    SyntaxKind.UnknownAccessorDeclaration,
                    SyntaxKind.LocalFunctionStatement);
                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }
#pragma warning restore RS1013

        private static void Analyze(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            if (GeneratedCode.IsGenerated(context.Node.SyntaxTree))
            {
                return;
            }

            SyntaxTree tree = context.Node.SyntaxTree;
            int max = reader.GetInt(tree, MaxLinesKey, DefaultMaxLines, (1, 1000));

            if (context.Node is PropertyDeclarationSyntax property)
            {
                if (property.ExpressionBody != null)
                {
                    AnalyzeSingle(property.ExpressionBody.Expression, property.Identifier, context, max);
                }
                else if (property.AccessorList != null)
                {
                    foreach (AccessorDeclarationSyntax accessor in property.AccessorList.Accessors)
                    {
                        SyntaxNode? body = AccessorBody(accessor);
                        if (body == null)
                        {
                            continue;
                        }

                        AnalyzeSingle(body, accessor.Keyword, context, max);
                    }
                }

                return;
            }

            if (context.Node is IndexerDeclarationSyntax indexer)
            {
                if (indexer.ExpressionBody != null)
                {
                    AnalyzeSingle(indexer.ExpressionBody.Expression, indexer.ThisKeyword, context, max);
                }
                else if (indexer.AccessorList != null)
                {
                    foreach (AccessorDeclarationSyntax accessor in indexer.AccessorList.Accessors)
                    {
                        SyntaxNode? body = AccessorBody(accessor);
                        if (body == null)
                        {
                            continue;
                        }

                        AnalyzeSingle(body, accessor.Keyword, context, max);
                    }
                }

                return;
            }

            if (context.Node is EventDeclarationSyntax ev && ev.AccessorList != null)
            {
                foreach (AccessorDeclarationSyntax accessor in ev.AccessorList.Accessors)
                {
                    SyntaxNode? body = AccessorBody(accessor);
                    if (body == null)
                    {
                        continue;
                    }

                    AnalyzeSingle(body, accessor.Keyword, context, max);
                }

                return;
            }

            if (context.Node is LocalFunctionStatementSyntax localFunction)
            {
                SyntaxNode? body = LocalFunctionBody(localFunction);
                if (body == null)
                {
                    return;
                }

                AnalyzeSingle(body, localFunction.Identifier, context, max);
                return;
            }

            SyntaxNode? nodeBody = GetBody(context.Node);
            if (nodeBody == null)
            {
                return;
            }

            SyntaxToken id = GetIdentifier(context.Node);
            if (id == default)
            {
                return;
            }

            AnalyzeSingle(nodeBody, id, context, max);
        }

        private static void AnalyzeSingle(SyntaxNode body, SyntaxToken identifier, SyntaxNodeAnalysisContext context, int max)
        {
            int count = CountLines(body);
            if (count <= max)
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, identifier.GetLocation(), identifier.ValueText, count, max));
        }

        private static SyntaxNode? GetBody(SyntaxNode node)
        {
            switch (node)
            {
                case MethodDeclarationSyntax method:
                    if (method.Body != null)
                    {
                        return method.Body;
                    }
                    if (method.ExpressionBody != null)
                    {
                        return method.ExpressionBody.Expression;
                    }
                    return null;
                case ConstructorDeclarationSyntax constructor:
                    if (constructor.Body != null)
                    {
                        return constructor.Body;
                    }
                    if (constructor.ExpressionBody != null)
                    {
                        return constructor.ExpressionBody.Expression;
                    }
                    return null;
                case DestructorDeclarationSyntax destructor:
                    return destructor.Body;
                case OperatorDeclarationSyntax op:
                    if (op.Body != null)
                    {
                        return op.Body;
                    }
                    if (op.ExpressionBody != null)
                    {
                        return op.ExpressionBody.Expression;
                    }
                    return null;
                case ConversionOperatorDeclarationSyntax conversion:
                    if (conversion.Body != null)
                    {
                        return conversion.Body;
                    }
                    if (conversion.ExpressionBody != null)
                    {
                        return conversion.ExpressionBody.Expression;
                    }
                    return null;
                case AccessorDeclarationSyntax accessor:
                    if (accessor.Body != null)
                    {
                        return accessor.Body;
                    }
                    if (accessor.ExpressionBody != null)
                    {
                        return accessor.ExpressionBody.Expression;
                    }
                    return null;
                default:
                    return null;
            }
        }

        private static SyntaxToken GetIdentifier(SyntaxNode node)
        {
            switch (node)
            {
                case MethodDeclarationSyntax method:
                    return method.Identifier;
                case ConstructorDeclarationSyntax constructor:
                    return constructor.Identifier;
                case DestructorDeclarationSyntax destructor:
                    return destructor.Identifier;
                case OperatorDeclarationSyntax op:
                    return op.OperatorKeyword;
                case ConversionOperatorDeclarationSyntax conversion:
                    return conversion.OperatorKeyword;
                case AccessorDeclarationSyntax accessor:
                    return accessor.Keyword;
                default:
                    return default;
            }
        }

        private static int CountLines(SyntaxNode body)
        {
            HashSet<int> lines = new HashSet<int>();
            foreach (SyntaxToken token in body.DescendantTokens())
            {
                lines.Add(token.GetLocation().GetLineSpan().StartLinePosition.Line);
            }

            return lines.Count;
        }

        private static SyntaxNode? AccessorBody(AccessorDeclarationSyntax accessor)
        {
            if (accessor.Body != null)
            {
                return accessor.Body;
            }

            if (accessor.ExpressionBody != null)
            {
                return accessor.ExpressionBody.Expression;
            }

            return null;
        }

        private static SyntaxNode? LocalFunctionBody(LocalFunctionStatementSyntax localFunction)
        {
            if (localFunction.Body != null)
            {
                return localFunction.Body;
            }

            if (localFunction.ExpressionBody != null)
            {
                return localFunction.ExpressionBody.Expression;
            }

            return null;
        }
    }
}
