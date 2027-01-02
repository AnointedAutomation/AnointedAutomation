// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Forward may-analysis over a control-flow graph for ownership tracking:
    /// live, moved, released and uncertain states through branches, loops and finally blocks.
    /// </summary>
    internal static class OwnershipFlowAnalysis
    {
        internal static readonly ConcurrentQueue<string> DebugLog = new ConcurrentQueue<string>();
        public static OwnershipFlowResult Run(ControlFlowGraph cfg, OwnershipSymbols symbols, bool strict)
        {
            if (cfg == null)
            {
                throw new ArgumentNullException(nameof(cfg));
            }
            if (symbols == null)
            {
                throw new ArgumentNullException(nameof(symbols));
            }

            AnalysisContext analysisContext = new AnalysisContext(symbols, strict);
            IMethodSymbol? method = GetMethodSymbol(cfg);
            AnalyzeGraph(cfg, method, analysisContext);
            return analysisContext.CreateResult();
        }
        private static void AddBranchEdges(
            ControlFlowGraph cfg,
            BasicBlock source,
            ControlFlowBranch? branch,
            HashSet<int>[] successors)
        {
            if (branch == null)
            {
                return;
            }

            if (branch.FinallyRegions.Length > 0)
            {
                AddEdge(successors, source.Ordinal, branch.FinallyRegions[0].FirstBlockOrdinal);
                for (int i = 0; i < branch.FinallyRegions.Length - 1; i++)
                {
                    List<int> exits = GetFinallyExitBlocks(cfg, branch.FinallyRegions[i]);
                    foreach (int exit in exits)
                    {
                        AddEdge(successors, exit, branch.FinallyRegions[i + 1].FirstBlockOrdinal);
                    }
                }

                if (branch.Destination != null)
                {
                    int destination = branch.Destination.Ordinal;
                    List<int> lastExits = GetFinallyExitBlocks(cfg, branch.FinallyRegions[branch.FinallyRegions.Length - 1]);
                    foreach (int exit in lastExits)
                    {
                        AddEdge(successors, exit, destination);
                    }
                }
            }
            else if (branch.Destination != null)
            {
                AddEdge(successors, source.Ordinal, branch.Destination.Ordinal);
            }
        }
        private static void AddCatchRegionEdges(ControlFlowRegion region, ControlFlowGraph cfg, HashSet<int>[] successors)
        {
            if (region.Kind == ControlFlowRegionKind.TryAndCatch)
            {
                ControlFlowRegion? tryRegion = FindNestedRegion(region, ControlFlowRegionKind.Try);
                if (tryRegion != null)
                {
                    List<ControlFlowRegion> catchRegions = new List<ControlFlowRegion>();
                    CollectNestedRegions(region, ControlFlowRegionKind.Catch, catchRegions);
                    foreach (ControlFlowRegion catchRegion in catchRegions)
                    {
                        for (int ordinal = tryRegion.FirstBlockOrdinal; ordinal <= tryRegion.LastBlockOrdinal; ordinal++)
                        {
                            AddEdge(successors, ordinal, catchRegion.FirstBlockOrdinal);
                        }
                    }
                }
            }

            foreach (ControlFlowRegion nested in region.NestedRegions)
            {
                AddCatchRegionEdges(nested, cfg, successors);
            }
        }
        private static void AddEdge(HashSet<int>[] successors, int from, int to)
        {
            if (from < 0 || to < 0 || from >= successors.Length || to >= successors.Length)
            {
                return;
            }

            successors[from].Add(to);
        }
        private static void AddTryRegionEdges(ControlFlowRegion region, ControlFlowGraph cfg, HashSet<int>[] successors)
        {
            if (region.Kind == ControlFlowRegionKind.TryAndFinally)
            {
                ControlFlowRegion? tryRegion = FindNestedRegion(region, ControlFlowRegionKind.Try);
                ControlFlowRegion? finallyRegion = FindNestedRegion(region, ControlFlowRegionKind.Finally);
                if (tryRegion != null && finallyRegion != null)
                {
                    for (int ordinal = tryRegion.FirstBlockOrdinal; ordinal <= tryRegion.LastBlockOrdinal; ordinal++)
                    {
                        AddEdge(successors, ordinal, finallyRegion.FirstBlockOrdinal);
                    }
                }
            }

            foreach (ControlFlowRegion nested in region.NestedRegions)
            {
                AddTryRegionEdges(nested, cfg, successors);
            }
        }
        private static void AnalyzeGraph(ControlFlowGraph cfg, IMethodSymbol? method, AnalysisContext analysisContext)
        {
            List<int>[] successors = BuildSuccessors(cfg);
            OwnershipState?[] entries = ComputeFixedPoint(cfg, method, analysisContext, successors);
            CollectUses(cfg, entries, analysisContext);
            foreach (IMethodSymbol localFunction in cfg.LocalFunctions)
            {
                ControlFlowGraph? localCfg = cfg.GetLocalFunctionControlFlowGraphInScope(localFunction, CancellationToken.None);
                if (localCfg != null)
                {
                    AnalyzeGraph(localCfg, localFunction, analysisContext);
                }
            }
        }
        private static List<int>[] BuildSuccessors(ControlFlowGraph cfg)
        {
            int blockCount = cfg.Blocks.Length;
            HashSet<int>[] successorSets = new HashSet<int>[blockCount];
            for (int i = 0; i < blockCount; i++)
            {
                successorSets[i] = new HashSet<int>();
            }

            foreach (BasicBlock block in cfg.Blocks)
            {
                AddBranchEdges(cfg, block, block.FallThroughSuccessor, successorSets);
                if (block.ConditionalSuccessor != null)
                {
                    AddBranchEdges(cfg, block, block.ConditionalSuccessor, successorSets);
                }
            }

            AddTryRegionEdges(cfg.Root, cfg, successorSets);
            AddCatchRegionEdges(cfg.Root, cfg, successorSets);

            List<int>[] successors = new List<int>[blockCount];
            for (int i = 0; i < blockCount; i++)
            {
                successors[i] = new List<int>(successorSets[i]);
            }
            return successors;
        }
        private static void CollectNestedRegions(ControlFlowRegion region, ControlFlowRegionKind kind, List<ControlFlowRegion> found)
        {
            foreach (ControlFlowRegion nested in region.NestedRegions)
            {
                if (nested.Kind == kind)
                {
                    found.Add(nested);
                }

                CollectNestedRegions(nested, kind, found);
            }
        }
        private static void CollectUses(ControlFlowGraph cfg, OwnershipState?[] entries, AnalysisContext analysisContext)
        {
            OwnershipState aggregate = OwnershipState.Empty;
            for (int ordinal = 0; ordinal < cfg.Blocks.Length; ordinal++)
            {
                OwnershipState? entry = entries[ordinal];
                if (entry == null)
                {
                    continue;
                }

                OwnershipState blockExit = ProcessBlock(cfg.Blocks[ordinal], entry, analysisContext, collectUses: true);
                aggregate = Join(aggregate, blockExit);
            }

            analysisContext.AddAggregate(aggregate);
        }
        private static OwnershipState?[] ComputeFixedPoint(
            ControlFlowGraph cfg,
            IMethodSymbol? method,
            AnalysisContext analysisContext,
            List<int>[] successors)
        {
            OwnershipState?[] entries = new OwnershipState?[cfg.Blocks.Length];
            foreach (BasicBlock b in cfg.Blocks)
            {
                DebugLog.Enqueue($"BLOCK {b.Ordinal} branch={(b.BranchValue == null ? "none" : b.BranchValue.Kind + ":" + b.BranchValue.GetType().Name)}");
                foreach (IOperation op in b.Operations)
                {
                    DebugLog.Enqueue($"  OP {op.Kind} : {op}");
                }
            }
            bool[] inQueue = new bool[cfg.Blocks.Length];
            Queue<int> queue = new Queue<int>();
            entries[0] = CreateInitialState(method, analysisContext);
            queue.Enqueue(0);
            inQueue[0] = true;
            while (queue.Count > 0)
            {
                int ordinal = queue.Dequeue();
                inQueue[ordinal] = false;
                OwnershipState blockExit = ProcessBlock(cfg.Blocks[ordinal], entries[ordinal]!, analysisContext, collectUses: false);
                IReadOnlyDictionary<int, OwnershipState>? successorStates = GetNullBranchExitStates(cfg.Blocks[ordinal], blockExit);
                EnqueueSuccessors(successors[ordinal], blockExit, entries, inQueue, queue, successorStates);
            }

            return entries;
        }
        private static bool ContainsDispose(IOperation operation)
        {
            if (operation is IInvocationOperation invocation
                && string.Equals(invocation.TargetMethod.Name, "Dispose", StringComparison.Ordinal))
            {
                return true;
            }

            return operation.ChildOperations.Any(ContainsDispose);
        }
        private static OwnershipState CreateInitialState(IMethodSymbol? method, AnalysisContext analysisContext)
        {
            if (method == null)
            {
                return OwnershipState.Empty;
            }

            ImmutableDictionary<ISymbol, int>.Builder bindings = ImmutableDictionary.CreateBuilder<ISymbol, int>(SymbolEqualityComparer.Default);
            ImmutableDictionary<int, ResourceFacts>.Builder resources = ImmutableDictionary.CreateBuilder<int, ResourceFacts>();
            foreach (IParameterSymbol parameter in method.Parameters)
            {
                if (!analysisContext.Symbols.IsOwnerType(parameter.Type))
                {
                    continue;
                }

                int resourceId = analysisContext.AllocateResourceId();
                bindings.Add(parameter, resourceId);
                resources.Add(resourceId, new ResourceFacts
                {
                    Flags = OwnerStates.Live,
                    Owned = analysisContext.Symbols.HasTransfersOwnership(parameter),
                    LiveLeases = ImmutableDictionary.Create<ISymbol, LeaseKind>(SymbolEqualityComparer.Default)
                });
            }

            return new OwnershipState
            {
                Bindings = bindings.ToImmutable(),
                Resources = resources.ToImmutable()
            };
        }
        private static int CreateResource(IOperation operation, StateBuilder state, AnalysisContext analysisContext)
        {
            int resourceId = analysisContext.GetOrCreateOperationResource(operation);
            state.SetResource(resourceId, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Owned = true,
                LiveLeases = ImmutableDictionary.Create<ISymbol, LeaseKind>(SymbolEqualityComparer.Default)
            });
            return resourceId;
        }
        private static void EnqueueSuccessors(
            List<int> successors,
            OwnershipState blockExit,
            OwnershipState?[] entries,
            bool[] inQueue,
            Queue<int> queue,
            IReadOnlyDictionary<int, OwnershipState>? successorStates = null)
        {
            foreach (int successor in successors)
            {
                OwnershipState state = successorStates != null && successorStates.TryGetValue(successor, out OwnershipState? specific)
                    ? specific
                    : blockExit;
                OwnershipState? existing = entries[successor];
                OwnershipState joined = existing == null ? state : Join(existing, state);
                if (existing != null && StateEquals(existing, joined))
                {
                    continue;
                }

                entries[successor] = joined;
                if (!inQueue[successor])
                {
                    queue.Enqueue(successor);
                    inQueue[successor] = true;
                }
            }
        }
        private static bool FactsEqual(ResourceFacts first, ResourceFacts second)
        {
            return first.Flags == second.Flags
                && first.Owned == second.Owned
                && LeasesEqual(first.LiveLeases, second.LiveLeases)
                && first.OwnerResourceId == second.OwnerResourceId
                && first.LeaseKind == second.LeaseKind
                && SymbolEqualityComparer.Default.Equals(first.LeaseSymbol, second.LeaseSymbol);
        }
        private static ControlFlowRegion? FindNestedRegion(ControlFlowRegion region, ControlFlowRegionKind kind)
        {
            foreach (ControlFlowRegion nested in region.NestedRegions)
            {
                if (nested.Kind == kind)
                {
                    return nested;
                }

                ControlFlowRegion? deeper = FindNestedRegion(nested, kind);
                if (deeper != null)
                {
                    return deeper;
                }
            }
            return null;
        }
        private static List<int> GetFinallyExitBlocks(ControlFlowGraph cfg, ControlFlowRegion region)
        {
            List<int> exits = new List<int>();
            for (int ordinal = region.FirstBlockOrdinal; ordinal <= region.LastBlockOrdinal; ordinal++)
            {
                BasicBlock block = cfg.Blocks[ordinal];
                if (!ReferenceEquals(block.EnclosingRegion, region))
                {
                    continue;
                }

                if (IsStructuredExit(block.FallThroughSuccessor) || IsStructuredExit(block.ConditionalSuccessor))
                {
                    exits.Add(ordinal);
                }
            }
            return exits;
        }
        private static LeaseKind? GetLeaseKind(IMethodSymbol method)
        {
            if (IsLeaseCreationMethod(method))
            {
                return string.Equals(method.Name, "BorrowRead", StringComparison.Ordinal) ? LeaseKind.Read : LeaseKind.Write;
            }

            return null;
        }
        private static IOperation? GetLeaseReceiver(IInvocationOperation invocation)
        {
            if (invocation.Instance != null)
            {
                return invocation.Instance;
            }

            if (invocation.TargetMethod.IsExtensionMethod && invocation.Arguments.Length > 0)
            {
                return invocation.Arguments[0].Value;
            }

            return null;
        }
        private static ISymbol? GetLeaseSymbol(IInvocationOperation invocation, ResourceFacts facts)
        {
            if (facts.LeaseSymbol != null)
            {
                return facts.LeaseSymbol;
            }

            return invocation.Instance != null && TryGetReferencedSymbol(invocation.Instance, out ISymbol? receiverSymbol)
                ? receiverSymbol
                : null;
        }
        private static IMethodSymbol? GetMethodSymbol(ControlFlowGraph cfg)
        {
            SemanticModel? model = cfg.OriginalOperation.SemanticModel;
            if (model == null)
            {
                return null;
            }

            ISymbol? symbol = model.GetDeclaredSymbol(cfg.OriginalOperation.Syntax);
            return symbol as IMethodSymbol;
        }
        private static ControlFlowBranch? GetNullBranch(BasicBlock block)
        {
            if (block.BranchValue is IIsNullOperation)
            {
                return block.ConditionalSuccessor;
            }

            if (block.BranchValue is IBinaryOperation operation && operation.OperatorKind == BinaryOperatorKind.NotEquals)
            {
                return block.FallThroughSuccessor;
            }

            return block.ConditionalSuccessor;
        }
        private static IReadOnlyDictionary<int, OwnershipState>? GetNullBranchExitStates(
            BasicBlock block,
            OwnershipState exitState)
        {
            ISymbol? leaseSymbol = GetNullCheckedSymbol(block.BranchValue, out bool isNullCheck);
            if (!isNullCheck || leaseSymbol == null)
            {
                return null;
            }

            if (!TryGetLeaseOwner(exitState, leaseSymbol, out int ownerResource))
            {
                return null;
            }

            if (!TryGetNullSuccessor(block, out int nullSuccessor))
            {
                return null;
            }

            StateBuilder nullState = new StateBuilder(exitState);
            RemoveLeaseSymbol(nullState, ownerResource, leaseSymbol);
            DebugLog.Enqueue($"NULLBRANCH isNull={isNullCheck} sym={leaseSymbol} succ={nullSuccessor} before={(new StateBuilder(exitState).GetFacts(ownerResource) is { } bf ? bf.LiveLeases.Count : -1)} after={(nullState.GetFacts(ownerResource) is { } af ? af.LiveLeases.Count : -1)}");
            return new Dictionary<int, OwnershipState> { [nullSuccessor] = nullState.ToState() };
        }
        private static ISymbol? GetNullCheckedSymbol(IOperation? branchValue, out bool isNullCheck)
        {
            isNullCheck = true;
            if (branchValue is IBinaryOperation binary && IsNullComparison(binary))
            {
                ISymbol? left = GetSymbolOperand(binary.LeftOperand);
                if (left != null)
                {
                    return left;
                }

                return GetSymbolOperand(binary.RightOperand);
            }

            if (branchValue is IIsNullOperation isNull)
            {
                return GetSymbolOperand(isNull.Operand);
            }

            isNullCheck = false;
            return null;
        }
        private static int GetResourceIdOfExpression(
            IOperation? expression,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (expression == null)
            {
                return -1;
            }

            if (TryGetReferencedSymbol(expression, out ISymbol? symbol))
            {
                return state.GetBinding(symbol);
            }

            return ProcessOperation(expression, state, analysisContext, collectUses);
        }
        private static ISymbol? GetSymbolOperand(IOperation operation)
        {
            IOperation current = operation;
            while (true)
            {
                if (current is IConversionOperation conversion)
                {
                    current = conversion.Operand;
                    continue;
                }

                if (current is IParenthesizedOperation parenthesized)
                {
                    current = parenthesized.Operand;
                    continue;
                }

                if (current is IFlowCaptureOperation flowCapture)
                {
                    current = flowCapture.Value;
                    continue;
                }

                break;
            }

            if (current is ILocalReferenceOperation localReference)
            {
                if (IsFlowCapture(localReference.Local))
                {
                    DebugLog.Enqueue($"FLOWCAPTURE {localReference.Local.Name}");
                }

                return localReference.Local;
            }

            if (current is IParameterReferenceOperation parameterReference)
            {
                return parameterReference.Parameter;
            }

            return null;
        }
        private static bool IsFlowCapture(ISymbol symbol)
        {
            return symbol is ILocalSymbol local && local.Name.Contains("<>", StringComparison.Ordinal);
        }
        private static bool IsLeaseCreationMethod(IMethodSymbol method)
        {
            string methodName = method.Name;
            return string.Equals(methodName, "BorrowRead", StringComparison.Ordinal)
                || string.Equals(methodName, "BorrowWrite", StringComparison.Ordinal);
        }
        private static bool IsNullComparison(IBinaryOperation operation)
        {
            if (operation.OperatorKind != BinaryOperatorKind.Equals && operation.OperatorKind != BinaryOperatorKind.NotEquals)
            {
                return false;
            }

            return IsNullLiteral(operation.LeftOperand) || IsNullLiteral(operation.RightOperand);
        }
        private static bool IsNullLiteral(IOperation operation)
        {
            return operation is ILiteralOperation literal && literal.ConstantValue.HasValue && literal.ConstantValue.Value == null;
        }
        private static bool IsStructuredExit(ControlFlowBranch? branch)
        {
            return branch != null && branch.Semantics == ControlFlowBranchSemantics.StructuredExceptionHandling;
        }
        private static OwnershipState Join(OwnershipState existing, OwnershipState incoming)
        {
            Dictionary<ISymbol, int> bindings = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
            foreach (KeyValuePair<ISymbol, int> pair in existing.Bindings)
            {
                bindings.Add(pair.Key, pair.Value);
            }

            Dictionary<int, ResourceFacts> resources = new Dictionary<int, ResourceFacts>();
            foreach (KeyValuePair<int, ResourceFacts> pair in existing.Resources)
            {
                resources.Add(pair.Key, pair.Value);
            }

            MergeResources(incoming.Resources, resources);
            MergeBindings(incoming.Bindings, bindings, resources);

            return new OwnershipState
            {
                Bindings = ToImmutableBindings(bindings),
                Resources = ToImmutableResources(resources)
            };
        }
        private static ResourceFacts JoinFacts(ResourceFacts first, ResourceFacts second)
        {
            return new ResourceFacts
            {
                Flags = first.Flags | second.Flags,
                Owned = first.Owned || second.Owned,
                LiveLeases = UnionLeases(first.LiveLeases, second.LiveLeases),
                OwnerResourceId = first.OwnerResourceId == second.OwnerResourceId ? first.OwnerResourceId : null,
                LeaseKind = first.LeaseKind == second.LeaseKind ? first.LeaseKind : null,
                LeaseSymbol = SymbolEqualityComparer.Default.Equals(first.LeaseSymbol, second.LeaseSymbol) ? first.LeaseSymbol : null
            };
        }
        private static bool LeasesEqual(
            ImmutableDictionary<ISymbol, LeaseKind> first,
            ImmutableDictionary<ISymbol, LeaseKind> second)
        {
            if (first.Count != second.Count)
            {
                return false;
            }

            foreach (KeyValuePair<ISymbol, LeaseKind> pair in first)
            {
                if (!second.TryGetValue(pair.Key, out LeaseKind value) || value != pair.Value)
                {
                    return false;
                }
            }

            return true;
        }
        private static void MergeBindings(
            ImmutableDictionary<ISymbol, int> incoming,
            Dictionary<ISymbol, int> bindings,
            Dictionary<int, ResourceFacts> resources)
        {
            foreach (KeyValuePair<ISymbol, int> pair in incoming)
            {
                if (!bindings.TryGetValue(pair.Key, out int existingResource))
                {
                    bindings.Add(pair.Key, pair.Value);
                    continue;
                }

                if (existingResource != pair.Value && resources.TryGetValue(pair.Value, out ResourceFacts? incomingFacts))
                {
                    ResourceFacts currentFacts = resources[existingResource];
                    resources[existingResource] = JoinFacts(currentFacts, incomingFacts);
                }
            }
        }
        private static void MergeResources(ImmutableDictionary<int, ResourceFacts> incoming, Dictionary<int, ResourceFacts> resources)
        {
            foreach (KeyValuePair<int, ResourceFacts> pair in incoming)
            {
                if (resources.TryGetValue(pair.Key, out ResourceFacts? current))
                {
                    resources[pair.Key] = JoinFacts(current, pair.Value);
                }
                else
                {
                    resources.Add(pair.Key, pair.Value);
                }
            }
        }
        private static void ProcessArguments(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            foreach (IArgumentOperation argument in invocation.Arguments)
            {
                IParameterSymbol? parameter = argument.Parameter;
                if (parameter != null && analysisContext.Symbols.HasTransfersOwnership(parameter))
                {
                    int transferred = GetResourceIdOfExpression(argument.Value, state, analysisContext, collectUses);
                    if (transferred >= 0)
                    {
                        state.Transition(transferred, OwnerStates.Moved);
                    }

                    continue;
                }

                ProcessOperation(argument, state, analysisContext, collectUses);
            }
        }
        private static int ProcessAssignment(
            ISimpleAssignmentOperation assignment,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (TryGetReferencedSymbol(assignment.Target, out ISymbol? targetSymbol))
            {
                int valueResource = ProcessOperation(assignment.Value, state, analysisContext, collectUses);
                if (valueResource >= 0)
                {
                    state.SetBinding(targetSymbol, valueResource);
                    TrackLease(state, valueResource, targetSymbol);
                }
                return -1;
            }

            ProcessOperation(assignment.Value, state, analysisContext, collectUses);
            ProcessOperation(assignment.Target, state, analysisContext, collectUses);
            return -1;
        }
        private static OwnershipState ProcessBlock(
            BasicBlock block,
            OwnershipState entry,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            StateBuilder state = new StateBuilder(entry);
            foreach (IOperation operation in block.Operations)
            {
                ProcessOperation(operation, state, analysisContext, collectUses);
            }
            if (block.BranchValue != null)
            {
                ProcessOperation(block.BranchValue, state, analysisContext, collectUses);
            }
            return state.ToState();
        }
        private static int ProcessConditionalAccess(
            IConditionalAccessOperation conditionalAccess,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            ProcessOperation(conditionalAccess.Operation, state, analysisContext, collectUses);
            if (TryGetReferencedSymbol(conditionalAccess.Operation, out ISymbol? caSymbol))
            {
                DebugLog.Enqueue($"CONDACCESS op={caSymbol.Name} flow={IsFlowCapture(caSymbol)}");
            }
            if (TryGetReferencedSymbol(conditionalAccess.Operation, out ISymbol? expressionSymbol)
                && state.GetBinding(expressionSymbol) is int expressionResource
                && state.GetFacts(expressionResource) is ResourceFacts expressionFacts
                && expressionFacts.OwnerResourceId.HasValue
                && ContainsDispose(conditionalAccess.WhenNotNull))
            {
                RemoveLeaseSymbol(state, expressionFacts.OwnerResourceId.Value, expressionSymbol);
            }

            ProcessOperation(conditionalAccess.WhenNotNull, state, analysisContext, collectUses);
            return -1;
        }
        private static int ProcessInvocation(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            IMethodSymbol method = invocation.TargetMethod;
            if (TryProcessDisposeInvocation(invocation, method, state, analysisContext, collectUses))
            {
                return -1;
            }

            if (analysisContext.Symbols.IsOwnerType(method.ContainingType))
            {
                int ownerResult = ProcessOwnerInvocation(invocation, method, state, analysisContext, collectUses);
                if (ownerResult != int.MinValue)
                {
                    return ownerResult;
                }
            }

            if (analysisContext.Symbols.HasReturnsOwnership(method))
            {
                ProcessInvocationOperands(invocation, state, analysisContext, collectUses);
                return CreateResource(invocation, state, analysisContext);
            }

            if (TryProcessLeaseCreation(invocation, state, analysisContext, collectUses, out int leaseResource))
            {
                return leaseResource;
            }

            if (invocation.Instance != null)
            {
                ProcessOperation(invocation.Instance, state, analysisContext, collectUses);
            }
            ProcessArguments(invocation, state, analysisContext, collectUses);
            return -1;
        }
        private static void ProcessInvocationOperands(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (invocation.Instance != null)
            {
                ProcessOperation(invocation.Instance, state, analysisContext, collectUses);
            }

            ProcessArguments(invocation, state, analysisContext, collectUses);
        }
        private static int ProcessMoveInvocation(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            int targetResource = GetResourceIdOfExpression(invocation.Instance, state, analysisContext, collectUses);
            if (targetResource < 0)
            {
                return -1;
            }

            ResourceFacts? original = state.GetFacts(targetResource);
            bool owned = original != null && original.Owned;
            if (original != null && original.LiveLeases.Count > 0)
            {
                analysisContext.RecordLeaseViolation(invocation, targetResource);
            }

            state.Transition(targetResource, OwnerStates.Moved);
            int successor = analysisContext.GetOrCreateOperationResource(invocation);
            state.SetResource(successor, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Owned = owned,
                LiveLeases = ImmutableDictionary.Create<ISymbol, LeaseKind>(SymbolEqualityComparer.Default)
            });
            return successor;
        }
        private static int ProcessOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (TryProcessVariableDeclaration(operation, state, analysisContext, collectUses))
            {
                return -1;
            }

            if (operation is ISimpleAssignmentOperation assignment)
            {
                return ProcessAssignment(assignment, state, analysisContext, collectUses);
            }
            if (operation is IInvocationOperation invocation)
            {
                return ProcessInvocation(invocation, state, analysisContext, collectUses);
            }
            if (operation is IConditionalAccessOperation conditionalAccess)
            {
                return ProcessConditionalAccess(conditionalAccess, state, analysisContext, collectUses);
            }

            if (operation is IPropertyReferenceOperation propertyReference)
            {
                return ProcessPropertyReference(propertyReference, state, analysisContext, collectUses);
            }
            if (TryGetVariableReference(operation, out ISymbol? referencedSymbol))
            {
                return ProcessSymbolReference(operation, referencedSymbol!, state, analysisContext, collectUses);
            }
            if (TryGetWrappedOperand(operation, out IOperation? wrapped))
            {
                return ProcessOperation(wrapped!, state, analysisContext, collectUses);
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                ProcessOperation(child, state, analysisContext, collectUses);
            }
            return -1;
        }
        private static int ProcessOwnerInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (TryProcessMoveInvocation(invocation, method, state, analysisContext, collectUses, out int moved))
            {
                return moved;
            }
            if (TryProcessDisposeInvocation(invocation, method, state, analysisContext, collectUses))
            {
                return -1;
            }
            if (TryProcessCreateOrAdoptInvocation(invocation, method, state, analysisContext, collectUses, out int created))
            {
                return created;
            }

            return int.MinValue;
        }
        private static int ProcessPropertyReference(
            IPropertyReferenceOperation propertyReference,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (propertyReference.Instance != null)
            {
                ProcessOperation(propertyReference.Instance, state, analysisContext, collectUses);
            }
            foreach (IArgumentOperation argument in propertyReference.Arguments)
            {
                ProcessOperation(argument, state, analysisContext, collectUses);
            }
            return -1;
        }
        private static int ProcessSymbolReference(
            IOperation operation,
            ISymbol symbol,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            int resourceId = state.GetBinding(symbol);
            if (resourceId < 0)
            {
                return -1;
            }

            if (collectUses)
            {
                RecordUseIfMoved(operation, resourceId, state, analysisContext);
            }
            return resourceId;
        }
        private static void ProcessVariableDeclaration(
            IVariableDeclarationOperation declaration,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (declaration.Initializer != null)
            {
                int valueResource = ProcessOperation(declaration.Initializer.Value, state, analysisContext, collectUses);
                if (valueResource >= 0)
                {
                    foreach (ISymbol leaseSymbol in declaration.Declarators.Select(declarator => declarator.Symbol))
                    {
                        state.SetBinding(leaseSymbol, valueResource);
                        TrackLease(state, valueResource, leaseSymbol);
                    }
                }
            }
        }
        private static void ProcessVariableDeclarationGroup(
            IVariableDeclarationGroupOperation group,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            foreach (IVariableDeclarationOperation declaration in group.Declarations)
            {
                ProcessOperation(declaration, state, analysisContext, collectUses);
            }
        }
        private static void ProcessVariableDeclarator(
            IVariableDeclaratorOperation declarator,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (declarator.Initializer != null)
            {
                int valueResource = ProcessOperation(declarator.Initializer.Value, state, analysisContext, collectUses);
                if (valueResource >= 0)
                {
                    state.SetBinding(declarator.Symbol, valueResource);
                    TrackLease(state, valueResource, declarator.Symbol);
                }
            }
        }
        private static void RecordUseIfMoved(
            IOperation operation,
            int resourceId,
            StateBuilder state,
            AnalysisContext analysisContext)
        {
            ResourceFacts? facts = state.GetFacts(resourceId);
            if (facts == null || !facts.Flags.HasFlag(OwnerStates.Moved))
            {
                return;
            }

            bool uncertain = facts.Flags != OwnerStates.Moved;
            analysisContext.RecordUse(operation, operation.Syntax.GetLocation(), uncertain);
        }
        private static void RemoveLeaseSymbol(StateBuilder state, int ownerResource, ISymbol leaseSymbol)
        {
            ResourceFacts? ownerFacts = state.GetFacts(ownerResource);
            if (ownerFacts == null || !ownerFacts.LiveLeases.ContainsKey(leaseSymbol))
            {
                return;
            }

            state.SetResource(ownerResource, new ResourceFacts
            {
                Flags = ownerFacts.Flags,
                Owned = ownerFacts.Owned,
                LiveLeases = ownerFacts.LiveLeases.Remove(leaseSymbol),
                OwnerResourceId = ownerFacts.OwnerResourceId,
                LeaseKind = ownerFacts.LeaseKind,
                LeaseSymbol = ownerFacts.LeaseSymbol
            });
        }
        private static bool StateEquals(OwnershipState first, OwnershipState second)
        {
            if (first.Bindings.Count != second.Bindings.Count || first.Resources.Count != second.Resources.Count)
            {
                return false;
            }

            foreach (KeyValuePair<ISymbol, int> pair in first.Bindings)
            {
                if (!second.Bindings.TryGetValue(pair.Key, out int value) || value != pair.Value)
                {
                    return false;
                }
            }

            foreach (KeyValuePair<int, ResourceFacts> pair in first.Resources)
            {
                if (!second.Resources.TryGetValue(pair.Key, out ResourceFacts? value) || !FactsEqual(pair.Value, value))
                {
                    return false;
                }
            }

            return true;
        }
        private static ImmutableDictionary<ISymbol, int> ToImmutableBindings(Dictionary<ISymbol, int> bindings)
        {
            ImmutableDictionary<ISymbol, int>.Builder builder = ImmutableDictionary.CreateBuilder<ISymbol, int>(SymbolEqualityComparer.Default);
            foreach (KeyValuePair<ISymbol, int> pair in bindings)
            {
                builder.Add(pair.Key, pair.Value);
            }

            return builder.ToImmutable();
        }
        private static ImmutableDictionary<int, ResourceFacts> ToImmutableResources(Dictionary<int, ResourceFacts> resources)
        {
            ImmutableDictionary<int, ResourceFacts>.Builder builder = ImmutableDictionary.CreateBuilder<int, ResourceFacts>();
            foreach (KeyValuePair<int, ResourceFacts> pair in resources)
            {
                builder.Add(pair.Key, pair.Value);
            }

            return builder.ToImmutable();
        }
        private static void TrackLease(StateBuilder state, int leaseResource, ISymbol leaseSymbol)
        {
            if (IsFlowCapture(leaseSymbol))
            {
                return;
            }

            ResourceFacts? leaseFacts = state.GetFacts(leaseResource);
            if (leaseFacts == null || !leaseFacts.OwnerResourceId.HasValue)
            {
                return;
            }

            int ownerResource = leaseFacts.OwnerResourceId.Value;
            ResourceFacts? ownerFacts = state.GetFacts(ownerResource);
            if (ownerFacts == null)
            {
                return;
            }

            LeaseKind? leaseKind = leaseFacts.LeaseKind;
            if (leaseKind == null)
            {
                return;
            }

            state.SetResource(ownerResource, new ResourceFacts
            {
                Flags = ownerFacts.Flags,
                Owned = ownerFacts.Owned,
                LiveLeases = ownerFacts.LiveLeases.SetItem(leaseSymbol, leaseKind.Value),
                OwnerResourceId = ownerFacts.OwnerResourceId,
                LeaseKind = ownerFacts.LeaseKind,
                LeaseSymbol = ownerFacts.LeaseSymbol
            });
            state.SetResource(leaseResource, new ResourceFacts
            {
                Flags = leaseFacts.Flags,
                Owned = false,
                OwnerResourceId = ownerResource,
                LeaseKind = leaseFacts.LeaseKind,
                LeaseSymbol = leaseSymbol
            });
        }
        private static bool TryGetLeaseOwner(OwnershipState exitState, ISymbol leaseSymbol, out int ownerResource)
        {
            ownerResource = -1;
            StateBuilder builder = new StateBuilder(exitState);
            int leaseResource = builder.GetBinding(leaseSymbol);
            if (leaseResource < 0)
            {
                return false;
            }

            ResourceFacts? facts = builder.GetFacts(leaseResource);
            if (facts == null || !facts.OwnerResourceId.HasValue)
            {
                return false;
            }

            ownerResource = facts.OwnerResourceId.Value;
            return true;
        }
        private static bool TryGetNullSuccessor(BasicBlock block, out int nullSuccessor)
        {
            ControlFlowBranch? branch = GetNullBranch(block);
            if (branch == null || branch.Destination == null)
            {
                nullSuccessor = -1;
                return false;
            }

            nullSuccessor = branch.Destination.Ordinal;
            return true;
        }
        private static bool TryGetReferencedSymbol(IOperation operation, out ISymbol symbol)
        {
            IOperation current = operation;
            while (true)
            {
                if (current is IConversionOperation conversion)
                {
                    current = conversion.Operand;
                    continue;
                }
                if (current is IParenthesizedOperation parenthesized)
                {
                    current = parenthesized.Operand;
                    continue;
                }
                if (current is IFlowCaptureOperation flowCapture)
                {
                    current = flowCapture.Value;
                    continue;
                }
                break;
            }

            if (current is ILocalReferenceOperation localReference)
            {
                symbol = localReference.Local;
                return true;
            }
            if (current is IParameterReferenceOperation parameterReference)
            {
                symbol = parameterReference.Parameter;
                return true;
            }

            symbol = null!;
            return false;
        }
        private static bool TryGetVariableReference(IOperation operation, out ISymbol? symbol)
        {
            if (operation is ILocalReferenceOperation localReference)
            {
                symbol = localReference.Local;
                return true;
            }
            if (operation is IParameterReferenceOperation parameterReference)
            {
                symbol = parameterReference.Parameter;
                return true;
            }

            symbol = null;
            return false;
        }
        private static bool TryGetWrappedOperand(IOperation operation, out IOperation? wrapped)
        {
            if (operation is IConversionOperation conversion)
            {
                wrapped = conversion.Operand;
                return true;
            }
            if (operation is IParenthesizedOperation parenthesized)
            {
                wrapped = parenthesized.Operand;
                return true;
            }
            if (operation is IArgumentOperation argument)
            {
                wrapped = argument.Value;
                return true;
            }

            wrapped = null;
            return false;
        }
        private static bool TryProcessCreateOrAdoptInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses,
            out int result)
        {
            result = int.MinValue;
            if (!method.IsStatic)
            {
                return false;
            }
            if (!string.Equals(method.Name, "Create", StringComparison.Ordinal)
                && !string.Equals(method.Name, "Adopt", StringComparison.Ordinal))
            {
                return false;
            }

            ProcessInvocationOperands(invocation, state, analysisContext, collectUses);
            result = CreateResource(invocation, state, analysisContext);
            return true;
        }
        private static bool TryProcessDisposeInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (method.IsStatic || !string.Equals(method.Name, "Dispose", StringComparison.Ordinal) || method.Parameters.Length != 0)
            {
                return false;
            }

            int targetResource = GetResourceIdOfExpression(invocation.Instance, state, analysisContext, collectUses);
            if (targetResource >= 0)
            {
                ResourceFacts? facts = state.GetFacts(targetResource);
                if (facts == null)
                {
                    return true;
                }

                if (facts.OwnerResourceId.HasValue)
                {
                    ISymbol? leaseSymbol = GetLeaseSymbol(invocation, facts);
                    if (leaseSymbol != null)
                    {
                        RemoveLeaseSymbol(state, facts.OwnerResourceId.Value, leaseSymbol);
                    }
                }
                else if (facts.LiveLeases.Count > 0)
                {
                    analysisContext.RecordLeaseViolation(invocation, targetResource);
                }

                state.Transition(targetResource, OwnerStates.Released);
            }
            return true;
        }
        private static bool TryProcessLeaseCreation(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses,
            out int leaseResource)
        {
            leaseResource = -1;
            if (!IsLeaseCreationMethod(invocation.TargetMethod))
            {
                return false;
            }

            IOperation? receiver = GetLeaseReceiver(invocation);
            if (receiver == null)
            {
                return false;
            }

            if (!analysisContext.Symbols.IsLeaseType(invocation.TargetMethod.ReturnType))
            {
                return false;
            }

            int ownerResource = GetResourceIdOfExpression(receiver, state, analysisContext, collectUses);
            if (ownerResource < 0)
            {
                return false;
            }

            ResourceFacts? ownerFacts = state.GetFacts(ownerResource);
            if (ownerFacts == null || !ownerFacts.Flags.HasFlag(OwnerStates.Live))
            {
                return false;
            }

            int leaseId = analysisContext.GetOrCreateOperationResource(invocation);
            state.SetResource(leaseId, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Owned = false,
                OwnerResourceId = ownerResource,
                LeaseKind = GetLeaseKind(invocation.TargetMethod)
            });
            leaseResource = leaseId;
            return true;
        }
        private static bool TryProcessMoveInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses,
            out int result)
        {
            result = -1;
            if (method.IsStatic || !string.Equals(method.Name, "Move", StringComparison.Ordinal) || method.Parameters.Length != 0)
            {
                return false;
            }

            result = ProcessMoveInvocation(invocation, state, analysisContext, collectUses);
            return true;
        }
        private static bool TryProcessVariableDeclaration(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (operation is IVariableDeclarationGroupOperation group)
            {
                ProcessVariableDeclarationGroup(group, state, analysisContext, collectUses);
                return true;
            }

            if (operation is IVariableDeclarationOperation declaration)
            {
                ProcessVariableDeclaration(declaration, state, analysisContext, collectUses);
                return true;
            }

            if (operation is IVariableDeclaratorOperation declarator)
            {
                ProcessVariableDeclarator(declarator, state, analysisContext, collectUses);
                return true;
            }

            return false;
        }
        private static ImmutableDictionary<ISymbol, LeaseKind> UnionLeases(
            ImmutableDictionary<ISymbol, LeaseKind> first,
            ImmutableDictionary<ISymbol, LeaseKind> second)
        {
            if (first.Count == 0)
            {
                return second;
            }

            if (second.Count == 0)
            {
                return first;
            }

            ImmutableDictionary<ISymbol, LeaseKind>.Builder builder = ImmutableDictionary.CreateBuilder<ISymbol, LeaseKind>(SymbolEqualityComparer.Default);
            foreach (KeyValuePair<ISymbol, LeaseKind> pair in first)
            {
                builder.Add(pair.Key, pair.Value);
            }

            foreach (KeyValuePair<ISymbol, LeaseKind> pair in second)
            {
                builder[pair.Key] = pair.Value;
            }

            return builder.ToImmutable();
        }
        private sealed class AnalysisContext
        {
            private readonly List<OwnershipLeaseViolation> _leaseViolations = new List<OwnershipLeaseViolation>();
            private readonly Dictionary<IOperation, int> _operationResources = new Dictionary<IOperation, int>();
            private readonly HashSet<IOperation> _recordedLeaseViolations = new HashSet<IOperation>();
            private readonly HashSet<IOperation> _recordedUses = new HashSet<IOperation>();
            private readonly List<OwnershipUse> _uses = new List<OwnershipUse>();
            private int _nextResourceId;
            private OwnershipState _aggregate = OwnershipState.Empty;

            internal AnalysisContext(OwnershipSymbols symbols, bool strict)
            {
                Symbols = symbols;
                Strict = strict;
            }

            internal bool Strict { get; }

            internal OwnershipSymbols Symbols { get; }

            internal void AddAggregate(OwnershipState state)
            {
                _aggregate = Join(_aggregate, state);
            }

            internal int AllocateResourceId()
            {
                int resourceId = _nextResourceId;
                _nextResourceId++;
                return resourceId;
            }

            internal OwnershipFlowResult CreateResult()
            {
                return new OwnershipFlowResult
                {
                    Strict = Strict,
                    State = _aggregate,
                    Bindings = _aggregate.Bindings,
                    Resources = _aggregate.Resources,
                    Uses = ImmutableArray.CreateRange(_uses),
                    LeaseViolations = ImmutableArray.CreateRange(_leaseViolations)
                };
            }

            internal int GetOrCreateOperationResource(IOperation operation)
            {
                if (_operationResources.TryGetValue(operation, out int resourceId))
                {
                    return resourceId;
                }

                resourceId = AllocateResourceId();
                _operationResources.Add(operation, resourceId);
                return resourceId;
            }

            internal void RecordLeaseViolation(IOperation operation, int resourceId)
            {
                if (!_recordedLeaseViolations.Add(operation))
                {
                    return;
                }

                _leaseViolations.Add(new OwnershipLeaseViolation(operation.Syntax.GetLocation(), resourceId));
            }

            internal void RecordUse(IOperation operation, Location location, bool uncertain)
            {
                if (!_recordedUses.Add(operation))
                {
                    return;
                }

                _uses.Add(new OwnershipUse(location, uncertain));
            }
        }
        private sealed class StateBuilder
        {
            private readonly Dictionary<ISymbol, int> _bindings;
            private readonly Dictionary<int, ResourceFacts> _resources;

            internal StateBuilder(OwnershipState state)
            {
                _bindings = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
                foreach (KeyValuePair<ISymbol, int> pair in state.Bindings)
                {
                    _bindings.Add(pair.Key, pair.Value);
                }

                _resources = new Dictionary<int, ResourceFacts>();
                foreach (KeyValuePair<int, ResourceFacts> pair in state.Resources)
                {
                    _resources.Add(pair.Key, pair.Value);
                }
            }

            internal int GetBinding(ISymbol symbol)
            {
                if (_bindings.TryGetValue(symbol, out int resourceId))
                {
                    return resourceId;
                }
                return -1;
            }

            internal ResourceFacts? GetFacts(int resourceId)
            {
                if (_resources.TryGetValue(resourceId, out ResourceFacts? facts))
                {
                    return facts;
                }
                return null;
            }

            internal void SetBinding(ISymbol symbol, int resourceId)
            {
                _bindings[symbol] = resourceId;
            }

            internal void SetResource(int resourceId, ResourceFacts facts)
            {
                _resources[resourceId] = facts;
            }

            internal OwnershipState ToState()
            {
                ImmutableDictionary<ISymbol, int>.Builder bindings = ImmutableDictionary.CreateBuilder<ISymbol, int>(SymbolEqualityComparer.Default);
                foreach (KeyValuePair<ISymbol, int> pair in _bindings)
                {
                    bindings.Add(pair.Key, pair.Value);
                }

                ImmutableDictionary<int, ResourceFacts>.Builder resources = ImmutableDictionary.CreateBuilder<int, ResourceFacts>();
                foreach (KeyValuePair<int, ResourceFacts> pair in _resources)
                {
                    resources.Add(pair.Key, pair.Value);
                }

                return new OwnershipState
                {
                    Bindings = bindings.ToImmutable(),
                    Resources = resources.ToImmutable()
                };
            }

            internal void Transition(int resourceId, OwnerStates newState)
            {
                ResourceFacts? facts = GetFacts(resourceId);
                if (facts == null)
                {
                    return;
                }

                OwnerStates flags;
                if (newState == OwnerStates.Moved)
                {
                    flags = (facts.Flags & ~OwnerStates.Live) | OwnerStates.Moved;
                }
                else if (newState == OwnerStates.Released)
                {
                    flags = (facts.Flags & ~OwnerStates.Live) | OwnerStates.Released;
                }
                else
                {
                    flags = facts.Flags | newState;
                }

                if (flags != facts.Flags)
                {
                    SetResource(resourceId, new ResourceFacts
                    {
                        Flags = flags,
                        Owned = facts.Owned,
                        LiveLeases = facts.LiveLeases,
                        OwnerResourceId = facts.OwnerResourceId,
                        LeaseKind = facts.LeaseKind,
                        LeaseSymbol = facts.LeaseSymbol
                    });
                }
            }
        }
}
}
