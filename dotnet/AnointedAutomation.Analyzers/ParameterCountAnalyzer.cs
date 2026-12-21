// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0019: report a method, constructor, local function or delegate with more parameters than the maximum (7 by
    /// default), unless a smaller option exists: another overload of the same name (another constructor for a
    /// constructor) with at most the maximum and an accessibility at least as wide. It replaces the SonarAnalyzer S107
    /// rule, which cannot tell a long convenience overload from a missing smaller one.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ParameterCountAnalyzer : DiagnosticAnalyzer
    {

        /// <summary>
        /// The largest parameter count allowed without a smaller overload. A whole number from 1 to 255; default 7.
        /// </summary>
        public const string MaxParametersKey = "aa0019.max_parameters";

        /// <summary>The maximum when <see cref="MaxParametersKey"/> is not set.</summary>
        public const int DefaultMaxParameters = 7;

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0019.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule19,
            title: "Too many parameters without a smaller overload",
            messageFormat: "'{0}' has {1} parameters, more than the allowed {2}, and has no overload with at most {2} parameters that is as accessible",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "A method or constructor with more parameters than the configured maximum (aa0019.max_parameters, 7 by default) is allowed only when a same-named overload within that maximum and with at least the same accessibility exists. Otherwise group the parameters into a type or add the smaller overload. Overrides, interface implementations and generated code are skipped.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers the declarations that carry a parameter list.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSyntaxNodeAction(
                    nodeContext => Analyze(nodeContext, reader),
                    SyntaxKind.MethodDeclaration,
                    SyntaxKind.ConstructorDeclaration,
                    SyntaxKind.LocalFunctionStatement,
                    SyntaxKind.DelegateDeclaration,
                    SyntaxKind.ClassDeclaration,
                    SyntaxKind.StructDeclaration,
                    SyntaxKind.RecordDeclaration,
                    SyntaxKind.RecordStructDeclaration);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        private static void Analyze(SyntaxNodeAnalysisContext context, AnalyzerOptionsReader reader)
        {
            if (GeneratedCode.IsGenerated(context.Node.SyntaxTree))
            {
                return;
            }

            ParameterListSyntax? parameterList = ParameterListOf(context.Node);
            if (parameterList == null)
            {
                return;
            }

            int max = reader.GetInt(context.Node.SyntaxTree, MaxParametersKey, DefaultMaxParameters, (1, 255));
            int count = parameterList.Parameters.Count;
            if (count <= max)
            {
                return;
            }

            ISymbol? symbol = SymbolOf(context);
            if (symbol == null || IsSignatureFixed(symbol) || HasSmallerOverload(symbol, max, context))
            {
                return;
            }

            SyntaxToken identifier = IdentifierOf(context.Node);
            context.ReportDiagnostic(Diagnostic.Create(Rule, identifier.GetLocation(), identifier.ValueText, count, max));
        }

        private static bool Covers(Accessibility candidate, Accessibility target)
        {
            if (candidate == target || candidate == Accessibility.Public || target == Accessibility.Private)
            {
                return true;
            }

            switch (candidate)
            {
                case Accessibility.ProtectedOrInternal:
                    return target != Accessibility.Public;
                case Accessibility.Internal:
                case Accessibility.Protected:
                    return target == Accessibility.ProtectedAndInternal;
                default:
                    return false;
            }
        }

        private static bool HasSmallerOverload(ISymbol symbol, int max, SyntaxNodeAnalysisContext context)
        {
            IMethodSymbol? method = symbol as IMethodSymbol;
            INamedTypeSymbol? type = symbol.ContainingType;
            if (method == null || type == null)
            {
                return false;
            }

            if (method.MethodKind == MethodKind.Constructor)
            {
                return type.InstanceConstructors.Any(candidate => !candidate.IsImplicitlyDeclared && IsSmallerOption(candidate, method, max));
            }

            if (method.MethodKind != MethodKind.Ordinary)
            {
                return false;
            }

            for (INamedTypeSymbol? current = type; current != null; current = current.BaseType)
            {
                if (current.GetMembers(method.Name)
                    .OfType<IMethodSymbol>()
                    .Any(candidate => candidate.MethodKind == MethodKind.Ordinary
                        && IsSmallerOption(candidate, method, max)
                        && context.Compilation.IsSymbolAccessibleWithin(candidate, type)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSmallerOption(IMethodSymbol candidate, IMethodSymbol method, int max)
        {
            return !SymbolEqualityComparer.Default.Equals(candidate, method)
                && candidate.Parameters.Length <= max
                && Covers(candidate.DeclaredAccessibility, method.DeclaredAccessibility);
        }

        private static SyntaxToken IdentifierOf(SyntaxNode node)
        {
            switch (node)
            {
                case MethodDeclarationSyntax method:
                    return method.Identifier;
                case ConstructorDeclarationSyntax constructor:
                    return constructor.Identifier;
                case LocalFunctionStatementSyntax local:
                    return local.Identifier;
                case DelegateDeclarationSyntax declaration:
                    return declaration.Identifier;
                default:
                    return ((TypeDeclarationSyntax)node).Identifier;
            }
        }

        private static bool IsSignatureFixed(ISymbol symbol)
        {
            IMethodSymbol? method = symbol as IMethodSymbol;
            if (method == null)
            {
                return false;
            }

            if (method.IsOverride || method.ExplicitInterfaceImplementations.Length > 0 || method.PartialDefinitionPart != null)
            {
                return true;
            }

            INamedTypeSymbol? type = method.ContainingType;
            if (type == null || method.MethodKind != MethodKind.Ordinary)
            {
                return false;
            }

            return type.AllInterfaces.Any(contract => contract.GetMembers(method.Name).Any(member =>
                SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(member), method)));
        }

        private static ParameterListSyntax? ParameterListOf(SyntaxNode node)
        {
            switch (node)
            {
                case MethodDeclarationSyntax method:
                    return method.ParameterList;
                case ConstructorDeclarationSyntax constructor:
                    return constructor.ParameterList;
                case LocalFunctionStatementSyntax local:
                    return local.ParameterList;
                case DelegateDeclarationSyntax declaration:
                    return declaration.ParameterList;
                case TypeDeclarationSyntax type:
                    return type.ParameterList;
                default:
                    return null;
            }
        }

        private static ISymbol? SymbolOf(SyntaxNodeAnalysisContext context)
        {
            ISymbol? declared = context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
            INamedTypeSymbol? type = declared as INamedTypeSymbol;
            if (type == null)
            {
                return declared;
            }

            if (type.TypeKind == TypeKind.Delegate)
            {
                return type.DelegateInvokeMethod;
            }

            // A primary constructor: the constructor symbol declared by the type declaration itself.
            return type.InstanceConstructors.FirstOrDefault(constructor =>
                constructor.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax(context.CancellationToken) == context.Node));
        }
    }
}
