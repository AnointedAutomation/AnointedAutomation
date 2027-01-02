// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from Meziantou.Analyzer MA0158, src/Meziantou.Analyzer/Rules/UseSystemThreadingLockInsteadOfObjectAnalyzer.cs, Copyright (c) Meziantou, licensed under MIT. Modified by Anointed Automation: ported as AA0033.
using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0033: report use of object instead of System.Threading.Lock for thread synchronization.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class UseLockTypeAnalyzer : DiagnosticAnalyzer
    {

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0033.md";

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule31,
            title: "Use System.Threading.Lock instead of object",
            messageFormat: "Use System.Threading.Lock instead of {0}",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Prefer System.Threading.Lock over object for thread synchronization.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <summary>
        /// Registers the analysis.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterCompilationStartAction(compilationContext =>
            {
                INamedTypeSymbol? lockType = compilationContext.Compilation.GetTypeByMetadataName("System.Threading.Lock");
                if (lockType == null)
                {
                    return;
                }

                LanguageVersion languageVersion = compilationContext.Compilation is CSharpCompilation csharpCompilation ? csharpCompilation.LanguageVersion : LanguageVersion.Default;
                if (languageVersion < LanguageVersion.CSharp13)
                {
                    return;
                }

                SymbolLockContext fieldSymbols = new SymbolLockContext(lockType);
                compilationContext.RegisterOperationAction(ctx => fieldSymbols.HandleFieldReference((IFieldReferenceOperation)ctx.Operation), OperationKind.FieldReference);
                compilationContext.RegisterOperationAction(ctx => fieldSymbols.HandleFieldInitializer((IFieldInitializerOperation)ctx.Operation), OperationKind.FieldInitializer);
                compilationContext.RegisterCompilationEndAction(ctx => fieldSymbols.Report(ctx));

                compilationContext.RegisterOperationBlockStartAction(blockContext =>
                {
                    foreach (IOperation block in blockContext.OperationBlocks.Where(b => b.Syntax is StatementSyntax || b.Syntax is ExpressionSyntax))
                    {
                        SymbolLockContext localSymbols = new SymbolLockContext(lockType);
                        blockContext.RegisterOperationAction(ctx => localSymbols.HandleLocalReference((ILocalReferenceOperation)ctx.Operation), OperationKind.LocalReference);
                        blockContext.RegisterOperationAction(ctx => localSymbols.HandleVariableDeclarator((IVariableDeclaratorOperation)ctx.Operation), OperationKind.VariableDeclarator);
                        blockContext.RegisterOperationBlockEndAction(ctx => localSymbols.Report(ctx));
                    }
                });
            });
        }

        private sealed class SymbolLockContext
        {
            private readonly INamedTypeSymbol _lockType;
            private readonly ConcurrentDictionary<ISymbol, bool> _symbols = new(SymbolEqualityComparer.Default);

            public SymbolLockContext(INamedTypeSymbol lockType)
            {
                _lockType = lockType;
            }

            public void Report(OperationBlockAnalysisContext context)
            {
                Report(context.ReportDiagnostic);
            }

            public void Report(CompilationAnalysisContext context)
            {
                Report(context.ReportDiagnostic);
            }

            private void Report(Action<Diagnostic> report)
            {
                foreach (System.Collections.Generic.KeyValuePair<ISymbol, bool> symbol in _symbols)
                {
                    if (symbol.Value && symbol.Key.Locations.Length > 0)
                    {
                        report(Diagnostic.Create(Rule, symbol.Key.Locations[0], "object"));
                    }
                }
            }

            private static bool IsPotentialSymbol(ISymbol symbol)
            {
                if (symbol is IFieldSymbol fieldSymbol && fieldSymbol.Type.SpecialType == SpecialType.System_Object && !IsVisibleOutsideOfAssembly(symbol))
                {
                    return true;
                }

                if (symbol is ILocalSymbol localSymbol && localSymbol.Type.SpecialType == SpecialType.System_Object && localSymbol.DeclaringSyntaxReferences.Length == 1)
                {
                    SyntaxReference syntaxReference = localSymbol.DeclaringSyntaxReferences[0];
                    if (syntaxReference.GetSyntax() is VariableDeclaratorSyntax)
                    {
                        return true;
                    }
                }

                return false;
            }

            private static bool IsVisibleOutsideOfAssembly(ISymbol symbol)
            {
                return symbol.DeclaredAccessibility == Accessibility.Public || symbol.DeclaredAccessibility == Accessibility.Protected || symbol.DeclaredAccessibility == Accessibility.ProtectedOrInternal || symbol.DeclaredAccessibility == Accessibility.ProtectedAndInternal;
            }

            private static IOperation UnwrapImplicitConversions(IOperation operation)
            {
                IOperation current = operation;
                while (current is IConversionOperation conversion && conversion.IsImplicit)
                {
                    current = conversion.Operand;
                }

                return current;
            }

            private bool IsSupportedValue(IOperation value)
            {
                IOperation unwrapped = UnwrapImplicitConversions(value);
                return IsObjectCreation(unwrapped) || IsNullLiteral(unwrapped) || IsDefaultValue(unwrapped) || IsLockValue(unwrapped);
            }

            private static bool IsObjectCreation(IOperation operation)
            {
                return operation is IObjectCreationOperation objectCreation &&
                    objectCreation.Type != null &&
                    objectCreation.Type.SpecialType == SpecialType.System_Object;
            }

            private static bool IsNullLiteral(IOperation operation)
            {
                return operation is ILiteralOperation literal &&
                    literal.ConstantValue.HasValue &&
                    literal.ConstantValue.Value == null;
            }

            private static bool IsDefaultValue(IOperation operation)
            {
                return operation is IDefaultValueOperation defaultValue &&
                    defaultValue.Syntax is LiteralExpressionSyntax;
            }

            private bool IsLockValue(IOperation operation)
            {
                return operation.Type != null && SymbolEqualityComparer.Default.Equals(operation.Type, _lockType);
            }

            public void HandleFieldInitializer(IFieldInitializerOperation operation)
            {
                foreach (IFieldSymbol field in operation.InitializedFields.Where(f => IsPotentialSymbol(f) && !IsSupportedValue(operation.Value)))
                {
                    ExcludeSymbol(field);
                }
            }

            public void HandleVariableDeclarator(IVariableDeclaratorOperation operation)
            {
                ISymbol symbol = operation.Symbol;
                if (IsPotentialSymbol(symbol) && operation.GetVariableInitializer() is { } initializer && !IsSupportedValue(initializer.Value))
                {
                    ExcludeSymbol(symbol);
                }
            }

            public void HandleLocalReference(ILocalReferenceOperation operation)
            {
                HandleOperation(operation.Local, operation);
            }

            public void HandleFieldReference(IFieldReferenceOperation operation)
            {
                HandleOperation(operation.Field, operation);
            }

            private void HandleOperation(ISymbol symbol, IOperation operation)
            {
                if (!IsPotentialSymbol(symbol))
                {
                    return;
                }

                if (operation.Parent is IAssignmentOperation assignment && assignment.Target == operation)
                {
                    if (!(assignment is ISimpleAssignmentOperation || assignment is ICoalesceAssignmentOperation) || !IsSupportedValue(assignment.Value))
                    {
                        ExcludeSymbol(symbol);
                    }

                    return;
                }

                if (!(operation.Parent is ILockOperation))
                {
                    ExcludeSymbol(symbol);
                }
                else
                {
                    AddPotentialSymbol(symbol);
                }
            }

            public void ExcludeSymbol(ISymbol symbol) => _symbols.AddOrUpdate(symbol, addValue: false, (_, _) => false);

            public void AddPotentialSymbol(ISymbol symbol) => _symbols.TryAdd(symbol, value: true);
        }
    }
}
