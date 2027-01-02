// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0029: report reflection that bypasses accessibility. Calling reflection APIs with BindingFlags.NonPublic, or
    /// Activator.CreateInstance with the non-public flag, reaches members that were not meant to be used from outside.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ReflectionAccessibilityAnalyzer : DiagnosticAnalyzer
    {

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0029.md";

        private static readonly ImmutableHashSet<string> ReflectionNames = ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "GetField",
            "GetFields",
            "GetMethod",
            "GetMethods",
            "GetProperty",
            "GetProperties",
            "GetMember",
            "GetMembers",
            "GetConstructor",
            "GetConstructors",
            "GetEvent",
            "GetEvents",
            "GetNestedType",
            "GetNestedTypes",
            "InvokeMember");

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule29,
            title: "Reflection bypasses accessibility",
            messageFormat: "Reflection bypasses accessibility here. Make the member accessible or use a public API.",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Reflection that requests non-public members bypasses accessibility. Make the member accessible or use a public API instead.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the invocation analysis.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
        }

        private static void AnalyzeInvocation(OperationAnalysisContext context)
        {
            IInvocationOperation invocation = (IInvocationOperation)context.Operation;
            if (GeneratedCode.IsGenerated(invocation.Syntax.SyntaxTree))
            {
                return;
            }

            IMethodSymbol method = invocation.TargetMethod;
            INamedTypeSymbol? containingType = method.ContainingType;
            if (containingType == null)
            {
                return;
            }

            string typeName = containingType.ToDisplayString();
            string methodName = method.Name;

            if (string.Equals(typeName, "System.Activator", StringComparison.Ordinal)
                && string.Equals(methodName, "CreateInstance", StringComparison.Ordinal))
            {
                if (HasNonPublicActivatorCall(invocation))
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rule, invocation.Syntax.GetLocation()));
                }

                return;
            }

            if (!string.Equals(typeName, "System.Type", StringComparison.Ordinal)
                && !string.Equals(typeName, "System.Reflection.TypeInfo", StringComparison.Ordinal))
            {
                return;
            }

            if (!ReflectionNames.Contains(methodName))
            {
                return;
            }

            if (HasNonPublicBindingFlagsArgument(invocation))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, invocation.Syntax.GetLocation()));
            }
        }

        private static bool HasNonPublicActivatorCall(IInvocationOperation invocation)
        {
            bool hasTypeArgument = false;
            bool hasTrueNonPublic = false;
            ImmutableArray<IArgumentOperation>.Enumerator enumerator = invocation.Arguments.GetEnumerator();
            while (enumerator.MoveNext())
            {
                ITypeSymbol? argumentType = enumerator.Current.Value.Type;
                if (argumentType == null)
                {
                    continue;
                }

                if (string.Equals(argumentType.ToDisplayString(), "System.Type", StringComparison.Ordinal))
                {
                    hasTypeArgument = true;
                }
                else if (argumentType.SpecialType == SpecialType.System_Boolean)
                {
                    Optional<object?> constant = enumerator.Current.Value.ConstantValue;
                    if (constant.HasValue && constant.Value is bool value && value)
                    {
                        hasTrueNonPublic = true;
                    }
                }
            }

            return hasTypeArgument && hasTrueNonPublic;
        }

        private static bool HasNonPublicBindingFlagsArgument(IInvocationOperation invocation)
        {
            ImmutableArray<IArgumentOperation>.Enumerator enumerator = invocation.Arguments.GetEnumerator();
            while (enumerator.MoveNext())
            {
                if (IsNonPublicBindingFlagsArgument(enumerator.Current))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNonPublicBindingFlagsArgument(IArgumentOperation argument)
        {
            ITypeSymbol? argumentType = argument.Value.Type;
            if (argumentType == null)
            {
                return false;
            }

            if (!string.Equals(argumentType.ToDisplayString(), "System.Reflection.BindingFlags", StringComparison.Ordinal))
            {
                return false;
            }

            Optional<object?> constant = argument.Value.ConstantValue;
            if (!constant.HasValue || constant.Value == null)
            {
                return false;
            }

            return IsNonPublicBindingFlags(constant.Value);
        }

        private static bool IsNonPublicBindingFlags(object value)
        {
            // BindingFlags.NonPublic == 32
            long numeric = System.Convert.ToInt64(value);
            long nonPublic = 32L;
            return (numeric & nonPublic) == nonPublic;
        }
    }
}
