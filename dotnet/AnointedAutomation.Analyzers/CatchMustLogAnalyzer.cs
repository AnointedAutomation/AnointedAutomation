// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0005: report a catch that neither logs at Warning or higher nor rethrows. A failure that is handled silently
    /// leaves nothing to act on.
    /// </summary>
    /// <remarks>
    /// The analyzer understands the compliant shapes the regex reference could not: rethrows that keep the inner
    /// exception, typed-result returns that carry the exception to the caller, delegation to a logging helper, CLI
    /// stderr in a configured assembly, and the no-oracle catches in the cryptography library.
    /// </remarks>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class CatchMustLogAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>
        /// The logger methods that count, as a <c>;</c> list of <c>Namespace.Type.Method</c> entries. A matched method
        /// that has a <c>Microsoft.Extensions.Logging.LogLevel</c> parameter counts only when that level is Warning or
        /// higher; the parameter is found by its type. Unset means the built-in default list.
        /// </summary>
        public const string LoggerMethodsKey = "aa0005.logger_methods";

        /// <summary>
        /// How deep a call to a helper in the same compilation is followed. Default <c>2</c>, allowed 0 to 5.
        /// </summary>
        public const string MaxDelegationDepthKey = "aa0005.max_delegation_depth";

        /// <summary>
        /// Helper methods in other assemblies that log or rethrow, as a <c>;</c> list of <c>Namespace.Type.Method</c>.
        /// Empty by default.
        /// </summary>
        public const string LoggingHelpersKey = "aa0005.logging_helpers";

        /// <summary>
        /// Assembly name globs (for example <c>*.Cli</c>) where <c>Console.Error</c> output counts as logging. Empty by
        /// default.
        /// </summary>
        public const string StderrAssembliesKey = "aa0005.stderr_assemblies";

        /// <summary>
        /// Namespace prefixes (for example <c>AnointedAutomation.Cryptography</c>) where a catch that returns a constant
        /// without touching the exception counts: logging the reason would create a decryption oracle. Empty by default.
        /// </summary>
        public const string NoOracleNamespacesKey = "aa0005.no_oracle_namespaces";

        /// <summary>
        /// Whether the caught exception may flow into a return value, a member assignment or an out/ref argument
        /// instead of a log. Default <c>true</c>.
        /// </summary>
        public const string AllowExceptionFlowToResultKey = "aa0005.allow_exception_flow_to_result";

        /// <summary>
        /// Exception types a catch may ignore, as a <c>;</c> list of fully qualified names. Empty by default.
        /// </summary>
        public const string IgnoredExceptionTypesKey = "aa0005.ignored_exception_types";

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0005.md";

        private static readonly string[] DefaultLoggerMethods =
        {
            "AnointedAutomation.Optimization.Logging.LogMessage.Warning",
            "AnointedAutomation.Optimization.Logging.LogMessage.Error",
            "AnointedAutomation.Optimization.Logging.LogMessage.Critical",
            "Microsoft.Extensions.Logging.LoggerExtensions.LogWarning",
            "Microsoft.Extensions.Logging.LoggerExtensions.LogError",
            "Microsoft.Extensions.Logging.LoggerExtensions.LogCritical",
            "Microsoft.Extensions.Logging.ILogger.Log"
        };

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule5,
            title: "Log the exception at Warning or higher, or rethrow it",
            messageFormat: "Log the exception at Warning or higher, or rethrow it",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A catch that neither logs at Warning or higher nor rethrows removes the evidence of the failure. A typed-result return, a delegation to a logging helper, CLI stderr and a no-oracle catch are compliant and are not reported.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers the catch clause, with one parsed option set per compilation.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterOperationAction(
                    operationContext => Analyze(operationContext, reader),
                    OperationKind.CatchClause);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        private static void Analyze(OperationAnalysisContext context, AnalyzerOptionsReader reader)
        {
            ICatchClauseOperation clause = (ICatchClauseOperation)context.Operation;
            if (GeneratedCode.IsGenerated(clause.Syntax.SyntaxTree))
            {
                return;
            }

            if (clause.Syntax is CatchClauseSyntax syntax && CatchClauses.IsEmpty(syntax))
            {
                // AA0006 owns an empty catch, so one break reports one diagnostic.
                return;
            }

            Settings settings = Settings.Read(reader, clause.Syntax.SyntaxTree, context.ContainingSymbol, context.Compilation);
            if (IsIgnored(clause, settings))
            {
                return;
            }

            if (Complies(clause, settings, settings.MaxDelegationDepth))
            {
                return;
            }

            Location location = clause.Syntax.GetLocation();
            if (clause.Syntax is CatchClauseSyntax catchSyntax)
            {
                location = catchSyntax.CatchKeyword.GetLocation();
            }

            context.ReportDiagnostic(Diagnostic.Create(Rule, location));
        }

        private static bool IsIgnored(ICatchClauseOperation clause, Settings settings)
        {
            string caughtType = clause.ExceptionType.ToDisplayString();
            foreach (string entry in settings.IgnoredExceptionTypes)
            {
                if (string.Equals(entry, caughtType, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Complies(ICatchClauseOperation clause, Settings settings, int depth)
        {
            if (clause.Filter != null && HasLogInvocation(clause.Filter, settings))
            {
                return true;
            }

            if (IsNoOracleCatch(clause, settings))
            {
                return true;
            }

            if (BodyQualifies(clause.Handler, settings))
            {
                return true;
            }

            ISymbol? local = CaughtLocal(clause);

            if (ContainsRethrow(clause.Handler, local))
            {
                return true;
            }

            if (settings.AllowExceptionFlowToResult && FlowsToResult(clause.Handler, local))
            {
                return true;
            }

            if (IsStderrWrite(clause.Handler, settings))
            {
                return true;
            }

            if (DelegatesToLogger(clause.Handler, local, settings, depth))
            {
                return true;
            }

            return false;
        }

        private static bool BodyQualifies(IOperation handler, Settings settings)
        {
            if (handler is IBlockOperation block)
            {
                foreach (IOperation statement in block.Operations)
                {
                    if (StatementQualifies(statement, settings))
                    {
                        return true;
                    }
                }

                return false;
            }

            return StatementQualifies(handler, settings);
        }

        private static bool StatementQualifies(IOperation statement, Settings settings)
        {
            switch (statement)
            {
                case IAnonymousFunctionOperation _:
                case ILocalFunctionOperation _:
                case ILoopOperation _:
                    return false;
                case IConditionalOperation ifStatement:
                    if (ifStatement.WhenFalse == null)
                    {
                        return false;
                    }

                    return BodyQualifies(ifStatement.WhenTrue, settings) && BodyQualifies(ifStatement.WhenFalse, settings);
                case ISwitchOperation switchStatement:
                {
                    if (!HasDefaultCase(switchStatement))
                    {
                        // A value no case matches would leave the catch silent, so a switch without a default proves
                        // nothing about the paths it does not name.
                        return false;
                    }

                    foreach (ISwitchCaseOperation section in switchStatement.Cases)
                    {
                        bool sectionQualifies = false;
                        foreach (IOperation operation in section.Body)
                        {
                            // A case is a branch like an if branch, so one log inside a single if does not count.
                            if (BodyQualifies(operation, settings))
                            {
                                sectionQualifies = true;
                                break;
                            }
                        }

                        if (!sectionQualifies)
                        {
                            return false;
                        }
                    }

                    return true;
                }

                default:
                    return HasLogInvocation(statement, settings);
            }
        }

        private static bool HasDefaultCase(ISwitchOperation switchStatement)
        {
            foreach (ISwitchCaseOperation section in switchStatement.Cases)
            {
                foreach (ICaseClauseOperation clause in section.Clauses)
                {
                    if (clause is IDefaultCaseClauseOperation)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool HasLogInvocation(IOperation operation, Settings settings)
        {
            if (operation is IAnonymousFunctionOperation || operation is ILocalFunctionOperation || operation is ILoopOperation)
            {
                return false;
            }

            if (operation is IInvocationOperation invocation && IsLoggerCall(invocation, settings))
            {
                return true;
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                if (HasLogInvocation(child, settings))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLoggerCall(IInvocationOperation invocation, Settings settings)
        {
            IMethodSymbol target = invocation.TargetMethod;
            foreach (LoggerEntry entry in settings.LoggerMethods)
            {
                if (!string.Equals(entry.MethodName, target.Name, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!MatchesType(target.ContainingType, entry.TypeName))
                {
                    continue;
                }

                IParameterSymbol? level = LevelParameter(target);
                if (level == null)
                {
                    return true;
                }

                foreach (IArgumentOperation argument in invocation.Arguments)
                {
                    if (argument.Parameter != null && SymbolEqualityComparer.Default.Equals(argument.Parameter, level))
                    {
                        return IsWarningOrHigher(argument.Value);
                    }
                }

                // The level argument took its default value, so there is nothing to judge.
                return true;
            }

            return false;
        }

        private static IParameterSymbol? LevelParameter(IMethodSymbol method)
        {
            foreach (IParameterSymbol parameter in method.Parameters)
            {
                if (string.Equals(parameter.Type.ToDisplayString(), "Microsoft.Extensions.Logging.LogLevel", StringComparison.Ordinal))
                {
                    return parameter;
                }
            }

            return null;
        }

        private static bool MatchesType(INamedTypeSymbol? type, string expected)
        {
            if (type == null)
            {
                return false;
            }

            if (string.Equals(type.ToDisplayString(), expected, StringComparison.Ordinal))
            {
                return true;
            }

            foreach (INamedTypeSymbol implemented in type.AllInterfaces)
            {
                if (string.Equals(implemented.ToDisplayString(), expected, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsWarningOrHigher(IOperation value)
        {
            IOperation current = value;
            while (current is IConversionOperation conversion)
            {
                current = conversion.Operand;
            }

            if (current is IFieldReferenceOperation field && field.Member.ContainingType != null
                && string.Equals(field.Member.ContainingType.ToDisplayString(), "Microsoft.Extensions.Logging.LogLevel", StringComparison.Ordinal))
            {
                return string.Equals(field.Member.Name, "Warning", StringComparison.Ordinal)
                    || string.Equals(field.Member.Name, "Error", StringComparison.Ordinal)
                    || string.Equals(field.Member.Name, "Critical", StringComparison.Ordinal);
            }

            if (!current.ConstantValue.HasValue)
            {
                // A level computed at run time cannot be judged; treat it as compliant and document that.
                return true;
            }

            if (current.ConstantValue.Value is int level)
            {
                // Microsoft.Extensions.Logging.LogLevel: Trace 0, Debug 1, Information 2, Warning 3, Error 4, Critical 5, None 6.
                return level >= 3 && level <= 5;
            }

            return false;
        }

        private static ISymbol? CaughtLocal(ICatchClauseOperation clause)
        {
            if (clause.ExceptionDeclarationOrExpression is IVariableDeclaratorOperation declarator)
            {
                return declarator.Symbol;
            }

            return null;
        }

        private static bool ContainsRethrow(IOperation handler, ISymbol? local)
        {
            foreach (IOperation operation in Descendants(handler))
            {
                if (!(operation is IThrowOperation thrown))
                {
                    continue;
                }

                if (thrown.Exception == null)
                {
                    return true;
                }

                if (local == null)
                {
                    continue;
                }

                // The compiler converts the thrown expression to System.Exception, so unwrap before inspecting it.
                IOperation thrownValue = thrown.Exception;
                while (thrownValue is IConversionOperation conversion)
                {
                    thrownValue = conversion.Operand;
                }

                if (IsCaughtException(thrownValue, local))
                {
                    return true;
                }

                // Wrapping preserves the cause only when the caught exception itself is a constructor argument. A new
                // exception built from ex.Message or ex.ToString() carries no inner exception.
                if (thrownValue is IObjectCreationOperation creation)
                {
                    foreach (IArgumentOperation argument in creation.Arguments)
                    {
                        if (IsCaughtException(argument.Value, local))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool IsCaughtException(IOperation operation, ISymbol local)
        {
            if (operation is IConversionOperation conversion)
            {
                return IsCaughtException(conversion.Operand, local);
            }

            return IsReferenceTo(operation, local);
        }

        private static bool FlowsToResult(IOperation handler, ISymbol? local)
        {
            if (local == null)
            {
                return false;
            }

            foreach (IOperation operation in Descendants(handler))
            {
                if (IsReferenceTo(operation, local) && ReachesResult(operation))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ReachesResult(IOperation reference)
        {
            IOperation? current = reference;
            while (current != null)
            {
                IOperation? parent = current.Parent;
                if (parent == null)
                {
                    return false;
                }

                if (parent is IReturnOperation)
                {
                    return true;
                }

                if (parent is IAssignmentOperation assignment && assignment.Value == current)
                {
                    if (assignment.Target is IFieldReferenceOperation || assignment.Target is IPropertyReferenceOperation)
                    {
                        return true;
                    }
                }

                if (parent is IArgumentOperation argument && argument.Parameter != null)
                {
                    if (argument.Parameter.RefKind == RefKind.Out || argument.Parameter.RefKind == RefKind.Ref)
                    {
                        return true;
                    }
                }

                if (parent is IAnonymousFunctionOperation || parent is ILocalFunctionOperation)
                {
                    return false;
                }

                if (parent is IExpressionStatementOperation)
                {
                    return false;
                }

                current = parent;
            }

            return false;
        }

        private static bool IsStderrWrite(IOperation handler, Settings settings)
        {
            if (settings.StderrAssemblies.IsEmpty || settings.AssemblyName == null)
            {
                return false;
            }

            bool matches = false;
            foreach (string glob in settings.StderrAssemblies)
            {
                if (GlobMatches(glob, settings.AssemblyName))
                {
                    matches = true;
                    break;
                }
            }

            if (!matches)
            {
                return false;
            }

            foreach (IOperation operation in Descendants(handler))
            {
                if (operation is IInvocationOperation invocation && ReferencesConsoleError(invocation.Instance))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ReferencesConsoleError(IOperation? operation)
        {
            if (operation == null)
            {
                return false;
            }

            if (operation is IPropertyReferenceOperation property
                && string.Equals(property.Member.Name, "Error", StringComparison.Ordinal)
                && property.Member.ContainingType != null
                && string.Equals(property.Member.ContainingType.ToDisplayString(), "System.Console", StringComparison.Ordinal))
            {
                return true;
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                if (ReferencesConsoleError(child))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNoOracleCatch(ICatchClauseOperation clause, Settings settings)
        {
            if (settings.NoOracleNamespaces.IsEmpty || settings.NamespaceName == null)
            {
                return false;
            }

            bool matches = false;
            foreach (string prefix in settings.NoOracleNamespaces)
            {
                if (settings.NamespaceName.StartsWith(prefix, StringComparison.Ordinal))
                {
                    matches = true;
                    break;
                }
            }

            if (!matches)
            {
                return false;
            }

            ISymbol? caught = CaughtLocal(clause);
            if (caught != null && References(clause.Handler, caught))
            {
                return false;
            }

            bool any = false;
            if (clause.Handler is IBlockOperation block)
            {
                foreach (IOperation statement in block.Operations)
                {
                    any = true;
                    if (!IsConstantsOnly(statement))
                    {
                        return false;
                    }
                }

                return any;
            }

            return false;
        }

        private static bool IsConstantsOnly(IOperation statement)
        {
            if (statement is IReturnOperation returned)
            {
                if (returned.ReturnedValue == null)
                {
                    return true;
                }

                return returned.ReturnedValue is IDefaultValueOperation || returned.ReturnedValue.ConstantValue.HasValue;
            }

            if (statement is IThrowOperation thrown && thrown.Exception is IObjectCreationOperation creation)
            {
                foreach (IArgumentOperation argument in creation.Arguments)
                {
                    if (!argument.Value.ConstantValue.HasValue)
                    {
                        return false;
                    }
                }

                return true;
            }

            return false;
        }

        private static bool DelegatesToLogger(IOperation handler, ISymbol? local, Settings settings, int depth)
        {
            if (local == null)
            {
                return false;
            }

            foreach (IOperation operation in Descendants(handler))
            {
                if (!(operation is IInvocationOperation invocation))
                {
                    continue;
                }

                bool passesException = false;
                foreach (IArgumentOperation argument in invocation.Arguments)
                {
                    if (References(argument.Value, local))
                    {
                        passesException = true;
                        break;
                    }
                }

                if (!passesException)
                {
                    continue;
                }

                IMethodSymbol method = invocation.TargetMethod;
                if (MatchesHelper(method, settings))
                {
                    return true;
                }

                if (depth <= 0)
                {
                    continue;
                }

                if (method.ContainingAssembly == null
                    || !SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, settings.Compilation.Assembly))
                {
                    continue;
                }

                if (MethodBodyComplies(method, settings, depth - 1))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool MatchesHelper(IMethodSymbol method, Settings settings)
        {
            string name = method.ContainingType == null
                ? method.Name
                : method.ContainingType.ToDisplayString() + "." + method.Name;

            foreach (string helper in settings.LoggingHelpers)
            {
                if (string.Equals(helper, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool MethodBodyComplies(IMethodSymbol method, Settings settings, int depth)
        {
            ISymbol? exceptionSymbol = null;
            foreach (IParameterSymbol parameter in method.Parameters)
            {
                if (DerivesFromException(parameter.Type))
                {
                    exceptionSymbol = parameter;
                    break;
                }
            }

            if (exceptionSymbol == null)
            {
                return false;
            }

            foreach (SyntaxReference reference in method.DeclaringSyntaxReferences)
            {
                // Reading a helper's body needs that tree's semantic model. RS1030 discourages the call; it is made
                // once per delegate candidate, which is rare, and only for a method in the same compilation.
#pragma warning disable RS1030
                SyntaxNode node = reference.GetSyntax();
                SemanticModel model = settings.Compilation.GetSemanticModel(node.SyntaxTree);
#pragma warning restore RS1030
                SyntaxNode? bodyNode = null;
                if (node is MethodDeclarationSyntax declaration && declaration.Body != null)
                {
                    bodyNode = declaration.Body;
                }
                else if (node is AccessorDeclarationSyntax accessor && accessor.Body != null)
                {
                    bodyNode = accessor.Body;
                }
                else if (node is LocalFunctionStatementSyntax localFunction && localFunction.Body != null)
                {
                    bodyNode = localFunction.Body;
                }

                if (bodyNode == null)
                {
                    continue;
                }

                IOperation? body = model.GetOperation(bodyNode);
                if (body == null)
                {
                    continue;
                }

                if (BodyQualifies(body, settings) || ContainsRethrow(body, exceptionSymbol))
                {
                    return true;
                }

                if (depth > 0 && DelegatesToLogger(body, exceptionSymbol, settings, depth))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool DerivesFromException(ITypeSymbol type)
        {
            ITypeSymbol? current = type;
            while (current != null)
            {
                if (string.Equals(current.ToDisplayString(), "System.Exception", StringComparison.Ordinal))
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }

        private static bool IsReferenceTo(IOperation operation, ISymbol? symbol)
        {
            if (symbol == null)
            {
                return false;
            }

            if (operation is ILocalReferenceOperation local && SymbolEqualityComparer.Default.Equals(local.Local, symbol))
            {
                return true;
            }

            if (operation is IParameterReferenceOperation parameter && SymbolEqualityComparer.Default.Equals(parameter.Parameter, symbol))
            {
                return true;
            }

            return false;
        }

        private static bool References(IOperation operation, ISymbol local)
        {
            if (IsReferenceTo(operation, local))
            {
                return true;
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                if (References(child, local))
                {
                    return true;
                }
            }

            return false;
        }

        private static IEnumerable<IOperation> Descendants(IOperation root)
        {
            foreach (IOperation child in root.ChildOperations)
            {
                yield return child;
                foreach (IOperation descendant in Descendants(child))
                {
                    yield return descendant;
                }
            }
        }

        /// <summary>
        /// Matches an assembly name against a configured glob. <c>*</c> is the only wildcard: a <c>?</c> or any other
        /// character stands for itself, so a glob cannot match by accident. The comparison ignores case.
        /// </summary>
        /// <param name="pattern">The configured glob, for example <c>*.Cli</c>.</param>
        /// <param name="value">The assembly name to match.</param>
        /// <returns>True when the whole assembly name matches the glob.</returns>
        private static bool GlobMatches(string pattern, string value)
        {
            string expression = "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$";
            return Regex.IsMatch(value, expression, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private sealed class Settings
        {
            private Settings(
                AnalyzerOptionsReader reader,
                SyntaxTree tree,
                Compilation compilation,
                string? assemblyName,
                string? namespaceName)
            {
                Reader = reader;
                Tree = tree;
                Compilation = compilation;
                AssemblyName = assemblyName;
                NamespaceName = namespaceName;

                ImmutableArray<string> configured = reader.GetStringList(tree, LoggerMethodsKey);
                ImmutableArray<LoggerEntry>.Builder specs = ImmutableArray.CreateBuilder<LoggerEntry>();
                if (configured.IsEmpty)
                {
                    foreach (string entry in DefaultLoggerMethods)
                    {
                        specs.Add(LoggerEntry.Parse(entry));
                    }
                }
                else
                {
                    foreach (string entry in configured)
                    {
                        specs.Add(LoggerEntry.Parse(entry));
                    }
                }

                LoggerMethods = specs.ToImmutable();
                LoggingHelpers = reader.GetStringList(tree, LoggingHelpersKey);
                StderrAssemblies = reader.GetStringList(tree, StderrAssembliesKey);
                NoOracleNamespaces = reader.GetStringList(tree, NoOracleNamespacesKey);
                IgnoredExceptionTypes = reader.GetStringList(tree, IgnoredExceptionTypesKey);
                AllowExceptionFlowToResult = reader.GetBool(tree, AllowExceptionFlowToResultKey, defaultValue: true);
                MaxDelegationDepth = reader.GetInt(tree, MaxDelegationDepthKey, defaultValue: 2, minimum: 0, maximum: 5);
            }

            internal bool AllowExceptionFlowToResult { get; }

            internal string? AssemblyName { get; }

            internal Compilation Compilation { get; }

            internal ImmutableArray<string> IgnoredExceptionTypes { get; }

            internal ImmutableArray<LoggerEntry> LoggerMethods { get; }

            internal ImmutableArray<string> LoggingHelpers { get; }

            internal int MaxDelegationDepth { get; }

            internal string? NamespaceName { get; }

            internal ImmutableArray<string> NoOracleNamespaces { get; }

            internal AnalyzerOptionsReader Reader { get; }

            internal ImmutableArray<string> StderrAssemblies { get; }

            internal SyntaxTree Tree { get; }

            internal static Settings Read(AnalyzerOptionsReader reader, SyntaxTree tree, ISymbol containingSymbol, Compilation compilation)
            {
                string? namespaceName = containingSymbol.ContainingNamespace == null
                    ? null
                    : containingSymbol.ContainingNamespace.ToDisplayString();

                return new Settings(reader, tree, compilation, compilation.AssemblyName, namespaceName);
            }
        }

        private readonly struct LoggerEntry
        {
            private LoggerEntry(string typeName, string methodName)
            {
                TypeName = typeName;
                MethodName = methodName;
            }

            internal string TypeName { get; }

            internal string MethodName { get; }

            internal static LoggerEntry Parse(string entry)
            {
                string text = entry.Trim();
                int lastDot = text.LastIndexOf('.');
                if (lastDot <= 0)
                {
                    return new LoggerEntry(text, text);
                }

                return new LoggerEntry(text.Substring(0, lastDot), text.Substring(lastDot + 1));
            }
        }
    }
}
