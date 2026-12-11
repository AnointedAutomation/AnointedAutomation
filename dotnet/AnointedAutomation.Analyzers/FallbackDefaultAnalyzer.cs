// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0004: report a fallback default (<c>??</c>, <c>??=</c>, <c>?.</c>). A missing value stops the code with a
    /// clear error (<c>x ?? throw ...</c>) instead of being replaced by something that looks valid.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class FallbackDefaultAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// Whether a statement-level delegate or event invocation such as <c>Changed?.Invoke(this, e)</c> is allowed.
        /// Default <c>true</c>.
        /// </summary>
        public const string AllowDelegateInvokeKey = "aa0004.allow_delegate_invoke";

        /// <summary>
        /// Whether <c>x ??= Create()</c> (lazy initialization) is allowed. Default <c>false</c>.
        /// </summary>
        public const string AllowNullCoalescingAssignmentKey = "aa0004.allow_null_coalescing_assignment";

        /// <summary>
        /// Whether test projects are exempt. Default <c>false</c>; a project sets it per folder in .editorconfig.
        /// </summary>
        public const string AllowInTestsKey = "aa0004.allow_in_tests";

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0004.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule4,
            title: "Do not hide a missing value with a fallback default",
            messageFormat: "Do not hide a missing value with a default; fail fast",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A '??', '??=' or '?.' fallback turns a missing value into a value that looks valid, so the failure moves somewhere else. Write 'x ?? throw ...' or check for null and fail where the value is missing.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers the three operator forms.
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

                startContext.RegisterOperationAction(
                    operationContext => Analyze(operationContext, reader, testProject),
                    OperationKind.Coalesce,
                    OperationKind.CoalesceAssignment,
                    OperationKind.ConditionalAccess);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        /// <summary>
        /// Decides whether a conditional access is a statement-level delegate or event invocation such as
        /// <c>Changed?.Invoke(this, e)</c>, which is the idiom for raising an event rather than a fallback.
        /// </summary>
        /// <param name="operation">The conditional access operation.</param>
        /// <returns>True when the operation is a statement-level delegate invocation, which is compliant.</returns>
        internal static bool IsStatementDelegateInvoke(IConditionalAccessOperation operation)
        {
            // The receiver is Operation; the call after '?.' is WhenNotNull.
            if (!(operation.WhenNotNull is IInvocationOperation invocation))
            {
                return false;
            }

            if (invocation.TargetMethod.MethodKind != MethodKind.DelegateInvoke)
            {
                return false;
            }

            return operation.Parent is IExpressionStatementOperation;
        }

        private static void Analyze(OperationAnalysisContext context, AnalyzerOptionsReader reader, bool testProject)
        {
            IOperation operation = context.Operation;
            SyntaxTree tree = operation.Syntax.SyntaxTree;
            if (GeneratedCode.IsGenerated(tree))
            {
                return;
            }

            if (testProject && reader.GetBool(tree, AllowInTestsKey, defaultValue: false))
            {
                return;
            }

            switch (operation)
            {
                case ICoalesceOperation coalesce:
                    if (IsThrowExpression(coalesce.WhenNull))
                    {
                        return;
                    }

                    Report(context, OperatorLocation(coalesce.Syntax));
                    return;
                case ICoalesceAssignmentOperation assignment:
                    if (reader.GetBool(tree, AllowNullCoalescingAssignmentKey, defaultValue: false))
                    {
                        return;
                    }

                    Report(context, OperatorLocation(assignment.Syntax));
                    return;
                case IConditionalAccessOperation access:
                    if (reader.GetBool(tree, AllowDelegateInvokeKey, defaultValue: true)
                        && IsStatementDelegateInvoke(access))
                    {
                        return;
                    }

                    Report(context, OperatorLocation(access.Syntax));
                    return;
                default:
                    return;
            }
        }

        private static bool IsThrowExpression(IOperation operation)
        {
            IOperation current = operation;
            while (current is IConversionOperation conversion)
            {
                current = conversion.Operand;
            }

            return current is IThrowOperation;
        }

        private static Location OperatorLocation(SyntaxNode syntax)
        {
            switch (syntax)
            {
                case BinaryExpressionSyntax binary:
                    return binary.OperatorToken.GetLocation();
                case AssignmentExpressionSyntax assignment:
                    return assignment.OperatorToken.GetLocation();
                case ConditionalAccessExpressionSyntax access:
                    // The operator is the '?' of '?.' or '?['; the token location keeps the span exact for both.
                    return access.OperatorToken.GetLocation();
                default:
                    return syntax.GetLocation();
            }
        }

        private static void Report(OperationAnalysisContext context, Location location)
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, location));
        }
    }
}
