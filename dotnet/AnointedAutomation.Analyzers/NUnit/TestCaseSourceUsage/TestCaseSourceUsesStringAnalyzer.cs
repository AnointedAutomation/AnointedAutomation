// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/TestCaseSourceUsage/TestCaseSourceUsesStringAnalyzer.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.NUnit
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class TestCaseSourceUsesStringAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            NUnitDiagnostics.TestCaseSourceStringUsage,
            NUnitDiagnostics.TestCaseSourceIsMissing,
            NUnitDiagnostics.TestCaseSourceSourceTypeNotIEnumerable,
            NUnitDiagnostics.TestCaseSourceSourceTypeNoDefaultConstructor,
            NUnitDiagnostics.TestCaseSourceSourceIsNotStatic,
            NUnitDiagnostics.TestCaseSourceMismatchInNumberOfParameters,
            NUnitDiagnostics.TestCaseSourceDoesNotReturnIEnumerable,
            NUnitDiagnostics.TestCaseSourceSuppliesParametersToFieldOrProperty);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(AnalyzeCompilationStart);
        }

        private static void AnalyzeCompilationStart(CompilationStartAnalysisContext context)
        {
            INamedTypeSymbol? testCaseSourceAttribute = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestCaseSourceAttribute);
            if (testCaseSourceAttribute == null)
            {
                return;
            }

            INamedTypeSymbol? cancelAfterType = context.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancelAfterAttribute);
            INamedTypeSymbol? cancellationTokenType = context.Compilation.GetTypeByMetadataName(NUnitV4FrameworkConstants.FullNameOfCancellationToken);

            context.RegisterSyntaxNodeAction(syntaxContext => AnalyzeAttribute(syntaxContext, testCaseSourceAttribute, cancelAfterType, cancellationTokenType), SyntaxKind.Attribute);
        }

        private static void AnalyzeAttribute(
            SyntaxNodeAnalysisContext context,
            INamedTypeSymbol testCaseSourceAttribute,
            INamedTypeSymbol? cancelAfterType,
            INamedTypeSymbol? cancellationTokenType)
        {
            SourceAttributeInformation? attributeInfo = SourceHelpers.GetSourceAttributeInformation(
                context,
                testCaseSourceAttribute,
                NUnitFrameworkConstants.NameOfTestCaseSourceAttribute);

            if (attributeInfo == null)
            {
                return;
            }

            AttributeSyntax attributeNode = (AttributeSyntax)context.Node;
            string? stringConstant = attributeInfo.SourceName;

            AttributeArgumentListSyntax? argumentList = attributeNode.ArgumentList;

            if (stringConstant == null && argumentList != null && argumentList.Arguments.Count == 1)
            {
                INamedTypeSymbol? sourceType = attributeInfo.SourceType;
                bool typeImplementsIEnumerable = sourceType.IsIEnumerableOrIAsyncEnumerable(out _);
                bool typeHasDefaultConstructor = sourceType.Constructors.Any(c => c.Parameters.IsEmpty);
                if (!typeImplementsIEnumerable)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NUnitDiagnostics.TestCaseSourceSourceTypeNotIEnumerable,
                        argumentList.Arguments[0].GetLocation(),
                        sourceType.Name));
                }
                else if (!typeHasDefaultConstructor)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NUnitDiagnostics.TestCaseSourceSourceTypeNoDefaultConstructor,
                        argumentList.Arguments[0].GetLocation(),
                        sourceType.Name));
                }

                return;
            }

            SyntaxNode? syntaxNode = attributeInfo.SyntaxNode;

            if (syntaxNode == null || stringConstant == null)
            {
                return;
            }

            ISymbol? symbol = SourceHelpers.GetMember(attributeInfo);
            if (symbol == null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceIsMissing,
                    syntaxNode.GetLocation(),
                    stringConstant));
            }
            else
            {
                SourceHelpers.ReportToUseNameOfIfApplicable(
                    context,
                    syntaxNode,
                    attributeInfo,
                    symbol,
                    stringConstant,
                    NUnitDiagnostics.TestCaseSourceStringUsage);

                if (!symbol.IsStatic)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NUnitDiagnostics.TestCaseSourceSourceIsNotStatic,
                        syntaxNode.GetLocation(),
                        stringConstant));
                }

                ITypeSymbol? elementType = null;

                switch (symbol)
                {
                    case IPropertySymbol property:
                        elementType = ReportIfSymbolNotIEnumerable(context, syntaxNode, property.Type);
                        ReportIfParametersSupplied(context, syntaxNode, attributeInfo.NumberOfMethodParameters, "properties");
                        break;
                    case IFieldSymbol field:
                        elementType = ReportIfSymbolNotIEnumerable(context, syntaxNode, field.Type);
                        ReportIfParametersSupplied(context, syntaxNode, attributeInfo.NumberOfMethodParameters, "fields");
                        break;
                    case IMethodSymbol method:
                        ITypeSymbol returnType = method.ReturnType;
                        if (method.ReturnType.IsAwaitable(out ITypeSymbol? awaitedReturnType))
                        {
                            returnType = awaitedReturnType!;
                        }

                        elementType = ReportIfSymbolNotIEnumerable(context, syntaxNode, returnType);

                        int methodParametersFromAttribute = attributeInfo.NumberOfMethodParameters == null ? 0 : attributeInfo.NumberOfMethodParameters.Value;
                        if (method.Parameters.Length != methodParametersFromAttribute)
                        {
                            context.ReportDiagnostic(Diagnostic.Create(
                                NUnitDiagnostics.TestCaseSourceMismatchInNumberOfParameters,
                                syntaxNode.GetLocation(),
                                methodParametersFromAttribute,
                                method.Parameters.Length));
                        }

                        break;
                }

                if (elementType != null)
                {
                    MethodDeclarationSyntax? testMethodDeclaration = attributeNode.FirstAncestorOrSelf<MethodDeclarationSyntax>();
                    if (testMethodDeclaration != null)
                    {
                        IMethodSymbol? testMethod = context.SemanticModel.GetDeclaredSymbol(testMethodDeclaration);
                        if (testMethod != null)
                        {
                            bool hasCancelAfterAttribute = testMethod.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType)) ||
                                testMethod.ContainingType.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, cancelAfterType));

                            (uint methodRequiredParameters, uint methodOptionalParameters, uint methodParamsParameters) = testMethod.GetParameterCounts(hasCancelAfterAttribute, cancellationTokenType);

                            if (elementType.SpecialType != SpecialType.System_String && (elementType.SpecialType == SpecialType.System_Object || elementType.IsIEnumerable(out _) ||
                                IsOrDerivesFrom(elementType, context.SemanticModel.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeTestCaseParameters))))
                            {
                                if (methodRequiredParameters + methodOptionalParameters + methodParamsParameters < 1 && !testMethod.IsGenericMethod)
                                {
                                    context.ReportDiagnostic(Diagnostic.Create(
                                            NUnitDiagnostics.TestCaseSourceMismatchInNumberOfParameters,
                                            syntaxNode.GetLocation(),
                                            ">0",
                                            methodRequiredParameters + methodOptionalParameters));
                                }
                            }
                            else if (methodRequiredParameters > 1 ||
                                (methodRequiredParameters + methodOptionalParameters + methodParamsParameters == 0))
                            {
                                context.ReportDiagnostic(Diagnostic.Create(
                                        NUnitDiagnostics.TestCaseSourceMismatchInNumberOfParameters,
                                        syntaxNode.GetLocation(),
                                        1,
                                        methodRequiredParameters));
                            }
                        }
                    }
                }
            }
        }

        private static ITypeSymbol? ReportIfSymbolNotIEnumerable(
            SyntaxNodeAnalysisContext context,
            SyntaxNode syntaxNode,
            ITypeSymbol typeSymbol)
        {
            if (!typeSymbol.IsIEnumerableOrIAsyncEnumerable(out ITypeSymbol? elementType))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceDoesNotReturnIEnumerable,
                    syntaxNode.GetLocation(),
                    typeSymbol));
                return null;
            }
            else
            {
                return elementType == null ? context.Compilation.GetSpecialType(SpecialType.System_Object) : elementType;
            }
        }

        private static void ReportIfParametersSupplied(
            SyntaxNodeAnalysisContext context,
            SyntaxNode syntaxNode,
            int? numberOfMethodParameters,
            string kind)
        {
            if (numberOfMethodParameters > 0)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NUnitDiagnostics.TestCaseSourceSuppliesParametersToFieldOrProperty,
                    syntaxNode.GetLocation(),
                    numberOfMethodParameters,
                    kind));
            }
        }

        private static bool IsOrDerivesFrom(ITypeSymbol type, ITypeSymbol? baseType)
        {
            if (baseType == null)
            {
                return false;
            }

            ITypeSymbol? typeAtHand = type;
            do
            {
                if (SymbolEqualityComparer.Default.Equals(typeAtHand, baseType))
                {
                    return true;
                }

                typeAtHand = typeAtHand.BaseType;
            }
            while (typeAtHand != null);

            return false;
        }
    }
}
