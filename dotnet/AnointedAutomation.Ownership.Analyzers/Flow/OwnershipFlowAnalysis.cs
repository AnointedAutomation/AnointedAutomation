// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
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
        private static void AddLease(
            StateBuilder state,
            int ownerResource,
            ISymbol leaseSymbol,
            LeaseKind kind,
            IInvocationOperation invocation,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            ResourceFacts? ownerFacts = state.GetFacts(ownerResource);
            if (ownerFacts == null)
            {
                return;
            }

            if (!ownerFacts.Flags.HasFlag(OwnerStates.Live))
            {
                if (ownerFacts.Flags.HasFlag(OwnerStates.Moved) && collectUses)
                {
                    bool uncertain = ownerFacts.Flags != OwnerStates.Moved;
                    analysisContext.RecordUse(invocation, invocation.Syntax.GetLocation(), uncertain);
                }
                return;
            }

            RecordLeaseConflictIfNeeded(state, ownerResource, kind, invocation, analysisContext);

            ImmutableDictionary<ISymbol, LeaseKind>.Builder leases = ImmutableDictionary.CreateBuilder<ISymbol, LeaseKind>(SymbolEqualityComparer.Default);
            foreach (KeyValuePair<ISymbol, LeaseKind> pair in ownerFacts.LiveLeases)
            {
                leases.Add(pair.Key, pair.Value);
            }

            leases[leaseSymbol] = kind;
            state.SetBinding(leaseSymbol, ownerResource);
            state.SetResource(ownerResource, new ResourceFacts
            {
                Flags = ownerFacts.Flags,
                Owned = ownerFacts.Owned,
                LiveLeases = leases.ToImmutable()
            });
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
                EnqueueSuccessors(successors[ordinal], blockExit, entries, inQueue, queue);
            }

            return entries;
        }
        private static bool ContainsReadLease(IOperation? operation, StateBuilder state)
        {
            if (operation == null)
            {
                return false;
            }

            if (TryGetReferencedSymbol(operation, out ISymbol? symbol))
            {
                return IsLiveReadLease(state, symbol);
            }

            switch (operation)
            {
                case IMemberReferenceOperation member:
                    return ContainsReadLease(member.Instance, state);
                case IArrayElementReferenceOperation arrayElement:
                    if (arrayElement.ChildOperations.FirstOrDefault() is IOperation array)
                    {
                        return ContainsReadLease(array, state);
                    }

                    return false;
                case IInvocationOperation invocation:
                    return ContainsReadLease(invocation.Instance, state);
                case IParenthesizedOperation parenthesized:
                    return ContainsReadLease(parenthesized.Operand, state);
                case IConversionOperation conversion:
                    return ContainsReadLease(conversion.Operand, state);
                default:
                    return false;
            }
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
                    LiveLeases = ImmutableDictionary<ISymbol, LeaseKind>.Empty.WithComparers(SymbolEqualityComparer.Default)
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
                LiveLeases = ImmutableDictionary<ISymbol, LeaseKind>.Empty.WithComparers(SymbolEqualityComparer.Default)
            });
            return resourceId;
        }
        private static void EnqueueSuccessors(
            List<int> successors,
            OwnershipState blockExit,
            OwnershipState?[] entries,
            bool[] inQueue,
            Queue<int> queue)
        {
            foreach (int successor in successors)
            {
                OwnershipState? existing = entries[successor];
                OwnershipState joined = existing == null ? blockExit : Join(existing, blockExit);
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
            if (first.Flags != second.Flags || first.Owned != second.Owned)
            {
                return false;
            }

            if (first.LiveLeases.Count != second.LiveLeases.Count)
            {
                return false;
            }

            foreach (KeyValuePair<ISymbol, LeaseKind> pair in first.LiveLeases)
            {
                if (!second.LiveLeases.TryGetValue(pair.Key, out LeaseKind kind) || kind != pair.Value)
                {
                    return false;
                }
            }

            return true;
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
        private static bool IsLeaseCreationMethod(IMethodSymbol method, out LeaseKind kind)
        {
            kind = LeaseKind.Unknown;
            if (string.Equals(method.Name, "BorrowRead", StringComparison.Ordinal))
            {
                kind = LeaseKind.Read;
                return true;
            }

            if (string.Equals(method.Name, "BorrowWrite", StringComparison.Ordinal))
            {
                kind = LeaseKind.Write;
                return true;
            }

            return false;
        }
        private static bool IsLiveReadLease(StateBuilder state, ISymbol symbol)
        {
            int resourceId = state.GetBinding(symbol);
            if (resourceId < 0)
            {
                return false;
            }

            ResourceFacts? facts = state.GetFacts(resourceId);
            return facts != null
                && facts.LiveLeases.TryGetValue(symbol, out LeaseKind leaseKind)
                && leaseKind == LeaseKind.Read;
        }
        private static bool IsPureOrReadOnly(IMethodSymbol method, OwnershipSymbols symbols)
        {
            if (method.IsStatic)
            {
                return true;
            }

            if (symbols.IsLeaseType(method.ContainingType))
            {
                return true;
            }

            return symbols.HasPureOrReadOnlyAttribute(method) || method.IsReadOnly;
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
            ImmutableDictionary<ISymbol, LeaseKind>.Builder leases = ImmutableDictionary.CreateBuilder<ISymbol, LeaseKind>(SymbolEqualityComparer.Default);
            foreach (KeyValuePair<ISymbol, LeaseKind> pair in first.LiveLeases)
            {
                leases.Add(pair.Key, pair.Value);
            }

            foreach (KeyValuePair<ISymbol, LeaseKind> pair in second.LiveLeases.Where(pair => !leases.ContainsKey(pair.Key)))
            {
                leases.Add(pair.Key, pair.Value);
            }

            return new ResourceFacts
            {
                Flags = first.Flags | second.Flags,
                Owned = first.Owned || second.Owned,
                LiveLeases = leases.ToImmutable()
            };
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
                if (parameter == null || !analysisContext.Symbols.HasTransfersOwnership(parameter))
                {
                    ProcessOperation(argument, state, analysisContext, collectUses);
                    continue;
                }

                int transferred = GetResourceIdOfExpression(argument.Value, state, analysisContext, collectUses);
                if (transferred < 0)
                {
                    continue;
                }

                RecordTransferUseIfMoved(argument, transferred, state, analysisContext, collectUses);
                state.Transition(transferred, OwnerStates.Moved);
            }
        }
        private static int ProcessAssignment(
            ISimpleAssignmentOperation assignment,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (TryGetVariableReference(assignment.Target, out ISymbol? targetSymbol))
            {
                LeaseCreation? creation = TryGetLeaseCreation(assignment.Value, analysisContext.Symbols);
                if (creation != null)
                {
                    IOperation? receiver = GetLeaseReceiver(creation.Invocation);
                    int ownerResource = GetResourceIdOfExpression(receiver, state, analysisContext, collectUses);
                    if (ownerResource >= 0)
                    {
                        AddLease(state, ownerResource, targetSymbol!, creation.Kind, creation.Invocation, analysisContext, collectUses);
                        return -1;
                    }
                }

                int valueResource = ProcessOperation(assignment.Value, state, analysisContext, collectUses);
                if (valueResource >= 0)
                {
                    state.SetBinding(targetSymbol!, valueResource);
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
        private static void ProcessChildren(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            foreach (IOperation child in operation.ChildOperations)
            {
                ProcessOperation(child, state, analysisContext, collectUses);
            }
        }
        private static int ProcessFallbackOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (TryGetVariableReference(operation, out ISymbol? referencedSymbol))
            {
                return ProcessSymbolReference(operation, referencedSymbol!, state, analysisContext, collectUses);
            }
            if (TryGetWrappedOperand(operation, out IOperation? wrapped))
            {
                return ProcessOperation(wrapped!, state, analysisContext, collectUses);
            }
            ProcessChildren(operation, state, analysisContext, collectUses);
            return -1;
        }
        private static int ProcessInitializedVariable(
            ISymbol target,
            IOperation initializer,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            LeaseCreation? creation = TryGetLeaseCreation(initializer, analysisContext.Symbols);
            if (creation != null)
            {
                IOperation? receiver = GetLeaseReceiver(creation.Invocation);
                int ownerResource = GetResourceIdOfExpression(receiver, state, analysisContext, collectUses);
                if (ownerResource >= 0)
                {
                    AddLease(state, ownerResource, target, creation.Kind, creation.Invocation, analysisContext, collectUses);
                    return ownerResource;
                }
            }

            int valueResource = ProcessOperation(initializer, state, analysisContext, collectUses);
            if (valueResource >= 0)
            {
                state.SetBinding(target, valueResource);
            }
            return valueResource;
        }
        private static int ProcessInvocation(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            IMethodSymbol method = invocation.TargetMethod;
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
                if (invocation.Instance != null)
                {
                    ProcessOperation(invocation.Instance, state, analysisContext, collectUses);
                }
                ProcessArguments(invocation, state, analysisContext, collectUses);
                return CreateResource(invocation, state, analysisContext);
            }

            if (TryProcessLeaseCreation(invocation, method, state, analysisContext, collectUses))
            {
                return -1;
            }

            if (TryProcessLeaseDispose(invocation, method, state, analysisContext, collectUses))
            {
                return -1;
            }

            TryProcessReadLeaseWritesForInvocation(invocation, method, state, analysisContext, collectUses);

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

            foreach (IArgumentOperation argument in invocation.Arguments)
            {
                ProcessOperation(argument, state, analysisContext, collectUses);
            }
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
            if (original != null
                && original.Flags.HasFlag(OwnerStates.Moved)
                && collectUses)
            {
                bool uncertain = original.Flags != OwnerStates.Moved;
                analysisContext.RecordUse(invocation, invocation.Syntax.GetLocation(), uncertain);
            }

            if (original != null && original.LiveLeases.Count > 0 && collectUses)
            {
                analysisContext.RecordLeaseViolation(invocation);
            }
            state.Transition(targetResource, OwnerStates.Moved);
            int successor = analysisContext.GetOrCreateOperationResource(invocation);
            state.SetResource(successor, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Owned = owned,
                LiveLeases = ImmutableDictionary<ISymbol, LeaseKind>.Empty.WithComparers(SymbolEqualityComparer.Default)
            });
            return successor;
        }
        private static int ProcessObjectCreation(
            IObjectCreationOperation creation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            foreach (IArgumentOperation argument in creation.Arguments)
            {
                IParameterSymbol? parameter = argument.Parameter;
                if (parameter == null || !analysisContext.Symbols.HasTransfersOwnership(parameter))
                {
                    ProcessOperation(argument, state, analysisContext, collectUses);
                    continue;
                }

                int transferred = GetResourceIdOfExpression(argument.Value, state, analysisContext, collectUses);
                if (transferred < 0)
                {
                    continue;
                }

                RecordTransferUseIfMoved(argument, transferred, state, analysisContext, collectUses);
                state.Transition(transferred, OwnerStates.Moved);
            }

            foreach (IOperation child in creation.ChildOperations)
            {
                if (child is IArgumentOperation)
                {
                    continue;
                }
                ProcessOperation(child, state, analysisContext, collectUses);
            }

            return -1;
        }
        private static int ProcessOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (TryProcessVariableOperation(operation, state, analysisContext, collectUses))
            {
                return -1;
            }
            if (operation is ISimpleAssignmentOperation assignment)
            {
                if (ContainsReadLease(assignment.Target, state) && collectUses)
                {
                    analysisContext.RecordReadLeaseWrite(assignment);
                }
                return ProcessAssignment(assignment, state, analysisContext, collectUses);
            }
            if (TryProcessMutationOperation(operation, state, analysisContext, collectUses))
            {
                return -1;
            }
            if (operation is IInvocationOperation invocation)
            {
                return ProcessInvocation(invocation, state, analysisContext, collectUses);
            }
            if (operation is IObjectCreationOperation objectCreation)
            {
                return ProcessObjectCreation(objectCreation, state, analysisContext, collectUses);
            }
            if (operation is IPropertyReferenceOperation propertyReference)
            {
                return ProcessPropertyReference(propertyReference, state, analysisContext, collectUses);
            }

            return ProcessFallbackOperation(operation, state, analysisContext, collectUses);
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
            int valueResource = -1;
            bool initialized = false;
            foreach (IVariableDeclaratorOperation declarator in declaration.Declarators)
            {
                if (declarator.Initializer != null)
                {
                    valueResource = ProcessInitializedVariable(declarator.Symbol, declarator.Initializer.Value, state, analysisContext, collectUses);
                    initialized = true;
                }
                else if (declaration.Initializer != null)
                {
                    valueResource = ProcessInitializedVariable(declarator.Symbol, declaration.Initializer.Value, state, analysisContext, collectUses);
                    initialized = true;
                }
                else if (initialized)
                {
                    state.SetBinding(declarator.Symbol, valueResource);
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
                ProcessInitializedVariable(declarator.Symbol, declarator.Initializer.Value, state, analysisContext, collectUses);
            }
        }
        private static void RecordLeaseConflictIfNeeded(
            StateBuilder state,
            int ownerResource,
            LeaseKind kind,
            IInvocationOperation invocation,
            AnalysisContext analysisContext)
        {
            ResourceFacts? ownerFacts = state.GetFacts(ownerResource);
            if (ownerFacts == null)
            {
                return;
            }

            bool hasRead = ownerFacts.LiveLeases.Values.Contains(LeaseKind.Read);
            bool hasWrite = ownerFacts.LiveLeases.Values.Contains(LeaseKind.Write);
            if (kind == LeaseKind.Write && hasWrite)
            {
                analysisContext.RecordLeaseConflict(invocation, "AA1002");
            }
            else if (kind == LeaseKind.Read && hasWrite)
            {
                analysisContext.RecordLeaseConflict(invocation, "AA1003");
            }
            else if (kind == LeaseKind.Write && hasRead)
            {
                analysisContext.RecordLeaseConflict(invocation, "AA1003");
            }
        }
        private static void RecordTransferUseIfMoved(
            IArgumentOperation argument,
            int resourceId,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            ResourceFacts? facts = state.GetFacts(resourceId);
            if (facts == null || !facts.Flags.HasFlag(OwnerStates.Moved))
            {
                return;
            }

            if (!collectUses)
            {
                return;
            }

            bool uncertain = facts.Flags != OwnerStates.Moved;
            analysisContext.RecordUse(argument, argument.Syntax.GetLocation(), uncertain);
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
        private static LeaseCreation? TryGetLeaseCreation(IOperation value, OwnershipSymbols symbols)
        {
            if (value is not IInvocationOperation call)
            {
                return null;
            }

            if (!IsLeaseCreationMethod(call.TargetMethod, out LeaseKind kind))
            {
                return null;
            }

            if (!symbols.IsLeaseType(call.TargetMethod.ReturnType))
            {
                return null;
            }

            if (GetLeaseReceiver(call) == null)
            {
                return null;
            }

            return new LeaseCreation(call, kind);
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
                if (TryProcessDisposeTarget(invocation, targetResource, facts, state, analysisContext, collectUses))
                {
                    return true;
                }

                state.Transition(targetResource, OwnerStates.Released);
            }
            return true;
        }
        private static bool TryProcessDisposeTarget(
            IInvocationOperation invocation,
            int targetResource,
            ResourceFacts? facts,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (TryGetReferencedSymbol(invocation.Instance!, out ISymbol? targetSymbol)
                && targetSymbol != null
                && TryRemoveLiveLease(state, targetResource, targetSymbol))
            {
                return true;
            }

            if (facts != null && facts.LiveLeases.Count > 0 && collectUses)
            {
                analysisContext.RecordLeaseViolation(invocation);
            }

            return false;
        }
        private static bool TryProcessIncrementOrDecrement(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (operation is not IIncrementOrDecrementOperation increment)
            {
                return false;
            }

            IOperation operand = increment.Target;
            if (ContainsReadLease(operand, state) && collectUses)
            {
                analysisContext.RecordReadLeaseWrite(operation);
            }

            ProcessOperation(operand, state, analysisContext, collectUses);
            return true;
        }
        private static bool TryProcessLeaseCreation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (!IsLeaseCreationMethod(method, out LeaseKind leaseKind))
            {
                return false;
            }

            IOperation? receiver = GetLeaseReceiver(invocation);
            int ownerResource = GetResourceIdOfExpression(receiver, state, analysisContext, collectUses);
            if (ownerResource < 0)
            {
                return true;
            }

            RecordLeaseConflictIfNeeded(state, ownerResource, leaseKind, invocation, analysisContext);
            if (TryGetVariableReference(invocation, out ISymbol? targetSymbol) && targetSymbol != null)
            {
                AddLease(state, ownerResource, targetSymbol, leaseKind, invocation, analysisContext, collectUses);
            }
            return true;
        }
        private static bool TryProcessLeaseDispose(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (invocation.Instance == null
                || method.IsStatic
                || !string.Equals(method.Name, "Dispose", StringComparison.Ordinal)
                || method.Parameters.Length != 0)
            {
                return false;
            }

            if (invocation.Instance.Type is not ITypeSymbol instanceType
                || !analysisContext.Symbols.IsLeaseType(instanceType))
            {
                return false;
            }

            int leaseResource = GetResourceIdOfExpression(invocation.Instance, state, analysisContext, collectUses);
            return leaseResource >= 0
                && TryProcessDisposeTarget(invocation, leaseResource, state.GetFacts(leaseResource), state, analysisContext, collectUses);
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
        private static bool TryProcessMutationOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (operation is ICompoundAssignmentOperation compound)
            {
                if (ContainsReadLease(compound.Target, state) && collectUses)
                {
                    analysisContext.RecordReadLeaseWrite(compound);
                }

                ProcessOperation(compound.Value, state, analysisContext, collectUses);
                ProcessOperation(compound.Target, state, analysisContext, collectUses);
                return true;
            }

            return TryProcessIncrementOrDecrement(operation, state, analysisContext, collectUses);
        }
        private static void TryProcessReadLeaseArgument(
            IArgumentOperation argument,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            IParameterSymbol? parameter = argument.Parameter;
            if (parameter == null
                || (parameter.RefKind != RefKind.Ref && parameter.RefKind != RefKind.Out)
                || !ContainsReadLease(argument.Value, state)
                || !collectUses)
            {
                return;
            }

            analysisContext.RecordReadLeaseWrite(argument);
        }
        private static void TryProcessReadLeaseWritesForInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (invocation.Instance != null
                && !string.Equals(method.Name, "Dispose", StringComparison.Ordinal)
                && ContainsReadLease(invocation.Instance, state)
                && !IsPureOrReadOnly(method, analysisContext.Symbols)
                && collectUses)
            {
                analysisContext.RecordReadLeaseWrite(invocation);
            }

            foreach (IArgumentOperation argument in invocation.Arguments)
            {
                TryProcessReadLeaseArgument(argument, state, analysisContext, collectUses);
            }
        }
        private static bool TryProcessVariableOperation(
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
        private static bool TryRemoveLiveLease(
            StateBuilder state,
            int ownerResource,
            ISymbol leaseSymbol)
        {
            ResourceFacts? facts = state.GetFacts(ownerResource);
            if (facts == null || !facts.LiveLeases.ContainsKey(leaseSymbol))
            {
                return false;
            }

            ImmutableDictionary<ISymbol, LeaseKind> remaining = facts.LiveLeases
                .Where(pair => !SymbolEqualityComparer.Default.Equals(pair.Key, leaseSymbol))
                .ToImmutableDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    SymbolEqualityComparer.Default);

            state.SetResource(ownerResource, new ResourceFacts
            {
                Flags = facts.Flags,
                Owned = facts.Owned,
                LiveLeases = remaining
            });
            return true;
        }
        private sealed class AnalysisContext
        {
            private readonly List<OwnershipLeaseConflict> _leaseConflicts = new List<OwnershipLeaseConflict>();
            private readonly List<OwnershipLeaseViolation> _leaseViolations = new List<OwnershipLeaseViolation>();
            private readonly Dictionary<IOperation, int> _operationResources = new Dictionary<IOperation, int>();
            private readonly List<ReadLeaseWrite> _readLeaseWrites = new List<ReadLeaseWrite>();
            private readonly HashSet<IOperation> _recordedLeaseConflicts = new HashSet<IOperation>();
            private readonly HashSet<IOperation> _recordedLeaseViolations = new HashSet<IOperation>();
            private readonly HashSet<IOperation> _recordedReadLeaseWrites = new HashSet<IOperation>();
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
                    LeaseConflicts = ImmutableArray.CreateRange(_leaseConflicts),
                    LeaseViolations = ImmutableArray.CreateRange(_leaseViolations),
                    ReadLeaseWrites = ImmutableArray.CreateRange(_readLeaseWrites),
                    Uses = ImmutableArray.CreateRange(_uses)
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

            internal void RecordLeaseConflict(IOperation operation, string diagnosticId)
            {
                if (!_recordedLeaseConflicts.Add(operation))
                {
                    return;
                }

                _leaseConflicts.Add(new OwnershipLeaseConflict(operation.Syntax.GetLocation(), diagnosticId));
            }

            internal void RecordLeaseViolation(IOperation operation)
            {
                if (!_recordedLeaseViolations.Add(operation))
                {
                    return;
                }

                _leaseViolations.Add(new OwnershipLeaseViolation(operation.Syntax.GetLocation()));
            }

            internal void RecordReadLeaseWrite(IOperation operation)
            {
                if (!_recordedReadLeaseWrites.Add(operation))
                {
                    return;
                }

                _readLeaseWrites.Add(new ReadLeaseWrite(operation.Syntax.GetLocation()));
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
                        LiveLeases = facts.LiveLeases
                    });
                }
            }
        }
}
}
