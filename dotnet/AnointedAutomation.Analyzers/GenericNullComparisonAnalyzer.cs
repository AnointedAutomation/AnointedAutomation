// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0030: report a comparison of an unconstrained generic to null. When a type parameter may be a value type,
    /// comparing it to null is always false for value types and can hide a bug.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class GenericNullComparisonAnalyzer : DiagnosticAnalyzer
    {

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0030.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule30,
            title: "Unconstrained generic compared to null",
            messageFormat: "'{0}' may be a value type; comparing it to null is always false for value types. Use EqualityComparer<{0}>.Default or add a class constraint.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Comparing an unconstrained type parameter to null is always false when the type argument is a value type. Use EqualityComparer<T>.Default or constrain the type parameter.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the comparison analyses.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterOperationAction(AnalyzeBinary, OperationKind.Binary);
            context.RegisterOperationAction(AnalyzeIsPattern, OperationKind.IsPattern);
        }

        private static void AnalyzeBinary(OperationAnalysisContext context)
        {
            IBinaryOperation binary = (IBinaryOperation)context.Operation;
            if (binary.OperatorKind != BinaryOperatorKind.Equals && binary.OperatorKind != BinaryOperatorKind.NotEquals)
            {
                return;
            }

            if (GeneratedCode.IsGenerated(binary.Syntax.SyntaxTree))
            {
                return;
            }

            ITypeParameterSymbol? typeParameter = null;
            if (IsNullConstant(binary.RightOperand))
            {
                typeParameter = GetUnconstrainedTypeParameter(binary.LeftOperand);
            }
            else if (IsNullConstant(binary.LeftOperand))
            {
                typeParameter = GetUnconstrainedTypeParameter(binary.RightOperand);
            }

            if (typeParameter == null)
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, binary.Syntax.GetLocation(), typeParameter.Name));
        }

        private static void AnalyzeIsPattern(OperationAnalysisContext context)
        {
            IIsPatternOperation isPattern = (IIsPatternOperation)context.Operation;
            if (GeneratedCode.IsGenerated(isPattern.Syntax.SyntaxTree))
            {
                return;
            }

            if (!IsNullPattern(isPattern.Pattern))
            {
                return;
            }

            ITypeParameterSymbol? typeParameter = GetUnconstrainedTypeParameter(isPattern.Value);
            if (typeParameter == null)
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, isPattern.Syntax.GetLocation(), typeParameter.Name));
        }

        private static ITypeParameterSymbol? GetUnconstrainedTypeParameter(IOperation operation)
        {
            IOperation current = operation;
            while (current is IConversionOperation conversion)
            {
                ITypeSymbol? operandType = conversion.Operand.Type;
                if (operandType is ITypeParameterSymbol convertedTypeParameter && IsUnconstrained(convertedTypeParameter))
                {
                    return convertedTypeParameter;
                }

                current = conversion.Operand;
            }

            ITypeSymbol? type = current.Type;
            if (type is ITypeParameterSymbol typeParameter && IsUnconstrained(typeParameter))
            {
                return typeParameter;
            }

            return null;
        }

        private static bool IsNullConstant(IOperation operation)
        {
            IOperation current = operation;
            while (current is IConversionOperation conversion)
            {
                Optional<object?> convertedConstant = current.ConstantValue;
                if (convertedConstant.HasValue && convertedConstant.Value == null)
                {
                    return true;
                }

                current = conversion.Operand;
            }

            Optional<object?> constant = current.ConstantValue;
            return constant.HasValue && constant.Value == null;
        }

        private static bool IsNullPattern(IPatternOperation pattern)
        {
            if (pattern is IConstantPatternOperation constantPattern)
            {
                return IsNullConstant(constantPattern.Value);
            }

            return false;
        }

        private static bool IsUnconstrained(ITypeParameterSymbol typeParameter)
        {
            if (typeParameter.HasReferenceTypeConstraint)
            {
                return false;
            }

            if (typeParameter.HasValueTypeConstraint)
            {
                return false;
            }

            if (typeParameter.HasUnmanagedTypeConstraint)
            {
                return false;
            }

            foreach (ITypeSymbol constraintType in typeParameter.ConstraintTypes)
            {
                if (constraintType.TypeKind == TypeKind.Class || constraintType.TypeKind == TypeKind.Delegate || constraintType.TypeKind == TypeKind.Array)
                {
                    return false;
                }

                if (constraintType is ITypeParameterSymbol typeConstraint && !CanBeValueType(typeConstraint))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool CanBeValueType(ITypeParameterSymbol typeParameter)
        {
            if (typeParameter.HasReferenceTypeConstraint)
            {
                return false;
            }

            if (typeParameter.HasValueTypeConstraint)
            {
                return true;
            }

            foreach (ITypeSymbol constraintType in typeParameter.ConstraintTypes)
            {
                if (constraintType.TypeKind == TypeKind.Class || constraintType.TypeKind == TypeKind.Delegate || constraintType.TypeKind == TypeKind.Array)
                {
                    return false;
                }

                if (constraintType is ITypeParameterSymbol nested && !CanBeValueType(nested))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
