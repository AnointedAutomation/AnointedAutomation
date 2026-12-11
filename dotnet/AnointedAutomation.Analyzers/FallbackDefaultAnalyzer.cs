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
        /// Gets the descriptor this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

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

        private static void Analyze(OperationAnalysisContext context, AnalyzerOptionsReader reader, bool testProject)
        {
            IOperation operation = context.Operation;
            if (GeneratedCode.IsGenerated(operation.Syntax.SyntaxTree))
            {
                return;
            }

            if (testProject && reader.GetBool(operation.Syntax.SyntaxTree, AllowInTestsKey, defaultValue: false))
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

                    Report(context, coalesce.Syntax);
                    return;
                case ICoalesceAssignmentOperation assignment:
                    if (reader.GetBool(assignment.Syntax.SyntaxTree, AllowNullCoalescingAssignmentKey, defaultValue: false))
                    {
                        return;
                    }

                    Report(context, assignment.Syntax);
                    return;
                case IConditionalAccessOperation access:
                    if (reader.GetBool(access.Syntax.SyntaxTree, AllowDelegateInvokeKey, defaultValue: true)
                        && IsStatementLevelDelegateInvoke(access))
                    {
                        return;
                    }

                    Report(context, access.Syntax);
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

        private static bool IsStatementLevelDelegateInvoke(IConditionalAccessOperation access)
        {
            // The receiver is Operation; the call after '?.' is WhenNotNull.
            IInvocationOperation? invocation = FindInvocation(access.WhenNotNull);
            if (invocation == null)
            {
                return false;
            }

            if (invocation.TargetMethod.MethodKind != MethodKind.DelegateInvoke)
            {
                return false;
            }

            return access.Parent is IExpressionStatementOperation;
        }

        private static IInvocationOperation? FindInvocation(IOperation operation)
        {
            if (operation is IInvocationOperation invocation)
            {
                return invocation;
            }

            if (operation is IBlockOperation block && block.Operations.Length == 1)
            {
                return FindInvocation(block.Operations[0]);
            }

            return null;
        }

        private static void Report(OperationAnalysisContext context, SyntaxNode syntax)
        {
            Location location = syntax.GetLocation();
            switch (syntax)
            {
                case BinaryExpressionSyntax binary:
                    location = binary.OperatorToken.GetLocation();
                    break;
                case AssignmentExpressionSyntax assignment:
                    location = assignment.OperatorToken.GetLocation();
                    break;
                case ConditionalAccessExpressionSyntax access:
                    // The operator is two tokens ('?' and '.'); report the pair a reader recognizes.
                    SyntaxToken token = access.OperatorToken;
                    location = Location.Create(
                        access.SyntaxTree,
                        Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(token.SpanStart, token.Span.End + 1));
                    break;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, location));
        }
    }
}
