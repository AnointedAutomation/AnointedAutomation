// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0001: report a <c>var</c> declaration whose type can be written out. Production code writes the explicit
    /// type; a test project may keep <c>var</c> unless <c>aa0001.allow_in_tests</c> is false.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ExplicitTypeAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The option that allows <c>var</c> in a test project. Default <c>true</c>.
        /// </summary>
        public const string AllowInTestsKey = "aa0001.allow_in_tests";

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0001.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule1,
            title: "Use an explicit type instead of 'var'",
            messageFormat: "Use the explicit type '{0}' instead of 'var'",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "Production code declares the type it means. 'var' is allowed only where the type cannot be written (an anonymous type) and, by default, in test projects.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers the declaration forms that can carry a <c>var</c> type.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                bool testProject = AnalyzerOptionsReader.IsTestProject(startContext.Options, startContext.Compilation);

                startContext.RegisterSyntaxNodeAction(
                    nodeContext => AnalyzeVariableDeclaration(nodeContext, reader, testProject),
                    SyntaxKind.VariableDeclaration);
                startContext.RegisterSyntaxNodeAction(
                    nodeContext => AnalyzeForEachStatement(nodeContext, reader, testProject),
                    SyntaxKind.ForEachStatement);
                startContext.RegisterSyntaxNodeAction(
                    nodeContext => AnalyzeDeclarationExpression(nodeContext, reader, testProject),
                    SyntaxKind.DeclarationExpression);
                startContext.RegisterSyntaxNodeAction(
                    nodeContext => AnalyzeDeclarationPattern(nodeContext, reader, testProject),
                    SyntaxKind.DeclarationPattern);
                startContext.RegisterSyntaxNodeAction(
                    nodeContext => AnalyzeVarPattern(nodeContext, reader, testProject),
                    SyntaxKind.VarPattern);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        private static bool AllowedHere(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader, bool testProject)
        {
            if (!testProject)
            {
                return false;
            }

            return reader.GetBool(context.Node.SyntaxTree, AllowInTestsKey, defaultValue: true);
        }

        private static void AnalyzeVariableDeclaration(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader, bool testProject)
        {
            if (GeneratedCode.IsGenerated(context.Node.SyntaxTree))
            {
                return;
            }

            VariableDeclarationSyntax declaration = (VariableDeclarationSyntax)context.Node;
            if (!IsVar(declaration.Type))
            {
                return;
            }

            if (AllowedHere(context, reader, testProject))
            {
                return;
            }

            ITypeSymbol? type = null;
            if (declaration.Variables.Count > 0)
            {
                type = TypeOf(context.SemanticModel.GetDeclaredSymbol(declaration.Variables[0], context.CancellationToken));
            }

            Report(context, declaration.Type, type);
        }

        private static void AnalyzeForEachStatement(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader, bool testProject)
        {
            if (GeneratedCode.IsGenerated(context.Node.SyntaxTree))
            {
                return;
            }

            ForEachStatementSyntax statement = (ForEachStatementSyntax)context.Node;
            if (!IsVar(statement.Type))
            {
                return;
            }

            if (AllowedHere(context, reader, testProject))
            {
                return;
            }

            ITypeSymbol? type = context.SemanticModel.GetForEachStatementInfo(statement).ElementType;
            Report(context, statement.Type, type);
        }

        private static void AnalyzeDeclarationExpression(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader, bool testProject)
        {
            if (GeneratedCode.IsGenerated(context.Node.SyntaxTree))
            {
                return;
            }

            DeclarationExpressionSyntax expression = (DeclarationExpressionSyntax)context.Node;
            if (!IsVar(expression.Type))
            {
                return;
            }

            if (AllowedHere(context, reader, testProject))
            {
                return;
            }

            ITypeSymbol? type = TypeOfDesignation(context.SemanticModel, expression.Designation);
            if (type == null)
            {
                // var (a, b) = pair; the designation is parenthesized, so the tuple comes from the expression.
                type = context.SemanticModel.GetTypeInfo(expression, context.CancellationToken).Type;
            }

            Report(context, expression.Type, type);
        }

        private static void AnalyzeDeclarationPattern(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader, bool testProject)
        {
            if (GeneratedCode.IsGenerated(context.Node.SyntaxTree))
            {
                return;
            }

            DeclarationPatternSyntax pattern = (DeclarationPatternSyntax)context.Node;
            if (!IsVar(pattern.Type))
            {
                return;
            }

            if (AllowedHere(context, reader, testProject))
            {
                return;
            }

            ITypeSymbol? type = TypeOfDesignation(context.SemanticModel, pattern.Designation);
            if (type == null)
            {
                type = context.SemanticModel.GetTypeInfo(pattern, context.CancellationToken).Type;
            }

            Report(context, pattern.Type, type);
        }

        private static void AnalyzeVarPattern(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader, bool testProject)
        {
            if (GeneratedCode.IsGenerated(context.Node.SyntaxTree))
            {
                return;
            }

            VarPatternSyntax pattern = (VarPatternSyntax)context.Node;
            if (AllowedHere(context, reader, testProject))
            {
                return;
            }

            ITypeSymbol? type = TypeOfDesignation(context.SemanticModel, pattern.Designation);
            if (type == null)
            {
                type = context.SemanticModel.GetTypeInfo(pattern, context.CancellationToken).Type;
            }

            if (!TypeNames.CanBeWritten(type))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, pattern.VarKeyword.GetLocation(), TypeNames.Display(type)));
        }

        private static bool IsVar(TypeSyntax type)
        {
            if (type == null)
            {
                return false;
            }

            // IsVar is true only for the contextual keyword in a type position. A type the user named 'var' is written
            // escaped (@var), where the identifier is no longer the keyword form.
            return type is IdentifierNameSyntax identifier && identifier.IsVar;
        }

        private static void Report(SyntaxNodeAnalysisContext context, TypeSyntax varType, ITypeSymbol? type)
        {
            if (type != null && !TypeNames.CanBeWritten(type))
            {
                return;
            }

            Location location = varType.GetLocation();
            if (varType is IdentifierNameSyntax identifier)
            {
                location = identifier.Identifier.GetLocation();
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, location, TypeNames.Display(type)));
        }

        private static ITypeSymbol? TypeOf(ISymbol? symbol)
        {
            switch (symbol)
            {
                case ILocalSymbol local:
                    return local.Type;
                case IFieldSymbol field:
                    return field.Type;
                case IPropertySymbol property:
                    return property.Type;
                case IParameterSymbol parameter:
                    return parameter.Type;
                case IEventSymbol eventSymbol:
                    return eventSymbol.Type;
                default:
                    return null;
            }
        }

        private static ITypeSymbol? TypeOfDesignation(SemanticModel model, VariableDesignationSyntax? designation)
        {
            if (designation is SingleVariableDesignationSyntax single)
            {
                return TypeOf(model.GetDeclaredSymbol(single));
            }

            return null;
        }
    }
}
