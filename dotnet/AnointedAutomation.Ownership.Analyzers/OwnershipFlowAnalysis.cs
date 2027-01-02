// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The shared ownership flow engine: runs once per method body and records which lease locals are live
    /// (acquired and not yet released) immediately before each operation.
    /// </summary>
    public static class OwnershipFlowAnalysis
    {
        /// <summary>
        /// Analyzes one method body and returns the ownership flow result.
        /// </summary>
        /// <param name="block">The method body block.</param>
        internal static OwnershipFlowResult Analyze(IBlockOperation block)
        {
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore = new();
            List<(Location Location, ILocalSymbol Lease)> declarations = new();
            AnalyzeCore(liveBefore, declarations, block, new HashSet<ILocalSymbol>(SymbolEqualityComparer.Default));

            Dictionary<IOperation, IReadOnlyCollection<ILocalSymbol>> liveBeforeSnapshot = new();
            foreach (KeyValuePair<IOperation, HashSet<ILocalSymbol>> kv in liveBefore)
            {
                liveBeforeSnapshot[kv.Key] = kv.Value;
            }

            return new OwnershipFlowResult(
                liveBeforeSnapshot.ToImmutableDictionary(),
                declarations.ToImmutableList());
        }

        private static HashSet<ILocalSymbol> AnalyzeAwait(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IAwaitOperation aw,
            HashSet<ILocalSymbol> live)
        {
            return AnalyzeCore(liveBefore, declarations, aw.Operation, live);
        }

        private static HashSet<ILocalSymbol> AnalyzeBlock(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IBlockOperation block,
            HashSet<ILocalSymbol> live)
        {
            foreach (IOperation child in block.Operations)
            {
                live = AnalyzeCore(liveBefore, declarations, child, live);
            }

            return live;
        }

        private static HashSet<ILocalSymbol> AnalyzeChildren(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IOperation operation,
            HashSet<ILocalSymbol> live)
        {
            foreach (IOperation child in operation.ChildOperations)
            {
                live = AnalyzeCore(liveBefore, declarations, child, live);
            }

            return live;
        }

        private static HashSet<ILocalSymbol> AnalyzeConditional(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IConditionalOperation cond,
            HashSet<ILocalSymbol> live)
        {
            _ = AnalyzeCore(liveBefore, declarations, cond.Condition, live);

            HashSet<ILocalSymbol> thenLive = AnalyzeCore(liveBefore, declarations, cond.WhenTrue,
                new HashSet<ILocalSymbol>(live, SymbolEqualityComparer.Default));
            IOperation? whenFalse = cond.WhenFalse;
            HashSet<ILocalSymbol> elseLive = whenFalse != null
                ? AnalyzeCore(liveBefore, declarations, whenFalse,
                    new HashSet<ILocalSymbol>(live, SymbolEqualityComparer.Default))
                : live;

            HashSet<ILocalSymbol> merged = new HashSet<ILocalSymbol>(thenLive, SymbolEqualityComparer.Default);
            merged.UnionWith(elseLive);
            return merged;
        }

        private static HashSet<ILocalSymbol> AnalyzeCore(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IOperation? operation,
            HashSet<ILocalSymbol> liveIn)
        {
            if (operation == null)
            {
                return liveIn;
            }

            liveBefore[operation] = new HashSet<ILocalSymbol>(liveIn, SymbolEqualityComparer.Default);

            HashSet<ILocalSymbol> live = new HashSet<ILocalSymbol>(liveIn, SymbolEqualityComparer.Default);
            return Dispatch(liveBefore, declarations, operation, live);
        }

        private static HashSet<ILocalSymbol> AnalyzeExpressionStatement(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IExpressionStatementOperation stmt,
            HashSet<ILocalSymbol> live)
        {
            HashSet<ILocalSymbol> next = new HashSet<ILocalSymbol>(live, SymbolEqualityComparer.Default);
            IInvocationOperation? invocation = stmt.Operation as IInvocationOperation;
            bool isDispose = invocation != null &&
                (string.Equals(invocation.TargetMethod.Name, "Dispose", StringComparison.Ordinal) ||
                 string.Equals(invocation.TargetMethod.Name, "DisposeAsync", StringComparison.Ordinal));
            ILocalReferenceOperation? localRef = null;
            if (invocation != null)
            {
                localRef = invocation.Instance as ILocalReferenceOperation;
            }

            if (isDispose && localRef != null && IsLeaseType(localRef.Local.Type))
            {
                next.Remove(localRef.Local);
            }

            return AnalyzeCore(liveBefore, declarations, stmt.Operation, next);
        }

        private static HashSet<ILocalSymbol> AnalyzeUsingDeclaration(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IUsingDeclarationOperation ud,
            HashSet<ILocalSymbol> live)
        {
            if (ud.IsAsynchronous)
            {
                declarations.AddRange(ud.DeclarationGroup.Declarations
                    .SelectMany(declaration => declaration.Declarators)
                    .Where(declarator => IsLeaseType(declarator.Symbol.Type))
                    .Select(declarator => (LocationFor(declarator.Symbol), declarator.Symbol)));
            }

            return AnalyzeCore(liveBefore, declarations, ud.DeclarationGroup, live);
        }

        private static HashSet<ILocalSymbol> AnalyzeVariableDeclarationGroup(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IVariableDeclarationGroupOperation vdg,
            HashSet<ILocalSymbol> live)
        {
            live.UnionWith(vdg.Declarations
                .SelectMany(declaration => declaration.Declarators)
                .Where(declarator => IsLeaseType(declarator.Symbol.Type))
                .Select(declarator => declarator.Symbol));

            for (int d = 0; d < vdg.Declarations.Length; d++)
            {
                ImmutableArray<IVariableDeclaratorOperation> declarators = vdg.Declarations[d].Declarators;
                for (int i = 0; i < declarators.Length; i++)
                {
                    IVariableDeclaratorOperation declarator = declarators[i];
                    IVariableInitializerOperation? initializer = declarator.Initializer;
                    if (initializer != null)
                    {
                        live = AnalyzeCore(liveBefore, declarations, initializer, live);
                    }
                }
            }

            return live;
        }

        private static HashSet<ILocalSymbol> AnalyzeYield(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IReturnOperation ret,
            HashSet<ILocalSymbol> live)
        {
            IOperation? value = ret.ReturnedValue;
            if (value != null)
            {
                live = AnalyzeCore(liveBefore, declarations, value, live);
            }

            return live;
        }

        private static HashSet<ILocalSymbol> Dispatch(
            Dictionary<IOperation, HashSet<ILocalSymbol>> liveBefore,
            List<(Location Location, ILocalSymbol Lease)> declarations,
            IOperation operation,
            HashSet<ILocalSymbol> live)
        {
            switch (operation)
            {
                case IBlockOperation block:
                    return AnalyzeBlock(liveBefore, declarations, block, live);

                case IVariableDeclarationGroupOperation vdg:
                    return AnalyzeVariableDeclarationGroup(liveBefore, declarations, vdg, live);

                case IUsingDeclarationOperation ud:
                    return AnalyzeUsingDeclaration(liveBefore, declarations, ud, live);

                case IAwaitOperation aw:
                    return AnalyzeAwait(liveBefore, declarations, aw, live);

                case IConditionalOperation cond:
                    return AnalyzeConditional(liveBefore, declarations, cond, live);

                case IReturnOperation ret when ret.Kind == OperationKind.YieldReturn || ret.Kind == OperationKind.YieldBreak:
                    return AnalyzeYield(liveBefore, declarations, ret, live);

                case IExpressionStatementOperation stmt:
                    return AnalyzeExpressionStatement(liveBefore, declarations, stmt, live);

                default:
                    return AnalyzeChildren(liveBefore, declarations, operation, live);
            }
        }

        private static bool IsLeaseType(ITypeSymbol? type)
        {
            INamedTypeSymbol? named = type as INamedTypeSymbol;
            if (named == null)
            {
                return false;
            }

            INamespaceSymbol? ns = named.ContainingNamespace;
            if (ns == null)
            {
                return false;
            }

            INamespaceSymbol? parent = ns.ContainingNamespace;
            bool isLeaseName = string.Equals(named.Name, "ReadLease", StringComparison.Ordinal) ||
                string.Equals(named.Name, "WriteLease", StringComparison.Ordinal);
            return isLeaseName && string.Equals(ns.Name, "Ownership", StringComparison.Ordinal) &&
                parent != null && string.Equals(parent.Name, "AnointedAutomation", StringComparison.Ordinal);
        }

        private static Location LocationFor(ILocalSymbol local)
        {
            SyntaxReference? reference = local.DeclaringSyntaxReferences.FirstOrDefault();
            if (reference == null)
            {
                return Location.None;
            }

            SyntaxNode syntax = reference.GetSyntax();
            VariableDeclaratorSyntax? declarator = syntax as VariableDeclaratorSyntax;
            if (declarator == null)
            {
                declarator = syntax.DescendantNodes().OfType<VariableDeclaratorSyntax>().FirstOrDefault();
            }

            if (declarator == null)
            {
                return Location.None;
            }

            return declarator.Identifier.GetLocation();
        }
    }

    /// <summary>
    /// The result of one ownership flow analysis run over a method body: which lease locals are live immediately
    /// before each operation, plus the lease locals declared in an <c>await using</c> scope (they report at their
    /// declaration).
    /// </summary>
    public sealed class OwnershipFlowResult
    {
        internal OwnershipFlowResult(
            IReadOnlyDictionary<IOperation, IReadOnlyCollection<ILocalSymbol>> liveLeasesBefore,
            IReadOnlyList<(Location Location, ILocalSymbol Lease)> leaseAcrossSuspensionDeclarations)
        {
            LiveLeasesBefore = liveLeasesBefore;
            LeaseAcrossSuspensionDeclarations = leaseAcrossSuspensionDeclarations;
        }

        /// <summary>
        /// The lease locals live immediately before each operation, keyed by operation.
        /// </summary>
        public IReadOnlyList<(Location Location, ILocalSymbol Lease)> LeaseAcrossSuspensionDeclarations { get; }

        /// <summary>
        /// The lease locals live immediately before each operation, keyed by operation.
        /// </summary>
        public IReadOnlyDictionary<IOperation, IReadOnlyCollection<ILocalSymbol>> LiveLeasesBefore { get; }
    }
}
