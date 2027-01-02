// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

#pragma warning disable AA0014
namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Forward may-analysis over a control-flow graph for ownership tracking:
    /// live, moved, released and uncertain states through branches, loops and finally blocks.
    /// </summary>
    internal static class OwnershipFlowAnalysis
    {
        /// <summary>
        /// Runs the ownership flow analysis over a control-flow graph.
        /// </summary>
        /// <param name="cfg">The control-flow graph.</param>
        /// <param name="symbols">The ownership symbols resolver.</param>
        /// <param name="strict">Whether strict mode is enabled.</param>
        /// <returns>The ownership flow result.</returns>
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
            AnalyzeGraph(cfg, method, analysisContext, computeExitState: true, nullBranchResources: BuildNullBranchResources(cfg, analysisContext.Symbols));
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
        private static void AnalyzeGraph(
            ControlFlowGraph cfg,
            IMethodSymbol? method,
            AnalysisContext analysisContext,
            bool computeExitState,
            IReadOnlyDictionary<(int Source, int Destination), ISymbol>? nullBranchResources)
        {
            analysisContext.Method = method;
            List<int>[] successors = BuildSuccessors(cfg);
            OwnershipState?[] entries = ComputeFixedPoint(cfg, method, analysisContext, successors, nullBranchResources);
            CollectUses(cfg, entries, analysisContext);
            if (computeExitState)
            {
                analysisContext.ExitState = ComputeExitState(cfg, entries, analysisContext);
            }

            foreach (IMethodSymbol localFunction in cfg.LocalFunctions)
            {
                ControlFlowGraph? localCfg = cfg.GetLocalFunctionControlFlowGraphInScope(localFunction, CancellationToken.None);
                if (localCfg != null)
                {
                    AnalyzeGraph(localCfg, localFunction, analysisContext, computeExitState: false, BuildNullBranchResources(localCfg, analysisContext.Symbols));
                }
            }
        }
        private static bool AnyChildHasNullComparison(IOperation operation, out IBinaryOperation? binary)
        {
            foreach (IOperation child in operation.ChildOperations)
            {
                if (TryFindNullComparison(child, out binary))
                {
                    return true;
                }
            }

            binary = null;
            return false;
        }
        private static OwnershipState ApplyNullBranchRelease(
            int sourceOrdinal,
            int destinationOrdinal,
            OwnershipState state,
            IReadOnlyDictionary<(int Source, int Destination), ISymbol>? nullBranchResources)
        {
            if (nullBranchResources == null
                || !nullBranchResources.TryGetValue((sourceOrdinal, destinationOrdinal), out ISymbol? checkedSymbol)
                || !state.Bindings.TryGetValue(checkedSymbol, out int binding)
                || !state.Resources.TryGetValue(binding, out ResourceFacts? facts))
            {
                return state;
            }

            ImmutableDictionary<int, ResourceFacts>.Builder resources = state.Resources.ToBuilder();
            resources[binding] = new ResourceFacts
            {
                Flags = facts.Flags & ~OwnerStates.Live,
                Owned = facts.Owned,
                LiveLeases = facts.LiveLeases,
                Location = facts.Location
            };
            return new OwnershipState
            {
                Bindings = state.Bindings,
                Resources = resources.ToImmutable(),
                Captures = state.Captures
            };
        }
        private static bool BlockContainsDisposeOn(BasicBlock block, ISymbol symbol)
        {
            return block.Operations.Any(operation => TryFindDisposeOn(operation, symbol));
        }
        private static bool BranchContainsDispose(BasicBlock block, ISymbol symbol)
        {
            if (BlockContainsDisposeOn(block, symbol))
            {
                return true;
            }

            if (block.ConditionalSuccessor != null && block.ConditionalSuccessor.Destination != null && BlockContainsDisposeOn(block.ConditionalSuccessor.Destination, symbol))
            {
                return true;
            }

            return block.FallThroughSuccessor != null && block.FallThroughSuccessor.Destination != null && BlockContainsDisposeOn(block.FallThroughSuccessor.Destination, symbol);
        }
        private static Dictionary<(int Source, int Destination), ISymbol> BuildNullBranchResources(ControlFlowGraph cfg, OwnershipSymbols symbols)
        {
            Dictionary<(int Source, int Destination), ISymbol> nullBranchResources = new Dictionary<(int Source, int Destination), ISymbol>();
            foreach (BasicBlock block in cfg.Blocks)
            {
                if (block.ConditionalSuccessor == null && block.FallThroughSuccessor == null)
                {
                    continue;
                }

                if (TryGetNullCheck(cfg, block, symbols, out ISymbol? symbol, out ControlFlowBranch? nullBranch)
                    && symbol != null
                    && nullBranch != null
                    && nullBranch.Destination != null)
                {
                    nullBranchResources[(block.Ordinal, nullBranch.Destination.Ordinal)] = symbol;
                }
            }

            return nullBranchResources;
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
        private static OwnershipState ComputeExitState(
            ControlFlowGraph cfg,
            OwnershipState?[] entries,
            AnalysisContext analysisContext)
        {
            OwnershipState aggregate = OwnershipState.Empty;
            for (int ordinal = 0; ordinal < cfg.Blocks.Length; ordinal++)
            {
                BasicBlock block = cfg.Blocks[ordinal];
                if (block.FallThroughSuccessor == null && block.ConditionalSuccessor == null && entries[ordinal] != null)
                {
                    OwnershipState exit = ProcessBlock(block, entries[ordinal]!, analysisContext, collectUses: false);
                    aggregate = Join(aggregate, exit);
                }
            }

            return aggregate;
        }
        private static OwnershipState?[] ComputeFixedPoint(
            ControlFlowGraph cfg,
            IMethodSymbol? method,
            AnalysisContext analysisContext,
            List<int>[] successors,
            IReadOnlyDictionary<(int Source, int Destination), ISymbol>? nullBranchResources)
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
                foreach (int successor in successors[ordinal])
                {
                    OwnershipState edgeExit = ApplyNullBranchRelease(ordinal, successor, blockExit, nullBranchResources);
                    OwnershipState? existing = entries[successor];
                    OwnershipState joined = existing == null ? edgeExit : Join(existing, edgeExit);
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

            return entries;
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
                    LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default),
                    Location = parameter.Locations.Length > 0 ? parameter.Locations[0] : Location.None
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
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default),
                Location = operation.Syntax.GetLocation()
            });
            return resourceId;
        }
        private static bool FactsEqual(ResourceFacts first, ResourceFacts second)
        {
            return first.Flags == second.Flags
                && first.Owned == second.Owned
                && first.LiveLeases.SetEquals(second.LiveLeases);
        }
        private static IBinaryOperation? FindBinaryNullCheck(
            ControlFlowGraph cfg,
            BasicBlock block,
            OwnershipSymbols symbols,
            out ISymbol symbol)
        {
            symbol = null!;
            IBinaryOperation? binary = null;

            if (block.BranchValue is IBinaryOperation branchValue && IsNullComparison(branchValue))
            {
                binary = branchValue;
            }
            else
            {
                foreach (IOperation operation in block.Operations)
                {
                    if (TryFindNullComparison(operation, out binary))
                    {
                        break;
                    }
                }
            }

            if (binary != null && TryGetNullSymbol(binary, cfg, out symbol) && symbols.IsOwnerType(GetSymbolType(symbol)))
            {
                return binary;
            }

            symbol = null!;
            return null;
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
        private static BasicBlock? GetDisposeBranch(BasicBlock block, ISymbol symbol)
        {
            BasicBlock? conditional = block.ConditionalSuccessor == null ? null : block.ConditionalSuccessor.Destination;
            BasicBlock? fallThrough = block.FallThroughSuccessor == null ? null : block.FallThroughSuccessor.Destination;
            if (conditional != null && BranchContainsDispose(conditional, symbol))
            {
                return conditional;
            }
            if (fallThrough != null && BranchContainsDispose(fallThrough, symbol))
            {
                return fallThrough;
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
private static ControlFlowBranch? GetNullBranch(BasicBlock block, IBinaryOperation comparison)
        {
            bool isEquals = comparison.OperatorKind == BinaryOperatorKind.Equals;
            return isEquals ? block.ConditionalSuccessor : block.FallThroughSuccessor;
        }
        private static ControlFlowBranch? GetNullBranchFor(
            BasicBlock block,
            ISymbol symbol,
            IBinaryOperation binary)
        {
            BasicBlock? disposeBranch = GetDisposeBranch(block, symbol);
            ControlFlowBranch? conditional = block.ConditionalSuccessor;
            if (disposeBranch != null)
            {
                if (conditional != null && ReferenceEquals(conditional.Destination, disposeBranch))
                {
                    return block.FallThroughSuccessor;
                }

                return conditional;
            }

            return GetNullBranch(block, binary);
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

            IOperation? current = Unwrap(expression);
            if (current is IFlowCaptureReferenceOperation flowCaptureReference)
            {
                return state.GetCapture(flowCaptureReference.Id);
            }

            if (TryGetReferencedSymbol(expression, out ISymbol? symbol))
            {
                return state.GetBinding(symbol);
            }

            return ProcessOperation(expression, state, analysisContext, collectUses);
        }
        private static ITypeSymbol? GetSymbolType(ISymbol symbol)
        {
            return symbol switch
            {
                ILocalSymbol local => local.Type,
                IParameterSymbol parameter => parameter.Type,
                _ => null
            };
        }
        private static int HandleDispose(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            int targetResource = GetResourceIdOfExpression(invocation.Instance, state, analysisContext, collectUses: false);
            if (targetResource < 0)
            {
                return -1;
            }

            ResourceFacts? facts = state.GetFacts(targetResource);
            if (facts == null)
            {
                return -1;
            }

            if (collectUses)
            {
                analysisContext.RecordUse(invocation, invocation.Syntax.GetLocation(), facts.Flags, isDispose: true);
            }
            state.Transition(targetResource, OwnerStates.Released);
            return -1;
        }
        private static int HandleMove(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            int targetResource = GetResourceIdOfExpression(invocation.Instance, state, analysisContext, collectUses: false);
            if (targetResource < 0)
            {
                return -1;
            }

            ResourceFacts? facts = state.GetFacts(targetResource);
            if (facts == null)
            {
                return -1;
            }

            if (collectUses)
            {
                analysisContext.RecordUse(invocation, invocation.Syntax.GetLocation(), facts.Flags, isDispose: false);
            }
            if (facts.Flags.HasFlag(OwnerStates.Moved) || facts.Flags.HasFlag(OwnerStates.Released))
            {
                return -1;
            }

            return ProcessMoveInvocation(invocation, targetResource, state, analysisContext);
        }
        private static bool IsNullComparison(IBinaryOperation operation)
        {
            if (operation.OperatorKind != BinaryOperatorKind.Equals && operation.OperatorKind != BinaryOperatorKind.NotEquals)
            {
                return false;
            }
            return IsNullOperand(operation.LeftOperand) || IsNullOperand(operation.RightOperand);
        }
        private static bool IsNullOperand(IOperation? operation)
        {
            IOperation? current = Unwrap(operation);
            return current is ILiteralOperation literal && literal.ConstantValue.HasValue && literal.ConstantValue.Value == null;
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

            Dictionary<CaptureId, int> captures = new Dictionary<CaptureId, int>();
            foreach (KeyValuePair<CaptureId, int> pair in existing.Captures)
            {
                captures.Add(pair.Key, pair.Value);
            }

            MergeResources(incoming.Resources, resources);
            MergeBindings(incoming.Bindings, bindings, resources);
            MergeCaptures(incoming.Captures, captures, resources);

            return new OwnershipState
            {
                Bindings = ToImmutableBindings(bindings),
                Resources = ToImmutableResources(resources),
                Captures = ToImmutableCaptures(captures)
            };
        }
        private static ResourceFacts JoinFacts(ResourceFacts first, ResourceFacts second)
        {
            return new ResourceFacts
            {
                Flags = first.Flags | second.Flags,
                Owned = first.Owned || second.Owned,
                LiveLeases = first.LiveLeases.Union(second.LiveLeases),
                Location = first.Location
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

        private static void MergeCaptures(
            ImmutableDictionary<CaptureId, int> incoming,
            Dictionary<CaptureId, int> captures,
            Dictionary<int, ResourceFacts> resources)
        {
            foreach (KeyValuePair<CaptureId, int> pair in incoming)
            {
                if (!captures.TryGetValue(pair.Key, out int existingResource))
                {
                    captures.Add(pair.Key, pair.Value);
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
                        RecordTransferUse(argument.Value, transferred, state, analysisContext, collectUses);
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

            // A return is the block's fall-through branch with Return semantics; IReturnOperation does not
            // occur in a control-flow graph. For [ReturnsOwnership] methods, transition the returned resource
            // to Moved so it is not reported as abandoned at exit.
            ControlFlowBranch? fallThrough = block.FallThroughSuccessor;
            if (fallThrough != null
                && fallThrough.Semantics == ControlFlowBranchSemantics.Return
                && analysisContext.Method != null
                && analysisContext.Symbols.HasReturnsOwnership(analysisContext.Method)
                && block.BranchValue != null)
            {
                int returnedResource = GetResourceIdOfExpression(block.BranchValue, state, analysisContext, collectUses: false);
                if (returnedResource >= 0)
                {
                    state.Transition(returnedResource, OwnerStates.Moved);
                }
            }
            return state.ToState();
        }
        private static int ProcessDeclaration(
            IVariableDeclarationOperation declaration,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (declaration.Initializer == null)
            {
                return -1;
            }

            int valueResource = ProcessOperation(declaration.Initializer.Value, state, analysisContext, collectUses);
            if (valueResource < 0)
            {
                return -1;
            }

            foreach (IVariableDeclaratorOperation declarator in declaration.Declarators)
            {
                state.SetBinding(declarator.Symbol, valueResource);
            }
            return -1;
        }
        private static int ProcessDeclarator(
            IVariableDeclaratorOperation declarator,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (declarator.Initializer == null)
            {
                return -1;
            }

            int valueResource = ProcessOperation(declarator.Initializer.Value, state, analysisContext, collectUses);
            if (valueResource < 0)
            {
                return -1;
            }

            state.SetBinding(declarator.Symbol, valueResource);
            return -1;
        }
        private static int ProcessFlowCapture(
            IFlowCaptureOperation flowCapture,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            int valueResource = ProcessOperation(flowCapture.Value, state, analysisContext, collectUses);
            if (valueResource < 0)
            {
                valueResource = analysisContext.GetOrCreateCaptureResource(flowCapture.Id);
            }

            state.SetCapture(flowCapture.Id, valueResource);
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

            if (TryHandleDisposeInvocation(invocation, state, analysisContext, collectUses))
            {
                return -1;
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
        private static int ProcessInvocationOrAssignment(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            switch (operation)
            {
                case ISimpleAssignmentOperation assignment:
                    return ProcessAssignment(assignment, state, analysisContext, collectUses);

                case IInvocationOperation invocation:
                    return ProcessInvocation(invocation, state, analysisContext, collectUses);

                default:
                    return -1;
            }
        }
        private static int ProcessMoveInvocation(
            IInvocationOperation invocation,
            int targetResource,
            StateBuilder state,
            AnalysisContext analysisContext)
        {
            ResourceFacts? original = state.GetFacts(targetResource);
            bool owned = original != null && original.Owned;
            state.Transition(targetResource, OwnerStates.Moved);
            int successor = analysisContext.GetOrCreateOperationResource(invocation);
            state.SetResource(successor, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Owned = owned,
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default),
                Location = invocation.Syntax.GetLocation()
            });
            return successor;
        }
        private static int ProcessOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (operation is IVariableDeclarationGroupOperation
                or IVariableDeclarationOperation
                or IVariableDeclaratorOperation)
            {
                return ProcessVariableDeclaration(operation, state, analysisContext, collectUses);
            }

            if (operation is ISimpleAssignmentOperation or IInvocationOperation)
            {
                return ProcessInvocationOrAssignment(operation, state, analysisContext, collectUses);
            }

            if (operation is IConditionalAccessOperation conditionalAccess)
            {
                IOperation? whenNotNull = conditionalAccess.WhenNotNull;
                if (whenNotNull is IInvocationOperation conditionalInvocation
                    && TryHandleDisposeInvocation(conditionalInvocation, state, analysisContext, collectUses))
                {
                    return -1;
                }

                IOperation target = whenNotNull != null ? whenNotNull : conditionalAccess.Operation;
                return ProcessOperation(target, state, analysisContext, collectUses);
            }

            if (operation is IPropertyReferenceOperation
                or ILocalReferenceOperation
                or IParameterReferenceOperation
                or IConversionOperation
                or IParenthesizedOperation
                or IArgumentOperation
                or IFlowCaptureOperation
                or IFlowCaptureReferenceOperation)
            {
                return ProcessReference(operation, state, analysisContext, collectUses);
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
            if (!method.IsStatic && string.Equals(method.Name, "Move", StringComparison.Ordinal) && method.Parameters.Length == 0)
            {
                return HandleMove(invocation, state, analysisContext, collectUses);
            }

            if (!method.IsStatic && string.Equals(method.Name, "Dispose", StringComparison.Ordinal) && method.Parameters.Length == 0)
            {
                return HandleDispose(invocation, state, analysisContext, collectUses);
            }

            if (method.IsStatic
                && (string.Equals(method.Name, "Create", StringComparison.Ordinal)
                    || string.Equals(method.Name, "Adopt", StringComparison.Ordinal)))
            {
                ProcessInvocationOperands(invocation, state, analysisContext, collectUses);
                return CreateResource(invocation, state, analysisContext);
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
        private static int ProcessReference(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            switch (operation)
            {
                case IPropertyReferenceOperation propertyReference:
                    return ProcessPropertyReference(propertyReference, state, analysisContext, collectUses);

                case ILocalReferenceOperation localReference:
                    return ProcessSymbolReference(localReference, localReference.Local, state, analysisContext, collectUses);

                case IParameterReferenceOperation parameterReference:
                    return ProcessSymbolReference(parameterReference, parameterReference.Parameter, state, analysisContext, collectUses);

                case IConversionOperation conversion:
                    return ProcessOperation(conversion.Operand, state, analysisContext, collectUses);

                case IParenthesizedOperation parenthesized:
                    return ProcessOperation(parenthesized.Operand, state, analysisContext, collectUses);

                case IArgumentOperation argument:
                    return ProcessOperation(argument.Value, state, analysisContext, collectUses);

                case IFlowCaptureOperation flowCapture:
                    return ProcessFlowCapture(flowCapture, state, analysisContext, collectUses);

                case IFlowCaptureReferenceOperation flowCaptureReference:
                    return state.GetCapture(flowCaptureReference.Id);

                default:
                    return -1;
            }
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
                ResourceFacts? facts = state.GetFacts(resourceId);
                if (facts != null
                    && (facts.Flags.HasFlag(OwnerStates.Moved) || facts.Flags.HasFlag(OwnerStates.Released)))
                {
                    analysisContext.RecordUse(operation, operation.Syntax.GetLocation(), facts.Flags, isDispose: false);
                }
            }
            return resourceId;
        }
        private static int ProcessVariableDeclaration(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            switch (operation)
            {
                case IVariableDeclarationGroupOperation group:
                    foreach (IVariableDeclarationOperation declaration in group.Declarations)
                    {
                        ProcessOperation(declaration, state, analysisContext, collectUses);
                    }
                    return -1;

                case IVariableDeclarationOperation declaration:
                    return ProcessDeclaration(declaration, state, analysisContext, collectUses);

                case IVariableDeclaratorOperation declarator:
                    return ProcessDeclarator(declarator, state, analysisContext, collectUses);

                default:
                    return -1;
            }
        }
        private static void RecordTransferUse(
            IOperation operation,
            int resourceId,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (!collectUses)
            {
                return;
            }

            ResourceFacts? facts = state.GetFacts(resourceId);
            if (facts == null)
            {
                return;
            }

            analysisContext.RecordUse(operation, operation.Syntax.GetLocation(), facts.Flags, isDispose: false);
        }
        private static IOperation? ResolveFlowCapture(IOperation? operation, ControlFlowGraph cfg)
        {
            IFlowCaptureReferenceOperation? reference = operation as IFlowCaptureReferenceOperation;
            if (reference == null)
            {
                return operation;
            }

            foreach (BasicBlock block in cfg.Blocks)
            {
                foreach (IOperation candidate in block.Operations)
                {
                    IFlowCaptureOperation? capture = candidate as IFlowCaptureOperation;
                    if (capture != null && capture.Id.Equals(reference.Id))
                    {
                        return capture.Value;
                    }
                }
            }

            return operation;
        }
        private static bool StateEquals(OwnershipState first, OwnershipState second)
        {
            return BindingsEqual(first.Bindings, second.Bindings)
                && ResourcesEqual(first.Resources, second.Resources)
                && CapturesEqual(first.Captures, second.Captures);
        }

        private static bool BindingsEqual(ImmutableDictionary<ISymbol, int> first, ImmutableDictionary<ISymbol, int> second)
        {
            if (first.Count != second.Count)
            {
                return false;
            }

            foreach (KeyValuePair<ISymbol, int> pair in first)
            {
                if (!second.TryGetValue(pair.Key, out int value) || value != pair.Value)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool CapturesEqual(ImmutableDictionary<CaptureId, int> first, ImmutableDictionary<CaptureId, int> second)
        {
            if (first.Count != second.Count)
            {
                return false;
            }

            foreach (KeyValuePair<CaptureId, int> pair in first)
            {
                if (!second.TryGetValue(pair.Key, out int value) || value != pair.Value)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool ResourcesEqual(ImmutableDictionary<int, ResourceFacts> first, ImmutableDictionary<int, ResourceFacts> second)
        {
            if (first.Count != second.Count)
            {
                return false;
            }

            foreach (KeyValuePair<int, ResourceFacts> pair in first)
            {
                if (!second.TryGetValue(pair.Key, out ResourceFacts? value) || !FactsEqual(pair.Value, value))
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
        private static ImmutableDictionary<CaptureId, int> ToImmutableCaptures(Dictionary<CaptureId, int> captures)
        {
            ImmutableDictionary<CaptureId, int>.Builder builder = ImmutableDictionary.CreateBuilder<CaptureId, int>();
            foreach (KeyValuePair<CaptureId, int> pair in captures)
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
        private static bool TryFindDisposeOn(IOperation operation, ISymbol symbol)
        {
            if (operation is IInvocationOperation invocation
                && string.Equals(invocation.TargetMethod.Name, "Dispose", StringComparison.Ordinal)
                && invocation.Instance != null
                && TryGetReferencedSymbol(invocation.Instance, out ISymbol? instanceSymbol)
                && SymbolEqualityComparer.Default.Equals(instanceSymbol, symbol))
            {
                return true;
            }

            return operation.ChildOperations.Any(child => TryFindDisposeOn(child, symbol));
        }
        private static bool TryFindNullComparison(IOperation operation, out IBinaryOperation? binary)
        {
            binary = null;
            IOperation? current = Unwrap(operation);
            if (current is IBinaryOperation candidate && IsNullComparison(candidate))
            {
                binary = candidate;
                return true;
            }

            return current != null && AnyChildHasNullComparison(current, out binary);
        }
        private static bool TryGetLocalOrParameter(IOperation? operation, out ISymbol symbol)
        {
            IOperation? current = Unwrap(operation);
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
        private static bool TryGetNullCheck(
            ControlFlowGraph cfg,
            BasicBlock block,
            OwnershipSymbols symbols,
            out ISymbol symbol,
            out ControlFlowBranch? nullBranch)
        {
            symbol = null!;
            nullBranch = null;

            IBinaryOperation? binary = FindBinaryNullCheck(cfg, block, symbols, out symbol);
            if (binary != null)
            {
                nullBranch = GetNullBranchFor(block, symbol, binary);
                return true;
            }

            IIsNullOperation? isNull = block.BranchValue as IIsNullOperation;
            if (isNull != null
                && TryGetLocalOrParameter(ResolveFlowCapture(isNull.Operand, cfg), out symbol)
                && symbols.IsOwnerType(GetSymbolType(symbol)))
            {
                BasicBlock? disposeBranch = GetDisposeBranch(block, symbol);
                ControlFlowBranch? conditional = block.ConditionalSuccessor;
                if (disposeBranch != null)
                {
                    nullBranch = conditional != null && ReferenceEquals(conditional.Destination, disposeBranch)
                        ? block.FallThroughSuccessor
                        : conditional;
                }
                else
                {
                    nullBranch = conditional;
                }

                return true;
            }

            return false;
        }
        private static bool TryGetNullSymbol(IBinaryOperation binary, ControlFlowGraph cfg, out ISymbol symbol)
        {
            IOperation? operand = Unwrap(IsNullOperand(binary.LeftOperand) ? binary.RightOperand : binary.LeftOperand);
            return TryGetLocalOrParameter(ResolveFlowCapture(operand, cfg), out symbol);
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
        private static bool TryHandleDisposeInvocation(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            IMethodSymbol method = invocation.TargetMethod;
            if (invocation.Instance == null
                || !string.Equals(method.Name, "Dispose", StringComparison.Ordinal)
                || method.Parameters.Length != 0)
            {
                return false;
            }

            // Treat IDisposable.Dispose on an Owner<T> instance (e.g. the implicit Dispose from a `using`)
            // as a release when the instance resolves to a tracked Owner<T> resource.
            int targetResource = GetResourceIdOfExpression(invocation.Instance, state, analysisContext, collectUses: false);
            if (targetResource < 0)
            {
                return false;
            }

            HandleDispose(invocation, state, analysisContext, collectUses);
            return true;
        }
        private static IOperation? Unwrap(IOperation? operation)
        {
            IOperation? current = operation;
            while (current is IParenthesizedOperation or IConversionOperation or IFlowCaptureOperation)
            {
                if (current is IParenthesizedOperation parenthesized)
                {
                    current = parenthesized.Operand;
                }
                else if (current is IConversionOperation conversion)
                {
                    current = conversion.Operand;
                }
                else
                {
                    current = ((IFlowCaptureOperation)current).Value;
                }
            }
            return current;
        }
        private sealed class AnalysisContext
        {
            private readonly Dictionary<CaptureId, int> _captureResources = new Dictionary<CaptureId, int>();
            private readonly Dictionary<IOperation, int> _operationResources = new Dictionary<IOperation, int>();
            private readonly HashSet<IOperation> _recordedUses = new HashSet<IOperation>();
            private readonly List<OwnershipUse> _uses = new List<OwnershipUse>();
            private int _nextResourceId;
            private OwnershipState _aggregate = OwnershipState.Empty;

            internal AnalysisContext(OwnershipSymbols symbols, bool strict)
            {
                Symbols = symbols;
                Strict = strict;
            }

            internal OwnershipState ExitState { get; set; } = OwnershipState.Empty;

            internal IMethodSymbol? Method { get; set; }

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
                    ExitState = ExitState,
                    Uses = ImmutableArray.CreateRange(_uses)
                };
            }

            internal int GetOrCreateCaptureResource(CaptureId captureId)
            {
                if (_captureResources.TryGetValue(captureId, out int resourceId))
                {
                    return resourceId;
                }

                resourceId = AllocateResourceId();
                _captureResources.Add(captureId, resourceId);
                return resourceId;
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

            internal void RecordUse(IOperation operation, Location location, OwnerStates flags, bool isDispose)
            {
                if (!_recordedUses.Add(operation))
                {
                    return;
                }

                _uses.Add(new OwnershipUse(location, flags, isDispose));
            }
        }

        private sealed class StateBuilder
        {
            private readonly Dictionary<ISymbol, int> _bindings;
            private readonly Dictionary<CaptureId, int> _captures;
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

                _captures = new Dictionary<CaptureId, int>();
                foreach (KeyValuePair<CaptureId, int> pair in state.Captures)
                {
                    _captures.Add(pair.Key, pair.Value);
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

            internal int GetCapture(CaptureId captureId)
            {
                if (_captures.TryGetValue(captureId, out int resourceId))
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

            internal void SetCapture(CaptureId captureId, int resourceId)
            {
                _captures[captureId] = resourceId;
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

                ImmutableDictionary<CaptureId, int>.Builder captures = ImmutableDictionary.CreateBuilder<CaptureId, int>();
                foreach (KeyValuePair<CaptureId, int> pair in _captures)
                {
                    captures.Add(pair.Key, pair.Value);
                }

                return new OwnershipState
                {
                    Bindings = bindings.ToImmutable(),
                    Resources = resources.ToImmutable(),
                    Captures = captures.ToImmutable()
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
                        Location = facts.Location
                    });
                }
            }
        }
    }
}








