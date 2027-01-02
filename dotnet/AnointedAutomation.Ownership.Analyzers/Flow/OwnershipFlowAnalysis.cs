#pragma warning disable CA1506
#pragma warning disable CA1502
// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Forward may-analysis over a control-flow graph for ownership tracking:
    /// live, moved, released and uncertain states through branches, loops and finally blocks,
    /// with provenance for lease-derived and owner-bound values.
    /// </summary>
    internal static class OwnershipFlowAnalysis
    {

        /// <summary>
        /// Runs the flow analysis for one method body.
        /// </summary>
        /// <param name="cfg">The control-flow graph of the method body.</param>
        /// <param name="method">The method being analyzed.</param>
        /// <param name="symbols">The resolved ownership symbols.</param>
        /// <param name="strict">True when strict mode is enabled.</param>
        /// <param name="cancellationToken">The cancellation token for the analysis.</param>
        /// <returns>The flow result, including the escape sites recorded while flowing.</returns>
        public static OwnershipFlowResult Run(
            ControlFlowGraph cfg,
            IMethodSymbol method,
            OwnershipSymbols symbols,
            bool strict,
            CancellationToken cancellationToken)
        {
            if (cfg == null)
            {
                throw new ArgumentNullException(nameof(cfg));
            }
            if (method == null)
            {
                throw new ArgumentNullException(nameof(method));
            }
            if (symbols == null)
            {
                throw new ArgumentNullException(nameof(symbols));
            }

            AnalysisContext analysisContext = new AnalysisContext(symbols, strict);            AnalyzeGraph(cfg, method, analysisContext, cancellationToken);
            return analysisContext.CreateResult();
        }

        /// <summary>
        /// Finds the operation block that contains the method body, skipping parameter initializers
        /// and other operation blocks that belong to the same symbol.
        /// </summary>
        internal static IOperation? FindBodyBlock(OperationBlockAnalysisContext context, IMethodSymbol method)
        {
            SyntaxNode? body = GetBodySyntax(method);
            if (body == null)
            {
                if (context.OperationBlocks.Length == 0)
                {
                    return null;
                }
                return context.OperationBlocks[0];
            }

            return context.OperationBlocks.FirstOrDefault(
                operation => operation.Syntax is { } syntax
                    && (syntax.Span.Contains(body.Span) || body.Span.Contains(syntax.Span)));
        }

        /// <summary>
        /// Gets the syntax node that defines a method or local function body.
        /// </summary>
        internal static SyntaxNode? GetBodySyntax(IMethodSymbol method)
        {
            foreach (SyntaxReference reference in method.DeclaringSyntaxReferences)
            {
                SyntaxNode? body = GetBody(reference.GetSyntax());
                if (body != null)
                {
                    return body;
                }
            }

            return null;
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
            CancellationToken cancellationToken,
            OwnershipState? seedState = null,
            bool addAggregate = true)
        {
            List<int>[] successors = BuildSuccessors(cfg);
            if (method == null)
            {
                throw new ArgumentNullException(nameof(method));
            }

            int startOrdinal = FindBodyBlockOrdinal(cfg, method);
            OwnershipState initialState;
            if (seedState != null)
            {
                initialState = seedState;
            }
            else
            {
                initialState = CreateInitialState(method, analysisContext);
            }
            OwnershipState?[] entries = ComputeFixedPoint(
                cfg,
                method,
                analysisContext,
                successors,
                startOrdinal,
                initialState,
                cancellationToken,
                recordEscapes: true);
            CollectUses(
                cfg,
                entries,
                analysisContext,
                cancellationToken,
                method,
                recordEscapes: false,
                addAggregate: addAggregate);

            foreach (IMethodSymbol localFunction in cfg.LocalFunctions)
            {
                OwnershipState localSeed;
                if (localFunction.IsStatic)
                {
                    localSeed = OwnershipState.Empty;
                }
                else if (entries.Length > 0 && entries[0] != null)
                {
                    localSeed = entries[0]!;
                }
                else
                {
                    localSeed = CreateInitialState(method, analysisContext);
                }
                ControlFlowGraph? localCfg = cfg.GetLocalFunctionControlFlowGraphInScope(localFunction, cancellationToken);
                AnalyzeNestedFunction(
                    localFunction,
                    localSeed,
                    localCfg,
                    null,
                    localFunction.IsStatic,
                    analysisContext,
                    cancellationToken,
                    recordEscapes: true,
                    collectUses: false);
            }
        }

        private static void AnalyzeNestedFunction(
            IMethodSymbol nestedMethod,
            OwnershipState seedState,
            ControlFlowGraph? nestedCfg,
            IOperation? nestedBody,
            bool isStatic,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses)
        {
            OwnershipState initialState = CreateInitialState(nestedMethod, analysisContext, seedState);
            bool wasNested = analysisContext.IsNested;
            HashSet<ISymbol>? previousOuterSymbols = analysisContext.OuterSymbols;
            bool previousStatic = analysisContext.NestedIsStatic;
            analysisContext.IsNested = true;
            analysisContext.OuterSymbols = new HashSet<ISymbol>(seedState.Bindings.Keys, SymbolEqualityComparer.Default);
            analysisContext.NestedIsStatic = isStatic;
            try
            {
                if (nestedCfg != null)
                {
                    AnalyzeGraph(
                        nestedCfg,
                        nestedMethod,
                        analysisContext,
                        cancellationToken,
                        seedState: initialState,
                        addAggregate: false);
                }
                else if (nestedBody != null)
                {
                    StateBuilder state = new StateBuilder(initialState);
                    ProcessOperation(
                        nestedBody,
                        state,
                        analysisContext,
                        cancellationToken,
                        recordEscapes,
                        collectUses,
                        cfg: null,
                        currentMethod: nestedMethod);
                }
            }
            finally
            {
                analysisContext.IsNested = wasNested;
                analysisContext.OuterSymbols = previousOuterSymbols;
                analysisContext.NestedIsStatic = previousStatic;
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

        private static void CollectUses(
            ControlFlowGraph cfg,
            OwnershipState?[] entries,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            IMethodSymbol? method,
            bool recordEscapes,
            bool addAggregate)
        {
                        OwnershipState aggregate = OwnershipState.Empty;
            for (int ordinal = 0; ordinal < cfg.Blocks.Length; ordinal++)
            {
                OwnershipState? entry = entries[ordinal];
                if (entry == null)
                {
                    continue;
                }

                OwnershipState blockExit = ProcessBlock(
                    cfg.Blocks[ordinal],
                    entry,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses: true,
                    cfg,
                    method);
                aggregate = Join(aggregate, blockExit, analysisContext);
            }

            if (addAggregate)
            {
                analysisContext.AddAggregate(aggregate);
            }
        }

        private static OwnershipState?[] ComputeFixedPoint(
            ControlFlowGraph cfg,
            IMethodSymbol? method,
            AnalysisContext analysisContext,
            List<int>[] successors,
            int startOrdinal,
            OwnershipState initialState,
            CancellationToken cancellationToken,
            bool recordEscapes)
        {
            OwnershipState?[] entries = new OwnershipState?[cfg.Blocks.Length];
            bool[] inQueue = new bool[cfg.Blocks.Length];
            Queue<int> queue = new Queue<int>();
            entries[startOrdinal] = initialState;
            queue.Enqueue(startOrdinal);
            inQueue[startOrdinal] = true;
            while (queue.Count > 0)
            {
                int ordinal = queue.Dequeue();
                inQueue[ordinal] = false;
                OwnershipState blockExit = ProcessBlock(
                    cfg.Blocks[ordinal],
                    entries[ordinal]!,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses: false,
                    cfg,
                    method);
                EnqueueSuccessors(successors[ordinal], blockExit, entries, inQueue, queue, analysisContext);
            }

            return entries;
        }

        private static bool ContainsBodySyntax(IEnumerable<IOperation> operations, SyntaxNode body)
        {
            return operations.Any(
                operation => operation.Syntax is { } syntax
                    && (syntax.Span.Contains(body.Span) || body.Span.Contains(syntax.Span)));
        }

        private static OwnershipState CreateInitialState(
            IMethodSymbol? method,
            AnalysisContext analysisContext,
            OwnershipState? seed = null)
        {
            Dictionary<ISymbol, int> bindings = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
            Dictionary<int, ResourceFacts> resources = new Dictionary<int, ResourceFacts>();
            if (seed != null)
            {
                foreach (KeyValuePair<ISymbol, int> pair in seed.Bindings)
                {
                    bindings.Add(pair.Key, pair.Value);
                }

                foreach (KeyValuePair<int, ResourceFacts> pair in seed.Resources)
                {
                    resources.Add(pair.Key, pair.Value);
                }
            }

            if (!resources.ContainsKey(analysisContext.NoneResourceId))
            {
                resources.Add(analysisContext.NoneResourceId, analysisContext.NoneFacts);
            }
            if (method == null)
            {
                return new OwnershipState
                {
                    Bindings = ToImmutableBindings(bindings),
                    Resources = ToImmutableResources(resources)
                };
            }

            foreach (IParameterSymbol parameter in method.Parameters)
            {
                int resourceId;
                if (OwnershipSymbols.IsOwnerType(parameter.Type))
                {
                    resourceId = analysisContext.AllocateResourceId();
                    resources.Add(resourceId, new ResourceFacts
                    {
                        Flags = OwnerStates.Live,
                        Provenance = Provenance.Owner,
                        Owned = OwnershipSymbols.HasTransfersOwnership(parameter),
                        IsCopy = false,
                        LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
                    });
                }
                else if (OwnershipSymbols.IsLeaseType(parameter.Type))
                {
                    resourceId = analysisContext.AllocateResourceId();
                    resources.Add(resourceId, new ResourceFacts
                    {
                        Flags = OwnerStates.Live,
                        Provenance = Provenance.Lease,
                        Owned = false,
                        IsCopy = false,
                        LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
                    });
                }
                else
                {
                    resourceId = analysisContext.NoneResourceId;
                }

                bindings[parameter] = resourceId;
            }

            return new OwnershipState
            {
                Bindings = ToImmutableBindings(bindings),
                Resources = ToImmutableResources(resources)
            };
        }

        private static int CreateResource(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            Provenance provenance,
            bool owned)
        {
            int resourceId = analysisContext.GetOrCreateOperationResource(operation);
            state.SetResource(resourceId, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Provenance = provenance,
                Owned = owned,
                IsCopy = false,
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
            });
            return resourceId;
        }

        private static void EnqueueSuccessors(
            List<int> successors,
            OwnershipState blockExit,
            OwnershipState?[] entries,
            bool[] inQueue,
            Queue<int> queue,
            AnalysisContext analysisContext)
        {
            foreach (int successor in successors)
            {
                OwnershipState? existing = entries[successor];
                OwnershipState joined = existing == null ? blockExit : Join(existing, blockExit, analysisContext);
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
                && first.IsCopy == second.IsCopy
                && first.Provenance == second.Provenance
                && first.LiveLeases.SetEquals(second.LiveLeases);
        }

        /// <summary>
        /// Finds the block that contains the method body, skipping parameter initializers and other
        /// operation blocks that belong to the same symbol.
        /// </summary>
        private static int FindBodyBlockOrdinal(ControlFlowGraph cfg, IMethodSymbol method)
        {
            SyntaxNode? body = GetBodySyntax(method);
            if (body == null)
            {
                return 0;
            }

            BasicBlock? found = cfg.Blocks.FirstOrDefault(block => ContainsBodySyntax(block.Operations, body));
            return found == null ? 0 : found.Ordinal;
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

        private static int GetArrayCreationResource(
            IArrayCreationOperation arrayCreation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            Provenance provenance = Provenance.None;
            bool allCopies = true;
            IArrayInitializerOperation? initializer = arrayCreation.Initializer;
            if (initializer != null)
            {
                foreach (IOperation element in initializer.ElementValues)
                {
                    int elementResource = GetOrCreateResource(
                        element,
                        state,
                        analysisContext,
                        cancellationToken,
                        recordEscapes,
                        collectUses,
                        cfg);
                    provenance = JoinProvenance(provenance, GetResourceProvenance(elementResource, state));
                    if (!OwnershipSymbols.IsCopyType(element.Type))
                    {
                        allCopies = false;
                    }
                }
            }
            if (provenance == Provenance.None || (provenance == Provenance.Lease && allCopies))
            {
                provenance = Provenance.None;
            }
            return GetOrCreateSyntheticResource(arrayCreation, provenance, state, analysisContext);
        }

        private static SyntaxNode? GetBody(SyntaxNode node)
        {
            switch (node)
            {
                case MethodDeclarationSyntax methodDeclaration:
                    if (methodDeclaration.Body != null)
                    {
                        return methodDeclaration.Body;
                    }
                    return methodDeclaration.ExpressionBody;
                case LocalFunctionStatementSyntax localFunction:
                    if (localFunction.Body != null)
                    {
                        return localFunction.Body;
                    }
                    return localFunction.ExpressionBody;
                case ConstructorDeclarationSyntax constructor:
                    if (constructor.Body != null)
                    {
                        return constructor.Body;
                    }
                    return constructor.ExpressionBody;
                case OperatorDeclarationSyntax operatorDeclaration:
                    if (operatorDeclaration.Body != null)
                    {
                        return operatorDeclaration.Body;
                    }
                    return operatorDeclaration.ExpressionBody;
                default:
                    return null;
            }
        }

        private static int GetConditionalAccessResource(
            IConditionalAccessOperation conditionalAccess,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            Provenance provenance = JoinProvenance(
                GetResourceProvenance(GetOrCreateResource(
                    conditionalAccess.Operation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg), state),
                GetResourceProvenance(GetOrCreateResource(
                    conditionalAccess.WhenNotNull,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg), state));
            if (OwnershipSymbols.IsCopyType(conditionalAccess.Type))
            {
                provenance = Provenance.None;
            }
            return GetOrCreateSyntheticResource(conditionalAccess, provenance, state, analysisContext);
        }

        private static int GetConditionalResource(
            IConditionalOperation conditional,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            int trueResource = GetOrCreateResource(
                conditional.WhenTrue,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            int falseResource = GetOrCreateResource(
                conditional.WhenFalse,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            Provenance provenance = JoinProvenance(
                GetResourceProvenance(trueResource, state),
                GetResourceProvenance(falseResource, state));
            if (OwnershipSymbols.IsCopyType(conditional.Type))
            {
                provenance = Provenance.None;
            }
            return GetOrCreateSyntheticResource(conditional, provenance, state, analysisContext);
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

        private static int GetOrCreateLeaseValueResource(
            IPropertyReferenceOperation propertyReference,
            int instanceResource,
            StateBuilder state,
            AnalysisContext analysisContext)
        {
            (IOperation, int) key = ((IOperation)propertyReference, instanceResource);
            if (analysisContext.TryGetLeaseValueResource(key, out int existing))
            {
                return existing;
            }

            int resourceId = analysisContext.AllocateResourceId();
            state.SetResource(resourceId, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Provenance = Provenance.Lease,
                Owned = false,
                IsCopy = OwnershipSymbols.IsCopyType(propertyReference.Property.Type),
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
            });
            analysisContext.AddLeaseValueResource(key, resourceId);
            return resourceId;
        }

        private static int GetOrCreateResource(
            IOperation? operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (operation == null)
            {
                return -1;
            }
            if (TryGetPrimaryResource(
                    operation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    out int primaryResource))
            {
                return primaryResource;
            }
            if (operation is IArrayCreationOperation arrayCreation)
            {
                return GetArrayCreationResource(
                    arrayCreation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
            }
            if (operation is IObjectCreationOperation creation)
            {
                ProcessObjectCreation(
                    creation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return -1;
            }

            ProcessOperation(
                operation,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg,
                null);
            return -1;
        }

        private static int GetOrCreateSyntheticResource(
            IOperation operation,
            Provenance provenance,
            StateBuilder state,
            AnalysisContext analysisContext)
        {
            if (analysisContext.TryGetSyntheticResource(operation, out int existing))
            {
                return existing;
            }

            int resourceId = analysisContext.AllocateResourceId();
            state.SetResource(resourceId, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Provenance = provenance,
                Owned = provenance == Provenance.Owner,
                IsCopy = provenance == Provenance.None || OwnershipSymbols.IsCopyType(operation.Type),
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
            });
            analysisContext.AddSyntheticResource(operation, resourceId);
            return resourceId;
        }

        private static int GetPrimitiveResource(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (operation is IConversionOperation conversion)
            {
                return GetOrCreateResource(
                    conversion.Operand,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
            }
            if (operation is IParenthesizedOperation parenthesized)
            {
                return GetOrCreateResource(
                    parenthesized.Operand,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
            }
            if (operation is ILocalReferenceOperation localReference)
            {
                int localResource = state.GetBinding(localReference.Local);
                RecordNestedCaptureIfNeeded(operation, localReference.Local, state, analysisContext);
                if (collectUses)
                {
                    RecordUseIfMoved(operation, localResource, state, analysisContext);
                }
                return localResource;
            }
            if (operation is IParameterReferenceOperation parameterReference)
            {
                int parameterResource = state.GetBinding(parameterReference.Parameter);
                RecordNestedCaptureIfNeeded(operation, parameterReference.Parameter, state, analysisContext);
                if (collectUses)
                {
                    RecordUseIfMoved(operation, parameterResource, state, analysisContext);
                }
                return parameterResource;
            }
            return -1;
        }

        private static int GetResourceIdOfExpression(
            IOperation? expression,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (expression == null)
            {
                return -1;
            }

            if (TryGetReferencedSymbol(expression, out ISymbol? symbol))
            {
                return state.GetBinding(symbol);
            }

            return GetOrCreateResource(
                expression,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
        }

        private static Provenance GetResourceProvenance(int resourceId, StateBuilder state)
        {
            ResourceFacts? facts = state.GetFacts(resourceId);
            if (facts == null)
            {
                return Provenance.None;
            }
            return facts.Provenance;
        }

        private static int GetTupleResource(
            ITupleOperation tuple,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            Provenance provenance = Provenance.None;
            foreach (IOperation element in tuple.Elements)
            {
                int elementResource = GetOrCreateResource(
                    element,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                provenance = JoinProvenance(provenance, GetResourceProvenance(elementResource, state));
            }
            if (OwnershipSymbols.IsCopyType(tuple.Type))
            {
                provenance = Provenance.None;
            }
            return GetOrCreateSyntheticResource(tuple, provenance, state, analysisContext);
        }

        private static bool IsMetadataMethod(IMethodSymbol? method)
        {
            return method != null && method.DeclaringSyntaxReferences.IsEmpty;
        }

        private static bool IsOwnedField(IFieldSymbol? field)
        {
            return field != null && OwnershipSymbols.HasOwnershipAttribute(field, "OwnedField");
        }

        private static bool IsStructuredExit(ControlFlowBranch? branch)
        {
            return branch != null && branch.Semantics == ControlFlowBranchSemantics.StructuredExceptionHandling;
        }

        /// <summary>
        /// Joins two states. A local that refers to different resources on the two paths gets a phi
        /// resource built from the facts of the resources it actually refers to, so a move of the old
        /// resource does not poison the new one.
        /// </summary>
        private static OwnershipState Join(OwnershipState existing, OwnershipState incoming, AnalysisContext analysisContext)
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

            foreach (KeyValuePair<int, ResourceFacts> pair in incoming.Resources)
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

            foreach (KeyValuePair<ISymbol, int> pair in incoming.Bindings)
            {
                if (!bindings.TryGetValue(pair.Key, out int existingResource))
                {
                    bindings.Add(pair.Key, pair.Value);
                    continue;
                }

                if (existingResource == pair.Value)
                {
                    continue;
                }

                if (!existing.Resources.TryGetValue(existingResource, out ResourceFacts? firstFacts))
                {
                    continue;
                }

                if (!incoming.Resources.TryGetValue(pair.Value, out ResourceFacts? secondFacts))
                {
                    continue;
                }

                int phi = analysisContext.GetOrCreatePhiResource(
                    pair.Key,
                    JoinFacts(firstFacts, secondFacts),
                    resources);
                bindings[pair.Key] = phi;
            }

            return new OwnershipState
            {
                Bindings = ToImmutableBindings(bindings),
                Resources = ToImmutableResources(resources)
            };
        }

        private static ResourceFacts JoinFacts(ResourceFacts first, ResourceFacts second)
        {
            Provenance provenance = JoinProvenance(first.Provenance, second.Provenance);
            return new ResourceFacts
            {
                Flags = first.Flags | second.Flags,
                Owned = first.Owned || second.Owned,
                Provenance = provenance,
                IsCopy = first.IsCopy && second.IsCopy,
                LiveLeases = first.LiveLeases.Union(second.LiveLeases)
            };
        }

        private static Provenance JoinProvenance(Provenance first, Provenance second)
        {
            if (first == Provenance.Owner || second == Provenance.Owner)
            {
                return Provenance.Owner;
            }
            if (first == Provenance.Lease || second == Provenance.Lease)
            {
                return Provenance.Lease;
            }
            return Provenance.None;
        }

        private static void ProcessArgument(
            IArgumentOperation argument,
            IMethodSymbol? method,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            IParameterSymbol? parameter = argument.Parameter;
            int valueResource = GetOrCreateResource(
                argument.Value,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            if (parameter == null)
            {
                return;
            }

            if (parameter.RefKind == RefKind.Out)
            {
                // The caller receives the value; an out argument is not an escape and does not move it.
                return;
            }

            if (OwnershipSymbols.HasTransfersOwnership(parameter))
            {
                if (valueResource >= 0)
                {
                    state.Transition(valueResource, OwnerStates.Moved);
                }
                return;
            }

            if (parameter.RefKind == RefKind.Ref)
            {
                RecordEscape(
                    EscapeSiteKind.OutParameter,
                    argument.Value,
                    valueResource,
                    state,
                    analysisContext,
                    false);
                return;
            }

            if (recordEscapes && analysisContext.Strict && IsMetadataMethod(method))
            {
                RecordEscape(
                    EscapeSiteKind.MetadataCall,
                    argument.Value,
                    valueResource,
                    state,
                    analysisContext,
                    false);
            }
        }

        private static void ProcessArguments(
            ImmutableArray<IArgumentOperation> arguments,
            IMethodSymbol? method,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            foreach (IArgumentOperation argument in arguments)
            {
                ProcessArgument(
                    argument,
                    method,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
            }
        }

        private static OwnershipState ProcessBlock(
            BasicBlock block,
            OwnershipState entry,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph cfg,
            IMethodSymbol? method)
        {
            StateBuilder state = new StateBuilder(entry);
            foreach (IOperation operation in block.Operations)
            {
                ProcessBlockOperation(
                    operation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    method);
            }

            int branchResource = -1;
            if (block.BranchValue != null)
            {
                branchResource = ProcessOperation(
                    block.BranchValue,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    method);
            }

            if (recordEscapes
                && block.BranchValue != null
                && block.FallThroughSuccessor != null
                && block.FallThroughSuccessor.Semantics == ControlFlowBranchSemantics.Return)
            {
                bool accepted = method != null && OwnershipSymbols.HasReturnsOwnership(method);
                RecordEscape(
                    EscapeSiteKind.Return,
                    block.BranchValue,
                    branchResource,
                    state,
                    analysisContext,
                    accepted);
            }
            return state.ToState();
        }

        private static void ProcessBlockOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph cfg,
            IMethodSymbol? method)
        {
            if (operation is IFlowAnonymousFunctionOperation flowAnonymousFunction)
            {
                if (recordEscapes && !collectUses)
                {
                    ControlFlowGraph? anonymousCfg = cfg.GetAnonymousFunctionControlFlowGraph(flowAnonymousFunction, cancellationToken);
                    AnalyzeNestedFunction(
                        flowAnonymousFunction.Symbol,
                        state.ToState(),
                        anonymousCfg,
                        null,
                        flowAnonymousFunction.Symbol.IsStatic,
                        analysisContext,
                        cancellationToken,
                        recordEscapes,
                        collectUses);
                }
                return;
            }

            ProcessOperation(
                operation,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg,
                method);
        }

        private static int ProcessInvocation(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            IMethodSymbol method = invocation.TargetMethod;
            if (OwnershipSymbols.IsOwnerType(method.ContainingType))
            {
                int ownerResult = ProcessOwnerInvocation(
                    invocation,
                    method,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                if (ownerResult != int.MinValue)
                {
                    return ownerResult;
                }
            }

            if (OwnershipSymbols.HasReturnsOwnership(method))
            {
                if (invocation.Instance != null)
                {
                    ProcessOperation(
                        invocation.Instance,
                        state,
                        analysisContext,
                        cancellationToken,
                        recordEscapes,
                        collectUses,
                        cfg,
                        method);
                }
                ProcessArguments(
                    invocation.Arguments,
                    method,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return CreateResource(invocation, state, analysisContext, Provenance.Owner, owned: true);
            }

            if (invocation.Instance != null)
            {
                ProcessOperation(
                    invocation.Instance,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    method);
            }
            ProcessArguments(
                invocation.Arguments,
                method,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            return -1;
        }

        private static void ProcessInvocationOperands(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (invocation.Instance != null)
            {
                ProcessOperation(
                    invocation.Instance,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    null);
            }
            ProcessArguments(
                invocation.Arguments,
                invocation.TargetMethod,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
        }

        private static int ProcessMoveInvocation(
            IInvocationOperation invocation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            int targetResource = GetResourceIdOfExpression(
                invocation.Instance,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            if (targetResource < 0)
            {
                return -1;
            }

            ResourceFacts? original = state.GetFacts(targetResource);
            bool owned = original != null && original.Owned;
            state.Transition(targetResource, OwnerStates.Moved);
            int successor = analysisContext.GetOrCreateOperationResource(invocation);
            state.SetResource(successor, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Provenance = Provenance.Owner,
                Owned = owned,
                IsCopy = false,
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
            });
            return successor;
        }

        private static int ProcessObjectCreation(
            IObjectCreationOperation creation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            ProcessArguments(
                creation.Arguments,
                creation.Constructor,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            if (creation.Initializer != null)
            {
                ProcessOperation(
                    creation.Initializer,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    creation.Constructor);
            }
            return -1;
        }

        private static int ProcessOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg,
            IMethodSymbol? currentMethod)
        {
            if (TryProcessStatementOperation(
                operation,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg,
                out int statementResult))
            {
                return statementResult;
            }
            if (operation is IInvocationOperation invocation)
            {
                return ProcessInvocation(
                    invocation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
            }
            if (operation is IObjectCreationOperation creation)
            {
                return ProcessObjectCreation(
                    creation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
            }
            if (operation is IPropertyReferenceOperation propertyReference)
            {
                return ProcessPropertyReference(
                    propertyReference,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
            }
            if (operation is IReturnOperation returnOperation)
            {
                ProcessReturn(
                    returnOperation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    currentMethod);
                return -1;
            }
            if (operation is IFlowAnonymousFunctionOperation flowAnonymousFunction)
            {
                if (recordEscapes && !collectUses && cfg != null)
                {
                    ControlFlowGraph? anonymousCfg = cfg.GetAnonymousFunctionControlFlowGraph(flowAnonymousFunction, cancellationToken);
                    AnalyzeNestedFunction(
                        flowAnonymousFunction.Symbol,
                        state.ToState(),
                        anonymousCfg,
                        null,
                        flowAnonymousFunction.Symbol.IsStatic,
                        analysisContext,
                        cancellationToken,
                        recordEscapes,
                        collectUses);
                }
                return -1;
            }
            if (TryProcessNestedFunction(
                    operation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg))
            {
                return -1;
            }
            if (TryGetVariableReference(operation, out ISymbol? referencedSymbol))
            {
                return ProcessSymbolReference(
                    operation,
                    referencedSymbol!,
                    state,
                    analysisContext,
                    collectUses);
            }
            if (TryGetWrappedOperand(operation, out IOperation? wrapped))
            {
                return ProcessOperation(
                    wrapped!,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    currentMethod);
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                ProcessOperation(
                    child,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    currentMethod);
            }
            return -1;
        }

        private static int ProcessOwnerInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (TryProcessMoveInvocation(invocation, method, state, analysisContext, cancellationToken, recordEscapes, collectUses, cfg, out int moved))
            {
                return moved;
            }
            if (TryProcessDisposeInvocation(invocation, method, state, analysisContext, cancellationToken, recordEscapes, collectUses, cfg))
            {
                return -1;
            }
            if (TryProcessCreateOrAdoptInvocation(invocation, method, state, analysisContext, cancellationToken, recordEscapes, collectUses, cfg, out int created))
            {
                return created;
            }

            return int.MinValue;
        }

        private static int ProcessPropertyReference(
            IPropertyReferenceOperation propertyReference,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (propertyReference.Instance != null)
            {
                ProcessOperation(
                    propertyReference.Instance,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    null);
            }
            foreach (IArgumentOperation argument in propertyReference.Arguments)
            {
                ProcessOperation(
                    argument,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    null);
            }

            if (string.Equals(propertyReference.Property.Name, "Value", StringComparison.Ordinal) && propertyReference.Instance != null)
            {
                int instanceResource = GetOrCreateResource(
                    propertyReference.Instance,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                if (instanceResource >= 0 && GetResourceProvenance(instanceResource, state) == Provenance.Lease)
                {
                    return GetOrCreateLeaseValueResource(
                        propertyReference,
                        instanceResource,
                        state,
                        analysisContext);
                }
            }
            return -1;
        }

        private static void ProcessReturn(
            IReturnOperation returnOperation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg,
            IMethodSymbol? currentMethod)
        {
            if (returnOperation.ReturnedValue is not { } value)
            {
                return;
            }

            if (recordEscapes)
            {
                int valueResource = GetOrCreateResource(
                    value,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                ResourceFacts? valueFacts = state.GetFacts(valueResource);
                bool accepted = currentMethod != null
                    && OwnershipSymbols.HasReturnsOwnership(currentMethod)
                    && valueResource >= 0
                    && valueFacts != null
                    && valueFacts.Provenance == Provenance.Owner;
                RecordEscape(EscapeSiteKind.Return, value, valueResource, state, analysisContext, accepted);
            }

            if (collectUses)
            {
                ProcessOperation(
                    value,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes: false,
                    collectUses: true,
                    cfg,
                    currentMethod);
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

            if (analysisContext.IsNested
                && analysisContext.OuterSymbols != null
                && analysisContext.OuterSymbols.Contains(symbol)
                && !analysisContext.NestedIsStatic)
            {
                ResourceFacts? facts = state.GetFacts(resourceId);
                if (facts != null && (facts.Provenance == Provenance.Lease || facts.Provenance == Provenance.Owner))
                {
                    analysisContext.AddEscape(new EscapeSite(
                        EscapeSiteKind.Capture,
                        operation.Syntax.GetLocation(),
                        ToEscapeValueKind(facts.Provenance))
                    { Operation = operation });
                }
            }

                        if (collectUses)
            {
                RecordUseIfMoved(operation, resourceId, state, analysisContext);
            }
            return resourceId;
        }

        private static int ProcessTargetValuePair(
            IOperation target,
            IOperation value,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (TryGetVariableReference(target, out ISymbol? targetSymbol))
            {
                if (target is IParameterReferenceOperation parameterReference
                    && (parameterReference.Parameter.RefKind == RefKind.Out || parameterReference.Parameter.RefKind == RefKind.Ref))
                {
                    int valueResource = GetOrCreateResource(
                        value,
                        state,
                        analysisContext,
                        cancellationToken,
                        recordEscapes,
                        collectUses,
                        cfg);
                    bool transfers = OwnershipSymbols.HasTransfersOwnership(parameterReference.Parameter);
                    bool accepted = parameterReference.Parameter.RefKind == RefKind.Ref && transfers;
                    if (transfers && parameterReference.Parameter.RefKind == RefKind.Ref && valueResource >= 0)
                    {
                        state.Transition(valueResource, OwnerStates.Moved);
                    }

                    RecordEscape(
                        EscapeSiteKind.OutParameter,
                        value,
                        valueResource,
                        state,
                        analysisContext,
                        accepted);
                    return -1;
                }

                int resource = GetOrCreateResource(
                    value,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                state.SetBinding(targetSymbol!, resource >= 0 ? resource : analysisContext.NoneResourceId);
                return -1;
            }

            int targetResource = GetOrCreateResource(
                value,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            RecordStoreEscape(target, value, targetResource, state, analysisContext);
            return -1;
        }

        private static int ProcessVariableDeclaration(
            IVariableDeclarationOperation declaration,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            int valueResource = -1;
            if (declaration.Initializer != null)
            {
                valueResource = GetOrCreateResource(
                    declaration.Initializer.Value,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
            }

            foreach (IVariableDeclaratorOperation declarator in declaration.Declarators)
            {
                state.SetBinding(
                    declarator.Symbol,
                    valueResource >= 0 ? valueResource : analysisContext.NoneResourceId);
            }
            return -1;
        }

        private static int ProcessVariableDeclarationGroup(
            IVariableDeclarationGroupOperation group,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            foreach (IVariableDeclarationOperation declaration in group.Declarations)
            {
                ProcessOperation(
                    declaration,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    null);
            }
            return -1;
        }

        private static int ProcessVariableDeclarator(
            IVariableDeclaratorOperation declarator,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (declarator.Initializer != null)
            {
                int valueResource = GetOrCreateResource(
                    declarator.Initializer.Value,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                state.SetBinding(declarator.Symbol, valueResource >= 0 ? valueResource : analysisContext.NoneResourceId);
            }
            else
            {
                state.SetBinding(declarator.Symbol, analysisContext.NoneResourceId);
            }
            return -1;
        }

        private static void RecordEscape(
            EscapeSiteKind kind,
            IOperation value,
            int resourceId,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool accepted)
        {
            if (resourceId < 0)
            {
                return;
            }

            ResourceFacts? facts = state.GetFacts(resourceId);
            if (facts == null || facts.Provenance == Provenance.None || facts.IsCopy || accepted)
            {
                return;
            }

            EscapeValueKind escapeValueKind = ToEscapeValueKind(facts.Provenance);
            if (!analysisContext.TryRecordEscape((value, kind, escapeValueKind)))
            {
                return;
            }

            analysisContext.AddEscape(new EscapeSite(kind, value.Syntax.GetLocation(), escapeValueKind)
            {
                Operation = value
            });
        }

        private static void RecordNestedCaptureIfNeeded(
            IOperation operation,
            ISymbol symbol,
            StateBuilder state,
            AnalysisContext analysisContext)
        {
            if (!analysisContext.IsNested
                || analysisContext.OuterSymbols == null
                || !analysisContext.OuterSymbols.Contains(symbol)
                || analysisContext.NestedIsStatic)
            {
                return;
            }

            int resourceId = state.GetBinding(symbol);
            if (resourceId < 0)
            {
                return;
            }

            ResourceFacts? facts = state.GetFacts(resourceId);
            if (facts != null && (facts.Provenance == Provenance.Lease || facts.Provenance == Provenance.Owner))
            {
                analysisContext.AddEscape(new EscapeSite(
                    EscapeSiteKind.Capture,
                    operation.Syntax.GetLocation(),
                    ToEscapeValueKind(facts.Provenance))
                { Operation = operation });
            }
        }

        private static void RecordStoreEscape(
            IOperation target,
            IOperation value,
            int valueResource,
            StateBuilder state,
            AnalysisContext analysisContext)
        {
            if (valueResource < 0)
            {
                return;
            }

            bool accepted = target switch
            {
                IFieldReferenceOperation fieldReference => IsOwnedField(fieldReference.Field),
                IPropertyReferenceOperation propertyReference => IsOwnedField(ResolveBackingField(propertyReference.Property)),
                _ => false
            };
            RecordEscape(EscapeSiteKind.FieldStore, value, valueResource, state, analysisContext, accepted);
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

        private static IFieldSymbol? ResolveBackingField(IPropertySymbol property)
        {
            if (property.ContainingType == null)
            {
                return null;
            }

            foreach (ISymbol member in property.ContainingType.GetMembers())
            {
                if (member is IFieldSymbol field
                    && field.Name.Contains(property.Name + "k__BackingField", StringComparison.Ordinal))
                {
                    return field;
                }
            }

            return null;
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

        private static EscapeValueKind ToEscapeValueKind(Provenance provenance)
        {
            return provenance == Provenance.Owner ? EscapeValueKind.Owner : EscapeValueKind.Lease;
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

        private static bool TryGetPrimaryResource(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg,
            out int resource)
        {
            resource = -1;
            if (operation is IConversionOperation or IParenthesizedOperation or ILocalReferenceOperation or IParameterReferenceOperation)
            {
                resource = GetPrimitiveResource(
                    operation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return true;
            }
            if (operation is IPropertyReferenceOperation propertyReference
                && TryGetPropertyReferenceResource(
                    propertyReference,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    out int propertyResource))
            {
                resource = propertyResource;
                return true;
            }
            if (operation is IInvocationOperation invocation)
            {
                resource = ProcessInvocation(
                    invocation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return true;
            }
            if (operation is IConditionalOperation conditional)
            {
                resource = GetConditionalResource(
                    conditional,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return true;
            }
            if (operation is IConditionalAccessOperation conditionalAccess)
            {
                resource = GetConditionalAccessResource(
                    conditionalAccess,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return true;
            }
            if (operation is ITupleOperation tuple)
            {
                resource = GetTupleResource(
                    tuple,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return true;
            }
            return false;
        }

        private static bool TryGetPropertyReferenceResource(
            IPropertyReferenceOperation propertyReference,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg,
            out int resource)
        {
            resource = -1;
            if (!string.Equals(propertyReference.Property.Name, "Value", StringComparison.Ordinal) || propertyReference.Instance == null)
            {
                return false;
            }
            int instanceResource = GetOrCreateResource(
                propertyReference.Instance,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            if (instanceResource < 0 || GetResourceProvenance(instanceResource, state) != Provenance.Lease)
            {
                return true;
            }
            resource = GetOrCreateLeaseValueResource(propertyReference, instanceResource, state, analysisContext);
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
            if (operation is IDelegateCreationOperation delegateCreation)
            {
                wrapped = delegateCreation.Target;
                return true;
            }

            wrapped = null;
            return false;
        }

        private static bool TryProcessAssignmentOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg,
            out int result)
        {
            if (operation is ICoalesceAssignmentOperation coalesce)
            {
                result = ProcessTargetValuePair(
                    coalesce.Target,
                    coalesce.Value,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return true;
            }
            if (operation is ICompoundAssignmentOperation compound)
            {
                result = ProcessTargetValuePair(
                    compound.Target,
                    compound.Value,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return true;
            }
            if (operation is IDeconstructionAssignmentOperation deconstruction)
            {
                if (deconstruction.Target is ITupleOperation tupleTarget
                    && deconstruction.Value is ITupleOperation tupleValue
                    && tupleTarget.Elements.Length == tupleValue.Elements.Length)
                {
                    for (int index = 0; index < tupleTarget.Elements.Length; index++)
                    {
                        ProcessTargetValuePair(
                            tupleTarget.Elements[index],
                            tupleValue.Elements[index],
                            state,
                            analysisContext,
                            cancellationToken,
                            recordEscapes,
                            collectUses,
                            cfg);
                    }
                    result = -1;
                    return true;
                }

                ProcessOperation(
                    deconstruction.Value,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    null);
                ProcessOperation(
                    deconstruction.Target,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    null);
                result = -1;
                return true;
            }
            if (operation is ISimpleAssignmentOperation assignment)
            {
                result = ProcessTargetValuePair(
                    assignment.Target,
                    assignment.Value,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg);
                return true;
            }

            result = -1;
            return false;
        }

        private static bool TryProcessCreateOrAdoptInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg,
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

            ProcessInvocationOperands(
                invocation,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            result = CreateResource(invocation, state, analysisContext, Provenance.Owner, owned: true);
            return true;
        }

        private static bool TryProcessDisposeInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (method.IsStatic || !string.Equals(method.Name, "Dispose", StringComparison.Ordinal) || method.Parameters.Length != 0)
            {
                return false;
            }

            int targetResource = GetResourceIdOfExpression(
                invocation.Instance,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            if (targetResource >= 0)
            {
                state.Transition(targetResource, OwnerStates.Released);
            }
            return true;
        }

        private static bool TryProcessMoveInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg,
            out int result)
        {
            result = -1;
            if (method.IsStatic || !string.Equals(method.Name, "Move", StringComparison.Ordinal) || method.Parameters.Length != 0)
            {
                return false;
            }

            result = ProcessMoveInvocation(
                invocation,
                state,
                analysisContext,
                cancellationToken,
                recordEscapes,
                collectUses,
                cfg);
            return true;
        }

        private static bool TryProcessNestedFunction(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg)
        {
            if (operation is ILocalFunctionOperation localFunction)
            {
                if (!recordEscapes && collectUses)
                {
                    return true;
                }

                ControlFlowGraph? localCfg = null;
                if (cfg != null)
                {
                    localCfg = cfg.GetLocalFunctionControlFlowGraphInScope(localFunction.Symbol, cancellationToken);
                }
                IOperation? localBody = null;
                if (localCfg == null)
                {
                    localBody = localFunction.Body;
                }

                AnalyzeNestedFunction(
                    localFunction.Symbol,
                    state.ToState(),
                    localCfg,
                    localBody,
                    localFunction.Symbol.IsStatic,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses);
                return true;
            }
            if (operation is IAnonymousFunctionOperation anonymousFunction)
            {
                if (!recordEscapes && collectUses)
                {
                    return true;
                }

                AnalyzeNestedFunction(
                    anonymousFunction.Symbol,
                    state.ToState(),
                    null,
                    anonymousFunction.Body,
                    anonymousFunction.Symbol.IsStatic,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses);
                return true;
            }
            return false;
        }

        private static bool TryProcessStatementOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            CancellationToken cancellationToken,
            bool recordEscapes,
            bool collectUses,
            ControlFlowGraph? cfg,
            out int result)
        {
            if (operation is IVariableDeclarationGroupOperation group)
            {
                result = ProcessVariableDeclarationGroup(group, state, analysisContext, cancellationToken, recordEscapes, collectUses, cfg);
                return true;
            }
            if (operation is IVariableDeclarationOperation declaration)
            {
                result = ProcessVariableDeclaration(declaration, state, analysisContext, cancellationToken, recordEscapes, collectUses, cfg);
                return true;
            }
            if (operation is IVariableDeclaratorOperation declarator)
            {
                result = ProcessVariableDeclarator(declarator, state, analysisContext, cancellationToken, recordEscapes, collectUses, cfg);
                return true;
            }
            if (TryProcessAssignmentOperation(
                    operation,
                    state,
                    analysisContext,
                    cancellationToken,
                    recordEscapes,
                    collectUses,
                    cfg,
                    out result))
            {
                return true;
            }

            result = -1;
            return false;
        }

        private sealed class AnalysisContext
        {
            private readonly List<EscapeSite> _escapes = new List<EscapeSite>();
            private readonly Dictionary<(IOperation, int), int> _leaseValueResources = new Dictionary<(IOperation, int), int>();
            private readonly Dictionary<IOperation, int> _operationResources = new Dictionary<IOperation, int>();
            private readonly Dictionary<string, int> _phiResources = new Dictionary<string, int>();
            private readonly HashSet<(IOperation, EscapeSiteKind, EscapeValueKind)> _recordedEscapes =
                new HashSet<(IOperation, EscapeSiteKind, EscapeValueKind)>();
            private readonly HashSet<IOperation> _recordedUses = new HashSet<IOperation>();
            private readonly Dictionary<IOperation, int> _syntheticResources = new Dictionary<IOperation, int>();
            private readonly List<OwnershipUse> _uses = new List<OwnershipUse>();
            private int _nextResourceId;
            private OwnershipState _aggregate = OwnershipState.Empty;

            internal AnalysisContext(OwnershipSymbols symbols, bool strict)
            {
                Symbols = symbols;
                Strict = strict;
                NoneResourceId = AllocateResourceId();
                NoneFacts = new ResourceFacts
                {
                    Flags = OwnerStates.Live,
                    Provenance = Provenance.None,
                    Owned = false,
                    IsCopy = false,
                    LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
                };
            }

            internal bool IsNested { get; set; }

            internal bool NestedIsStatic { get; set; }

            internal ResourceFacts NoneFacts { get; }

            internal int NoneResourceId { get; }

            internal HashSet<ISymbol>? OuterSymbols { get; set; }

            internal bool Strict { get; }

            internal OwnershipSymbols Symbols { get; }

            internal void AddAggregate(OwnershipState state)
            {
                _aggregate = Join(_aggregate, state, this);
            }

            internal void AddEscape(EscapeSite escape)
            {
                _escapes.Add(escape);
            }

            internal void AddLeaseValueResource((IOperation Operation, int Instance) key, int resourceId)
            {
                _leaseValueResources.Add(key, resourceId);
            }

            internal void AddSyntheticResource(IOperation operation, int resourceId)
            {
                _syntheticResources.Add(operation, resourceId);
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
                    Escapes = _escapes.ToImmutableArray(),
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

            internal int GetOrCreatePhiResource(
                ISymbol symbol,
                ResourceFacts facts,
                Dictionary<int, ResourceFacts> resources)
            {
                string key = symbol.ToDisplayString();
                if (_phiResources.TryGetValue(key, out int existing))
                {
                    if (resources.TryGetValue(existing, out ResourceFacts? current))
                    {
                        resources[existing] = JoinFacts(current, facts);
                    }
                    else
                    {
                        resources.Add(existing, facts);
                    }
                    return existing;
                }

                int resourceId = AllocateResourceId();
                resources.Add(resourceId, facts);
                _phiResources.Add(key, resourceId);
                return resourceId;
            }

            internal void RecordUse(IOperation operation, Location location, bool uncertain)
            {
                if (!_recordedUses.Add(operation))
                {
                    return;
                }

                _uses.Add(new OwnershipUse(location, uncertain));
            }

            internal bool TryGetLeaseValueResource((IOperation Operation, int Instance) key, out int resourceId)
            {
                return _leaseValueResources.TryGetValue(key, out resourceId);
            }

            internal bool TryGetSyntheticResource(IOperation operation, out int resourceId)
            {
                return _syntheticResources.TryGetValue(operation, out resourceId);
            }

            internal bool TryRecordEscape((IOperation, EscapeSiteKind, EscapeValueKind) key)
            {
                return _recordedEscapes.Add(key);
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
                        Provenance = facts.Provenance,
                        IsCopy = facts.IsCopy,
                        LiveLeases = facts.LiveLeases
                    });
                }
            }
        }
    }
}