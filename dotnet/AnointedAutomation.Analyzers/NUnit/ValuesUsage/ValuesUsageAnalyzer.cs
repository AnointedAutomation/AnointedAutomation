// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/ValuesUsage/ValuesUsageAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.ValuesUsage
{
    /// <summary>
    /// AA0131: the ValuesAttribute arguments must match the parameter type.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ValuesUsageAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor parameterTypeMismatch = DiagnosticDescriptorCreator.Create(
            id: AnalyzerIdentifiers.ValuesParameterTypeMismatchUsage,
            title: ValuesUsageAnalyzerConstants.ParameterTypeMismatchTitle,
            messageFormat: ValuesUsageAnalyzerConstants.ParameterTypeMismatchMessage,
            category: Categories.AnointedNUnit,
            defaultSeverity: DiagnosticSeverity.Error,
            description: ValuesUsageAnalyzerConstants.ParameterTypeMismatchDescription);

        /// <summary>
        /// Gets the descriptors this analyzer reports: AA0131.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(parameterTypeMismatch);

        /// <summary>
        /// Registers the analysis actions for this rule.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(AnalyzeCompilationStart);
        }

        private static void AnalyzeCompilationStart(CompilationStartAnalysisContext context)
        {
            INamedTypeSymbol? valuesType = context.Compilation.GetTypeByMetadataName(NUnitFrameworkConstants.FullNameOfTypeValuesAttribute);
            if (valuesType == null)
            {
                return;
            }

            context.RegisterSymbolAction(symbolContext => AnalyzeParameter(symbolContext, valuesType), SymbolKind.Parameter);
        }

        private static void AnalyzeParameter(SymbolAnalysisContext symbolContext, INamedTypeSymbol valuesType)
        {
            IParameterSymbol? parameterSymbol = (IParameterSymbol)symbolContext.Symbol;
            ImmutableArray<AttributeData> attributes = parameterSymbol.GetAttributes();
            if (attributes.Length == 0)
            {
                return;
            }

            foreach (AttributeData attribute in attributes.Where(x => x.ApplicationSyntaxReference != null
                                                       && SymbolEqualityComparer.Default.Equals(x.AttributeClass, valuesType)))
            {
                AnalyzeAttribute(symbolContext, parameterSymbol, attribute);
            }
        }

        private static void AnalyzeAttribute(
            SymbolAnalysisContext symbolContext,
            IParameterSymbol parameterSymbol,
            AttributeData attribute)
        {
            symbolContext.CancellationToken.ThrowIfCancellationRequested();

            ImmutableArray<TypedConstant> attributePositionalArguments = attribute.ConstructorArguments.AdjustArguments();
            TypedConstant? resolvedGeneric = null;

            for (int index = 0; index < attributePositionalArguments.Length; index++)
            {
                AnalyzeArgument(symbolContext, parameterSymbol, attribute, attributePositionalArguments, index, ref resolvedGeneric);
            }
        }

        private static void AnalyzeArgument(
            SymbolAnalysisContext symbolContext,
            IParameterSymbol parameterSymbol,
            AttributeData attribute,
            ImmutableArray<TypedConstant> attributePositionalArguments,
            int index,
            ref TypedConstant? resolvedGeneric)
        {
            TypedConstant constructorArgument = attributePositionalArguments[index];

            // If the compiler detects an illegal constant, we shouldn't check it.
            // Unfortunately the constant 'null' is marked as Error with a null type.
            if (constructorArgument.Kind == TypedConstantKind.Error && constructorArgument.Type != null)
            {
                return;
            }

            ExpressionSyntax? argumentSyntax = attribute.GetAdjustedArgumentSyntax(index,
                                                                     attributePositionalArguments,
                                                                     symbolContext.CancellationToken);
            if (argumentSyntax == null)
            {
                return;
            }

            bool usesNullForgivessOperator = argumentSyntax.IsSuppressNullableWarning();

            bool argumentTypeMatchesParameterType = constructorArgument.CanAssignTo(parameterSymbol.Type,
                                                                                   symbolContext.Compilation,
                                                                                   allowImplicitConversion: true,
                                                                                   allowEnumToUnderlyingTypeConversion: true,
                                                                                   suppressNullableWarning: usesNullForgivessOperator);
            if (argumentTypeMatchesParameterType)
            {
                if (parameterSymbol.Type.TypeKind != TypeKind.TypeParameter)
                {
                    return;
                }

                if (resolvedGeneric == null)
                {
                    // Remember first non-null argument to compare others to.
                    if (constructorArgument.Type != null)
                    {
                        resolvedGeneric = constructorArgument;
                    }

                    return;
                }

                if (AreGenericArgumentsCompatible(constructorArgument, resolvedGeneric.Value, symbolContext.Compilation, usesNullForgivessOperator))
                {
                    return;
                }
            }

            Diagnostic diagnostic = Diagnostic.Create(parameterTypeMismatch,
                                                      argumentSyntax.GetLocation(),
                                                      index,
                                                      GetTypeDisplayName(constructorArgument.Type),
                                                      parameterSymbol.Name,
                                                      parameterSymbol.Type);
            symbolContext.ReportDiagnostic(diagnostic);
        }

        private static bool AreGenericArgumentsCompatible(
            TypedConstant constructorArgument,
            TypedConstant resolvedGeneric,
            Compilation compilation,
            bool usesNullForgivessOperator)
        {
            ITypeSymbol? resolvedType = resolvedGeneric.Type;
            if (resolvedType == null)
            {
                return false;
            }

            // The arguments must also be compatible with first matched class.
            // In case the first one is 'int' and the next one 'double' check reverse match as well.
            return constructorArgument.CanAssignTo(resolvedType,
                                                   compilation,
                                                   allowImplicitConversion: true,
                                                   allowEnumToUnderlyingTypeConversion: true,
                                                   suppressNullableWarning: usesNullForgivessOperator)
                || (constructorArgument.Type != null
                    && resolvedGeneric.CanAssignTo(constructorArgument.Type,
                                                   compilation,
                                                   allowImplicitConversion: true,
                                                   allowEnumToUnderlyingTypeConversion: true,
                                                   suppressNullableWarning: false /* resolvedGeneric has non-null value */));
        }

        private static string GetTypeDisplayName(ITypeSymbol? type)
        {
            if (type == null)
            {
                return "<null>";
            }

            return type.ToDisplayString();
        }
    }
}
