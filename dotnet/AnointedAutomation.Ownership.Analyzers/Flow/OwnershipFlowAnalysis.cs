// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Shared ownership flow engine: forward may-analysis over a control-flow graph for live, moved,
    /// released and uncertain states, with provenance for lease-derived and owner-bound values.
    /// Escapes and uses are recorded during the final pass over the graph, inside the engine.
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
        internal static OwnershipFlowResult Run(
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

            AnalysisContext analysisContext = new AnalysisContext(symbols, strict, cancellationToken);
            OwnershipState initial = CreateInitialState(method, analysisContext, null);
            AnalyzeGraph(cfg, method, analysisContext, initial);
            return analysisContext.CreateResult();
        }

        /// <summary>
        /// Finds the operation block that contains the method body, skipping parameter initializers
        /// and other operation blocks that belong to the same symbol.
        /// </summary>
        /// <param name="context">The operation block analysis context.</param>
        /// <param name="method">The method whose body is searched for.</param>
        /// <returns>The body operation block, or null when the method has no body.</returns>
        internal static IOperation? FindBodyBlock(OperationBlockAnalysisContext context, IMethodSymbol method)
        {
            if (context.OperationBlocks.Length == 0)
            {
                return null;
            }

            SyntaxNode? body = GetBodySyntax(method);
            if (body == null)
            {
                return context.OperationBlocks[0];
            }

            foreach (IOperation operation in context.OperationBlocks)
            {
                SyntaxNode? syntax = operation.Syntax;
                if (syntax == null)
                {
                    continue;
                }
                if (syntax.Span.Contains(body.Span) || body.Span.Contains(syntax.Span))
                {
                    return operation;
                }
            }

            return context.OperationBlocks[0];
        }

        /// <summary>
        /// Gets the syntax node that defines a method or local function body.
        /// </summary>
        /// <param name="method">The method whose body syntax is returned.</param>
        /// <returns>The body syntax node, or null when the method has no syntax body.</returns>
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

        private static SyntaxNode? GetBody(SyntaxNode node)
        {
            switch (node)
            {
                case Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax methodDeclaration:
                    if (methodDeclaration.Body != null)
                    {
                        return methodDeclaration.Body;
                    }
                    return methodDeclaration.ExpressionBody;
                case Microsoft.CodeAnalysis.CSharp.Syntax.LocalFunctionStatementSyntax localFunction:
                    if (localFunction.Body != null)
                    {
                        return localFunction.Body;
                    }
                    return localFunction.ExpressionBody;
                case Microsoft.CodeAnalysis.CSharp.Syntax.ConstructorDeclarationSyntax constructor:
                    if (constructor.Body != null)
                    {
                        return constructor.Body;
                    }
                    return constructor.ExpressionBody;
                case Microsoft.CodeAnalysis.CSharp.Syntax.OperatorDeclarationSyntax operatorDeclaration:
                    if (operatorDeclaration.Body != null)
                    {
                        return operatorDeclaration.Body;
                    }
                    return operatorDeclaration.ExpressionBody;
                default:
                    return null;
            }
        }

        private static void AnalyzeGraph(
            ControlFlowGraph cfg,
            IMethodSymbol method,
            AnalysisContext context,
            OwnershipState initial)
        {
            context.ThrowIfCancellationRequested();
            IMethodSymbol? previousMethod = context.CurrentMethod;
            ControlFlowGraph? previousCfg = context.CurrentCfg;
            context.CurrentMethod = method;
            context.CurrentCfg = cfg;
            try
            {
                List<int>[] successors = BuildSuccessors(cfg);
                OwnershipState?[] entries = ComputeFixedPoint(cfg, method, context, successors, initial);
                OwnershipState?[] exits = CollectUsesAndEscapes(cfg, context, entries);
                AnalyzeLocalFunctions(cfg, context, entries, exits);
            }
            finally
            {
                context.CurrentMethod = previousMethod;
                context.CurrentCfg = previousCfg;
            }
        }

        private static void AnalyzeLocalFunctions(
            ControlFlowGraph cfg,
            AnalysisContext context,
            OwnershipState?[] entries,
            OwnershipState?[] exits)
        {
            foreach (IMethodSymbol localFunction in cfg.LocalFunctions)
            {
                context.ThrowIfCancellationRequested();
                OwnershipState? seed = null;
                if (!localFunction.IsStatic)
                {
                    seed = FindSeedState(cfg, entries, exits, localFunction);
                }
                ControlFlowGraph? localCfg = cfg.GetLocalFunctionControlFlowGraphInScope(localFunction, context.Token);
                AnalyzeNestedFunction(localFunction, seed, localCfg, null, localFunction.IsStatic, context);
            }
        }

        private static OwnershipState FindSeedState(
            ControlFlowGraph cfg,
            OwnershipState?[] entries,
            OwnershipState?[] exits,
            IMethodSymbol localFunction)
        {
            int position = GetDeclarationPosition(localFunction);
            if (position < 0)
            {
                return FindFirstState(entries);
            }

            int bestOrdinal = -1;
            int bestEnd = -1;
            for (int ordinal = 0; ordinal < cfg.Blocks.Length; ordinal++)
            {
                if (exits[ordinal] == null)
                {
                    continue;
                }
                int blockEnd = GetOperationEndBefore(cfg.Blocks[ordinal], position);
                if (blockEnd > bestEnd)
                {
                    bestEnd = blockEnd;
                    bestOrdinal = ordinal;
                }
            }

            if (bestOrdinal >= 0 && exits[bestOrdinal] != null)
            {
                return exits[bestOrdinal]!;
            }
            return FindFirstState(entries);
        }

        private static OwnershipState FindFirstState(OwnershipState?[] entries)
        {
            foreach (OwnershipState? state in entries)
            {
                if (state != null)
                {
                    return state;
                }
            }
            return OwnershipState.Empty;
        }

        private static int GetDeclarationPosition(IMethodSymbol localFunction)
        {
            foreach (SyntaxReference reference in localFunction.DeclaringSyntaxReferences)
            {
                return reference.Syntax.SpanStart;
            }
            return -1;
        }

        private static int GetOperationEndBefore(BasicBlock block, int position)
        {
            int best = -1;
            foreach (IOperation operation in block.Operations)
            {
                SyntaxNode? syntax = operation.Syntax;
                if (syntax == null)
                {
                    continue;
                }
                if (syntax.Span.End <= position && syntax.Span.End > best)
                {
                    best = syntax.Span.End;
                }
            }
            return best;
        }

        private static void AnalyzeNestedFunction(
            IMethodSymbol nestedMethod,
            OwnershipState? seedState,
            ControlFlowGraph? nestedCfg,
            IOperation? nestedBody,
            bool isStatic,
            AnalysisContext context)
        {
            OwnershipState effectiveSeed = seedState ?? OwnershipState.Empty;
            bool previousNested = context.IsNested;
            bool previousStatic = context.NestedIsStatic;
            HashSet<ISymbol>? previousOuter = context.OuterSymbols;
            context.IsNested = true;
            context.NestedIsStatic = isStatic;
            context.OuterSymbols = isStatic
                ? new HashSet<ISymbol>(SymbolEqualityComparer.Default)
                : new HashSet<ISymbol>(effectiveSeed.Bindings.Keys, SymbolEqualityComparer.Default);
            try
            {
                OwnershipState initial = CreateInitialState(nestedMethod, context, isStatic ? null : effectiveSeed);
                if (nestedCfg != null)
                {
                    AnalyzeGraph(nestedCfg, nestedMethod, context, initial);
                }
                else if (nestedBody != null)
                {
                    ProcessOperationBasedBody(nestedBody, nestedMethod, context, initial);
                }
            }
            finally
            {
                context.IsNested = previousNested;
                context.NestedIsStatic = previousStatic;
                context.OuterSymbols = previousOuter;
            }
        }

        private static void ProcessOperationBasedBody(
            IOperation body,
            IMethodSymbol method,
            AnalysisContext context,
            OwnershipState initial)
        {
            IMethodSymbol? previousMethod = context.CurrentMethod;
            context.CurrentMethod = method;
            try
            {
                StateBuilder state = new StateBuilder(initial);
                Step step = new Step(state, recordEscapes: true, collectUses: true);
                ProcessOperation(body, step, context);
            }
            finally
            {
                context.CurrentMethod = previousMethod;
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
                AddBranchEdges(block, block.FallThroughSuccessor, successorSets);
                if (block.ConditionalSuccessor != null)
                {
                    AddBranchEdges(block, block.ConditionalSuccessor, successorSets);
                }
            }

            AddTryRegionEdges(cfg.Root, successorSets);
            AddCatchRegionEdges(cfg.Root, successorSets);

            List<int>[] successors = new List<int>[blockCount];
            for (int i = 0; i < blockCount; i++)
            {
                successors[i] = new List<int>(successorSets[i]);
            }
            return successors;
        }

        private static void AddBranchEdges(BasicBlock source, ControlFlowBranch? branch, HashSet<int>[] successors)
        {
            if (branch == null)
            {
                return;
            }

            if (branch.FinallyRegions.Length == 0)
            {
                if (branch.Destination != null)
                {
                    AddEdge(successors, source.Ordinal, branch.Destination.Ordinal);
                }
                return;
            }

            AddEdge(successors, source.Ordinal, branch.FinallyRegions[0].FirstBlockOrdinal);
            for (int i = 0; i < branch.FinallyRegions.Length - 1; i++)
            {
                List<int> exits = GetFinallyExitBlocks(branch.FinallyRegions[i]);
                foreach (int exit in exits)
                {
                    AddEdge(successors, exit, branch.FinallyRegions[i + 1].FirstBlockOrdinal);
                }
            }

            if (branch.Destination != null)
            {
                int destination = branch.Destination.Ordinal;
                List<int> lastExits = GetFinallyExitBlocks(branch.FinallyRegions[branch.FinallyRegions.Length - 1]);
                foreach (int exit in lastExits)
                {
                    AddEdge(successors, exit, destination);
                }
            }
        }

        private static List<int> GetFinallyExitBlocks(ControlFlowRegion region)
        {
            List<int> exits = new List<int>();
            for (int ordinal = region.FirstBlockOrdinal; ordinal <= region.LastBlockOrdinal; ordinal++)
            {
                BasicBlock block = region.GetBlock(ordinal);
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

        private static bool IsStructuredExit(ControlFlowBranch? branch)
        {
            if (branch == null)
            {
                return false;
            }
            return branch.Semantics == ControlFlowBranchSemantics.StructuredExceptionHandling;
        }

        private static void AddEdge(HashSet<int>[] successors, int from, int to)
        {
            if (from < 0 || to < 0 || from >= successors.Length || to >= successors.Length)
            {
                return;
            }
            successors[from].Add(to);
        }

        private static void AddTryRegionEdges(ControlFlowRegion region, HashSet<int>[] successors)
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
                AddTryRegionEdges(nested, successors);
            }
        }

        private static void AddCatchRegionEdges(ControlFlowRegion region, HashSet<int>[] successors)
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
                AddCatchRegionEdges(nested, successors);
            }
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

        private static OwnershipState?[] ComputeFixedPoint(
            ControlFlowGraph cfg,
            IMethodSymbol method,
            AnalysisContext context,
            List<int>[] successors,
            OwnershipState initial)
        {
            OwnershipState?[] entries = new OwnershipState?[cfg.Blocks.Length];
            bool[] inQueue = new bool[cfg.Blocks.Length];
            Queue<int> queue = new Queue<int>();
            entries[0] = initial;
            queue.Enqueue(0);
            inQueue[0] = true;
            while (queue.Count > 0)
            {
                context.ThrowIfCancellationRequested();
                int ordinal = queue.Dequeue();
                inQueue[ordinal] = false;
                OwnershipState blockExit = ProcessBlock(
                    cfg.Blocks[ordinal],
                    entries[ordinal]!,
                    context,
                    recordEscapes: false,
                    collectUses: false);
                EnqueueSuccessors(successors[ordinal], blockExit, entries, inQueue, queue, context);
            }
            return entries;
        }

        private static void EnqueueSuccessors(
            List<int> successors,
            OwnershipState blockExit,
            OwnershipState?[] entries,
            bool[] inQueue,
            Queue<int> queue,
            AnalysisContext context)
        {
            foreach (int successor in successors)
            {
                OwnershipState? existing = entries[successor];
                OwnershipState joined = existing == null
                    ? blockExit
                    : Join(existing, blockExit, context, successor);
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

        private static OwnershipState?[] CollectUsesAndEscapes(
            ControlFlowGraph cfg,
            AnalysisContext context,
            OwnershipState?[] entries)
        {
            OwnershipState?[] exits = new OwnershipState?[cfg.Blocks.Length];
            OwnershipState aggregate = OwnershipState.Empty;
            for (int ordinal = 0; ordinal < cfg.Blocks.Length; ordinal++)
            {
                context.ThrowIfCancellationRequested();
                OwnershipState? entry = entries[ordinal];
                if (entry == null)
                {
                    continue;
                }
                OwnershipState blockExit = ProcessBlock(
                    cfg.Blocks[ordinal],
                    entry,
                    context,
                    recordEscapes: true,
                    collectUses: true);
                exits[ordinal] = blockExit;
                aggregate = Join(aggregate, blockExit, context, -1);
            }
            context.AddAggregate(aggregate);
            return exits;
        }

        private static OwnershipState CreateInitialState(
            IMethodSymbol method,
            AnalysisContext context,
            OwnershipState? seed)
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

            resources[context.NoneResourceId] = context.NoneFacts;
            foreach (IParameterSymbol parameter in method.Parameters)
            {
                int resourceId;
                if (OwnershipSymbols.IsOwnerType(parameter.Type))
                {
                    resourceId = context.AllocateResourceId();
                    resources[resourceId] = CreateFacts(Provenance.Owner, OwnershipSymbols.HasTransfersOwnership(parameter));
                }
                else if (OwnershipSymbols.IsLeaseType(parameter.Type))
                {
                    resourceId = context.AllocateResourceId();
                    resources[resourceId] = CreateFacts(Provenance.Lease, false);
                }
                else
                {
                    resourceId = context.NoneResourceId;
                }
                bindings[parameter] = resourceId;
            }

            return new OwnershipState
            {
                Bindings = ToImmutableBindings(bindings),
                Resources = ToImmutableResources(resources)
            };
        }

        private static ResourceFacts CreateFacts(Provenance provenance, bool owned)
        {
            return new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Provenance = provenance,
                Owned = owned,
                IsCopy = false,
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
            };
        }

        private static OwnershipState ProcessBlock(
            BasicBlock block,
            OwnershipState entry,
            AnalysisContext context,
            bool recordEscapes,
            bool collectUses)
        {
            StateBuilder state = new StateBuilder(entry);
            Step step = new Step(state, recordEscapes, collectUses);
            foreach (IOperation operation in block.Operations)
            {
                ProcessOperation(operation, step, context);
            }

            int branchResource = -1;
            if (block.BranchValue != null)
            {
                branchResource = GetOrCreateResource(block.BranchValue, step, context);
            }

            if (recordEscapes
                && block.BranchValue != null
                && block.FallThroughSuccessor != null
                && block.FallThroughSuccessor.Semantics == ControlFlowBranchSemantics.Return)
            {
                ProcessReturnValue(block.BranchValue, branchResource, step, context);
            }
            return state.ToState();
        }

        private static void ProcessOperation(IOperation operation, Step step, AnalysisContext context)
        {
            IFlowAnonymousFunctionOperation? flowAnonymous = operation as IFlowAnonymousFunctionOperation;
            if (flowAnonymous != null)
            {
                AnalyzeFlowAnonymousFunction(flowAnonymous, step, context);
                return;
            }

            switch (operation.Kind)
            {
                case OperationKind.VariableDeclarator:
                case OperationKind.VariableDeclaration:
                case OperationKind.VariableDeclarationGroup:
                    ProcessVariableDeclaration(operation, step, context);
                    return;
                case OperationKind.SimpleAssignment:
                case OperationKind.CompoundAssignment:
                case OperationKind.CoalesceAssignment:
                case OperationKind.DeconstructionAssignment:
                    ProcessAssignmentOperation(operation, step, context);
                    return;
                case OperationKind.Return:
                    ProcessReturnOperation((IReturnOperation)operation, step, context);
                    return;
                case OperationKind.LocalFunction:
                    return;
                case OperationKind.AnonymousFunction:
                    AnalyzeAnonymousFunction((IAnonymousFunctionOperation)operation, step, context);
                    return;
                case OperationKind.ExpressionStatement:
                    IExpressionStatementOperation statement = (IExpressionStatementOperation)operation;
                    ProcessOperation(statement.Expression, step, context);
                    return;
                case OperationKind.Invocation:
                case OperationKind.ObjectCreation:
                case OperationKind.PropertyReference:
                case OperationKind.FieldReference:
                case OperationKind.ArrayElementReference:
                case OperationKind.LocalReference:
                case OperationKind.ParameterReference:
                case OperationKind.Conversion:
                case OperationKind.Parenthesized:
                case OperationKind.Conditional:
                case OperationKind.ConditionalAccess:
                case OperationKind.Coalesce:
                case OperationKind.Tuple:
                case OperationKind.ArrayCreation:
                case OperationKind.DelegateCreation:
                    GetOrCreateResource(operation, step, context);
                    return;
                default:
                    foreach (IOperation child in operation.ChildOperations)
                    {
                        ProcessOperation(child, step, context);
                    }
                    return;
            }
        }

        private static void AnalyzeFlowAnonymousFunction(
            IFlowAnonymousFunctionOperation flowAnonymous,
            Step step,
            AnalysisContext context)
        {
            if (!step.RecordEscapes && !step.CollectUses)
            {
                return;
            }
            ControlFlowGraph? cfg = context.CurrentCfg;
            if (cfg == null)
            {
                return;
            }
            ControlFlowGraph? anonymousCfg = cfg.GetAnonymousFunctionControlFlowGraph(flowAnonymous, context.Token);
            AnalyzeNestedFunction(
                flowAnonymous.Symbol,
                step.State.ToState(),
                anonymousCfg,
                null,
                flowAnonymous.Symbol.IsStatic,
                context);
        }

        private static void AnalyzeAnonymousFunction(
            IAnonymousFunctionOperation anonymousFunction,
            Step step,
            AnalysisContext context)
        {
            if (!step.RecordEscapes && !step.CollectUses)
            {
                return;
            }
            AnalyzeNestedFunction(
                anonymousFunction.Symbol,
                step.State.ToState(),
                null,
                anonymousFunction.Body,
                anonymousFunction.Symbol.IsStatic,
                context);
        }

        private static void ProcessVariableDeclaration(IOperation operation, Step step, AnalysisContext context)
        {
            IVariableDeclarationGroupOperation? group = operation as IVariableDeclarationGroupOperation;
            if (group != null)
            {
                foreach (IVariableDeclarationOperation declaration in group.Declarations)
                {
                    ProcessVariableDeclaration(declaration, step, context);
                }
                return;
            }
            IVariableDeclarationOperation? single = operation as IVariableDeclarationOperation;
            if (single != null)
            {
                foreach (IVariableDeclaratorOperation declarator in single.Declarators)
                {
                    ProcessVariableDeclarator(declarator, single.Initializer, step, context);
                }
                return;
            }
            IVariableDeclaratorOperation? declaratorOperation = operation as IVariableDeclaratorOperation;
            if (declaratorOperation != null)
            {
                ProcessVariableDeclarator(declaratorOperation, null, step, context);
            }
        }

        private static void ProcessVariableDeclarator(
            IVariableDeclaratorOperation declarator,
            IVariableInitializerOperation? declarationInitializer,
            Step step,
            AnalysisContext context)
        {
            IVariableInitializerOperation? initializer = declarator.Initializer ?? declarationInitializer;
            if (initializer == null)
            {
                step.State.SetBinding(declarator.Symbol, context.NoneResourceId);
                return;
            }
            int resource = GetOrCreateResource(initializer.Value, step, context);
            step.State.SetBinding(declarator.Symbol, resource >= 0 ? resource : context.NoneResourceId);
        }

        private static void ProcessAssignmentOperation(IOperation operation, Step step, AnalysisContext context)
        {
            IDeconstructionAssignmentOperation? deconstruction = operation as IDeconstructionAssignmentOperation;
            if (deconstruction != null)
            {
                ProcessDeconstructionAssignment(deconstruction, step, context);
                return;
            }
            ISimpleAssignmentOperation? simple = operation as ISimpleAssignmentOperation;
            if (simple != null)
            {
                ProcessTargetValuePair(simple.Target, simple.Value, step, context);
                return;
            }
            ICoalesceAssignmentOperation? coalesce = operation as ICoalesceAssignmentOperation;
            if (coalesce != null)
            {
                ProcessTargetValuePair(coalesce.Target, coalesce.Value, step, context);
                return;
            }
            ICompoundAssignmentOperation? compound = operation as ICompoundAssignmentOperation;
            if (compound != null)
            {
                ProcessTargetValuePair(compound.Target, compound.Value, step, context);
            }
        }

        private static void ProcessDeconstructionAssignment(
            IDeconstructionAssignmentOperation deconstruction,
            Step step,
            AnalysisContext context)
        {
            IOperation value = Unwrap(deconstruction.Value);
            ITupleOperation? tupleTarget = deconstruction.Target as ITupleOperation;
            ITupleOperation? tupleValue = value as ITupleOperation;
            if (tupleTarget != null
                && tupleValue != null
                && tupleTarget.Elements.Length == tupleValue.Elements.Length)
            {
                for (int index = 0; index < tupleTarget.Elements.Length; index++)
                {
                    ProcessTargetValuePair(tupleTarget.Elements[index], tupleValue.Elements[index], step, context);
                }
                return;
            }
            GetOrCreateResource(deconstruction.Value, step, context);
            ProcessTargetChildren(deconstruction.Target, step, context);
        }

        private static IOperation Unwrap(IOperation operation)
        {
            IOperation current = operation;
            while (true)
            {
                IConversionOperation? conversion = current as IConversionOperation;
                if (conversion != null)
                {
                    current = conversion.Operand;
                    continue;
                }
                IParenthesizedOperation? parenthesized = current as IParenthesizedOperation;
                if (parenthesized != null)
                {
                    current = parenthesized.Operand;
                    continue;
                }
                return current;
            }
        }

        private static void ProcessTargetValuePair(
            IOperation target,
            IOperation value,
            Step step,
            AnalysisContext context)
        {
            ISymbol? targetSymbol = TryGetVariableSymbol(target);
            if (targetSymbol != null)
            {
                ProcessVariableTarget(target, targetSymbol, value, step, context);
                return;
            }

            ProcessTargetChildren(target, step, context);
            int valueResource = GetOrCreateResource(value, step, context);
            RecordStoreEscape(target, value, valueResource, step, context);
        }

        private static void ProcessVariableTarget(
            IOperation target,
            ISymbol targetSymbol,
            IOperation value,
            Step step,
            AnalysisContext context)
        {
            IParameterSymbol? parameter = targetSymbol as IParameterSymbol;
            if (parameter != null && (parameter.RefKind == RefKind.Out || parameter.RefKind == RefKind.Ref))
            {
                ProcessParameterAssignment(parameter, value, step, context);
                return;
            }

            int resource = GetOrCreateResource(value, step, context);
            step.State.SetBinding(targetSymbol, resource >= 0 ? resource : context.NoneResourceId);
        }

        private static void ProcessParameterAssignment(
            IParameterSymbol parameter,
            IOperation value,
            Step step,
            AnalysisContext context)
        {
            int valueResource = GetOrCreateResource(value, step, context);
            ResourceFacts? facts = step.State.GetFacts(valueResource);
            bool transfers = OwnershipSymbols.HasTransfersOwnership(parameter);
            bool ownerValue = facts != null && facts.Provenance == Provenance.Owner;
            bool accepted = transfers && ownerValue;
            if (accepted && valueResource >= 0)
            {
                step.State.Transition(valueResource, OwnerStates.Moved);
            }
            RecordEscape(EscapeSiteKind.OutParameter, value, valueResource, step, context, accepted);
            step.State.SetBinding(parameter, valueResource >= 0 ? valueResource : context.NoneResourceId);
        }

        private static void ProcessTargetChildren(IOperation target, Step step, AnalysisContext context)
        {
            IMemberReferenceOperation? member = target as IMemberReferenceOperation;
            if (member != null && member.Instance != null)
            {
                GetOrCreateResource(member.Instance, step, context);
            }
            IArrayElementReferenceOperation? element = target as IArrayElementReferenceOperation;
            if (element != null)
            {
                GetOrCreateResource(element.ArrayReference, step, context);
                foreach (IOperation index in element.Indices)
                {
                    GetOrCreateResource(index, step, context);
                }
            }
        }

        private static void ProcessReturnOperation(IReturnOperation returnOperation, Step step, AnalysisContext context)
        {
            IOperation? value = returnOperation.ReturnedValue;
            if (value == null)
            {
                return;
            }
            int resource = GetOrCreateResource(value, step, context);
            ProcessReturnValue(value, resource, step, context);
        }

        private static void ProcessReturnValue(
            IOperation value,
            int valueResource,
            Step step,
            AnalysisContext context)
        {
            if (!step.RecordEscapes)
            {
                return;
            }
            if (OwnershipSymbols.IsLeaseType(value.Type))
            {
                return;
            }
            if (context.IsNested && ReferencesOuterSymbol(value, context))
            {
                return;
            }
            ResourceFacts? facts = step.State.GetFacts(valueResource);
            IMethodSymbol? method = context.CurrentMethod;
            bool accepted = method != null
                && OwnershipSymbols.HasReturnsOwnership(method)
                && facts != null
                && facts.Provenance == Provenance.Owner;
            RecordEscape(EscapeSiteKind.Return, value, valueResource, step, context, accepted);
        }

        private static int GetOrCreateResource(IOperation? operation, Step step, AnalysisContext context)
        {
            if (operation == null)
            {
                return -1;
            }

            IConversionOperation? conversion = operation as IConversionOperation;
            if (conversion != null)
            {
                return GetOrCreateResource(conversion.Operand, step, context);
            }
            IParenthesizedOperation? parenthesized = operation as IParenthesizedOperation;
            if (parenthesized != null)
            {
                return GetOrCreateResource(parenthesized.Operand, step, context);
            }
            ILocalReferenceOperation? localReference = operation as ILocalReferenceOperation;
            if (localReference != null)
            {
                return ProcessSymbolReference(operation, localReference.Local, step, context);
            }
            IParameterReferenceOperation? parameterReference = operation as IParameterReferenceOperation;
            if (parameterReference != null)
            {
                return ProcessSymbolReference(operation, parameterReference.Parameter, step, context);
            }
            IPropertyReferenceOperation? propertyReference = operation as IPropertyReferenceOperation;
            if (propertyReference != null)
            {
                return ProcessPropertyReference(propertyReference, step, context);
            }
            IFieldReferenceOperation? fieldReference = operation as IFieldReferenceOperation;
            if (fieldReference != null)
            {
                return ProcessFieldReference(fieldReference, step, context);
            }
            IInvocationOperation? invocation = operation as IInvocationOperation;
            if (invocation != null)
            {
                return ProcessInvocation(invocation, step, context);
            }
            IObjectCreationOperation? objectCreation = operation as IObjectCreationOperation;
            if (objectCreation != null)
            {
                return ProcessObjectCreation(objectCreation, step, context);
            }
            IConditionalOperation? conditional = operation as IConditionalOperation;
            if (conditional != null)
            {
                return ProcessConditional(conditional, step, context);
            }
            IConditionalAccessOperation? conditionalAccess = operation as IConditionalAccessOperation;
            if (conditionalAccess != null)
            {
                return ProcessConditionalAccess(conditionalAccess, step, context);
            }
            ICoalesceOperation? coalesce = operation as ICoalesceOperation;
            if (coalesce != null)
            {
                return ProcessCoalesce(coalesce, step, context);
            }
            ITupleOperation? tuple = operation as ITupleOperation;
            if (tuple != null)
            {
                return ProcessTuple(tuple, step, context);
            }
            IArrayCreationOperation? arrayCreation = operation as IArrayCreationOperation;
            if (arrayCreation != null)
            {
                return ProcessArrayCreation(arrayCreation, step, context);
            }
            IArgumentOperation? argument = operation as IArgumentOperation;
            if (argument != null)
            {
                return GetOrCreateResource(argument.Value, step, context);
            }
            IDelegateCreationOperation? delegateCreation = operation as IDelegateCreationOperation;
            if (delegateCreation != null)
            {
                ProcessOperation(delegateCreation.Target, step, context);
                return -1;
            }
            IArrayElementReferenceOperation? arrayElement = operation as IArrayElementReferenceOperation;
            if (arrayElement != null)
            {
                return ProcessArrayElementReference(arrayElement, step, context);
            }
            foreach (IOperation child in operation.ChildOperations)
            {
                ProcessOperation(child, step, context);
            }
            return -1;
        }

        private static int ProcessSymbolReference(
            IOperation operation,
            ISymbol symbol,
            Step step,
            AnalysisContext context)
        {
            RecordNestedCaptureIfNeeded(operation, symbol, step, context);
            int resourceId = step.State.GetBinding(symbol);
            if (resourceId < 0)
            {
                return -1;
            }
            if (step.CollectUses)
            {
                RecordUseIfMoved(operation, resourceId, step.State, context);
            }
            return resourceId;
        }

        private static int GetResourceIdOfExpression(IOperation? expression, Step step, AnalysisContext context)
        {
            if (expression == null)
            {
                return -1;
            }
            ISymbol? symbol = TryGetVariableSymbol(expression);
            if (symbol != null)
            {
                RecordNestedCaptureIfNeeded(expression, symbol, step, context);
                return step.State.GetBinding(symbol);
            }
            return GetOrCreateResource(expression, step, context);
        }

        private static int ProcessPropertyReference(
            IPropertyReferenceOperation propertyReference,
            Step step,
            AnalysisContext context)
        {
            int instanceResource = -1;
            if (propertyReference.Instance != null)
            {
                instanceResource = GetOrCreateResource(propertyReference.Instance, step, context);
            }
            foreach (IArgumentOperation argument in propertyReference.Arguments)
            {
                GetOrCreateResource(argument, step, context);
            }
            if (instanceResource < 0 || GetResourceProvenance(instanceResource, step.State) != Provenance.Lease)
            {
                return -1;
            }
            return GetOrCreateLeaseMemberResource(
                propertyReference,
                instanceResource,
                propertyReference.Property.Type,
                step.State,
                context);
        }

        private static int ProcessFieldReference(IFieldReferenceOperation fieldReference, Step step, AnalysisContext context)
        {
            int instanceResource = -1;
            if (fieldReference.Instance != null)
            {
                instanceResource = GetOrCreateResource(fieldReference.Instance, step, context);
            }
            if (instanceResource < 0 || GetResourceProvenance(instanceResource, step.State) != Provenance.Lease)
            {
                return -1;
            }
            return GetOrCreateLeaseMemberResource(
                fieldReference,
                instanceResource,
                fieldReference.Field.Type,
                step.State,
                context);
        }

        private static int GetOrCreateLeaseMemberResource(
            IOperation member,
            int instanceResource,
            ITypeSymbol? memberType,
            StateBuilder state,
            AnalysisContext context)
        {
            (IOperation, int) key = (member, instanceResource);
            int existing;
            if (context.TryGetLeaseValueResource(key, out existing))
            {
                return existing;
            }
            int resourceId = context.AllocateResourceId();
            ResourceFacts facts = CreateFacts(Provenance.Lease, false);
            facts.IsCopy = OwnershipSymbols.IsCopyType(memberType);
            state.SetResource(resourceId, facts);
            context.AddLeaseValueResource(key, resourceId);
            return resourceId;
        }

        private static int ProcessInvocation(IInvocationOperation invocation, Step step, AnalysisContext context)
        {
            IMethodSymbol method = invocation.TargetMethod;
            if (OwnershipSymbols.IsOwnerType(method.ContainingType))
            {
                int ownerResult = ProcessOwnerInvocation(invocation, method, step, context);
                if (ownerResult != int.MinValue)
                {
                    return ownerResult;
                }
            }

            ProcessInstanceAndArguments(invocation, method, step, context);
            if (OwnershipSymbols.HasReturnsOwnership(method) || OwnershipSymbols.IsOwnerType(method.ReturnType))
            {
                return CreateOwnedResource(invocation, step.State, context);
            }
            if (OwnershipSymbols.IsLeaseType(method.ReturnType))
            {
                return CreateLeaseResource(invocation, step.State, context);
            }
            return -1;
        }

        private static void ProcessInstanceAndArguments(
            IInvocationOperation invocation,
            IMethodSymbol method,
            Step step,
            AnalysisContext context)
        {
            if (invocation.Instance != null)
            {
                GetOrCreateResource(invocation.Instance, step, context);
            }
            ProcessArguments(invocation.Arguments, method, step, context);
        }

        private static int ProcessOwnerInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            Step step,
            AnalysisContext context)
        {
            if (!method.IsStatic && method.Parameters.Length == 0)
            {
                if (string.Equals(method.Name, "Move", StringComparison.Ordinal))
                {
                    return ProcessMoveInvocation(invocation, step, context);
                }
                if (string.Equals(method.Name, "Dispose", StringComparison.Ordinal))
                {
                    ProcessDisposeInvocation(invocation, step, context);
                    return -1;
                }
            }

            if (method.IsStatic
                && (string.Equals(method.Name, "Create", StringComparison.Ordinal)
                    || string.Equals(method.Name, "Adopt", StringComparison.Ordinal)))
            {
                ProcessInstanceAndArguments(invocation, method, step, context);
                return CreateOwnedResource(invocation, step.State, context);
            }
            return int.MinValue;
        }

        private static int ProcessMoveInvocation(IInvocationOperation invocation, Step step, AnalysisContext context)
        {
            int targetResource = GetResourceIdOfExpression(invocation.Instance, step, context);
            if (targetResource < 0)
            {
                return -1;
            }
            if (step.CollectUses && invocation.Instance != null)
            {
                RecordUseIfMoved(invocation.Instance, targetResource, step.State, context);
            }
            ResourceFacts? original = step.State.GetFacts(targetResource);
            bool owned = original != null && original.Owned;
            step.State.Transition(targetResource, OwnerStates.Moved);
            int successor = context.GetOrCreateOperationResource(invocation);
            step.State.SetResource(successor, CreateFacts(Provenance.Owner, owned));
            return successor;
        }

        private static void ProcessDisposeInvocation(IInvocationOperation invocation, Step step, AnalysisContext context)
        {
            int targetResource = GetResourceIdOfExpression(invocation.Instance, step, context);
            if (targetResource >= 0)
            {
                step.State.Transition(targetResource, OwnerStates.Released);
            }
        }

        private static int ProcessObjectCreation(
            IObjectCreationOperation creation,
            Step step,
            AnalysisContext context)
        {
            ProcessArguments(creation.Arguments, creation.Constructor, step, context);
            if (creation.Initializer != null)
            {
                ProcessOperation(creation.Initializer, step, context);
            }
            if (OwnershipSymbols.IsOwnerType(creation.Type))
            {
                return CreateOwnedResource(creation, step.State, context);
            }
            if (OwnershipSymbols.IsLeaseType(creation.Type))
            {
                return CreateLeaseResource(creation, step.State, context);
            }
            return -1;
        }

        private static void ProcessArguments(
            ImmutableArray<IArgumentOperation> arguments,
            IMethodSymbol? method,
            Step step,
            AnalysisContext context)
        {
            foreach (IArgumentOperation argument in arguments)
            {
                ProcessArgument(argument, method, step, context);
            }
        }

        private static void ProcessArgument(
            IArgumentOperation argument,
            IMethodSymbol? method,
            Step step,
            AnalysisContext context)
        {
            IParameterSymbol? parameter = argument.Parameter;
            if (parameter == null)
            {
                GetOrCreateResource(argument.Value, step, context);
                return;
            }

            if (parameter.RefKind == RefKind.Out)
            {
                BindOutArgument(argument, parameter, step, context);
                return;
            }

            if (parameter.RefKind == RefKind.In || parameter.RefKind == RefKind.RefReadOnlyParameter)
            {
                GetOrCreateResource(argument.Value, step, context);
                return;
            }

            int valueResource = GetOrCreateResource(argument.Value, step, context);
            ResourceFacts? facts = step.State.GetFacts(valueResource);
            bool ownerValue = facts != null && facts.Provenance == Provenance.Owner;
            bool transfers = OwnershipSymbols.HasTransfersOwnership(parameter);

            if (transfers)
            {
                if (ownerValue && valueResource >= 0)
                {
                    step.State.Transition(valueResource, OwnerStates.Moved);
                }
                return;
            }

            if (parameter.RefKind == RefKind.Ref)
            {
                RecordEscape(EscapeSiteKind.OutParameter, argument.Value, valueResource, step, context, false);
                return;
            }

            if (step.RecordEscapes && context.Strict && IsMetadataMethod(method))
            {
                if (facts != null
                    && facts.Provenance == Provenance.Lease
                    && parameter.ScopedKind != ScopedKind.None)
                {
                    return;
                }
                RecordEscape(EscapeSiteKind.MetadataCall, argument.Value, valueResource, step, context, false);
            }
        }

        private static void BindOutArgument(
            IArgumentOperation argument,
            IParameterSymbol parameter,
            Step step,
            AnalysisContext context)
        {
            ISymbol? symbol = TryGetVariableSymbol(argument.Value);
            if (symbol == null)
            {
                return;
            }
            int resourceId;
            if (OwnershipSymbols.IsOwnerType(parameter.Type))
            {
                resourceId = context.GetOrCreateOperationResource(argument);
                step.State.SetResource(resourceId, CreateFacts(Provenance.Owner, true));
            }
            else if (OwnershipSymbols.IsLeaseType(parameter.Type))
            {
                resourceId = context.GetOrCreateOperationResource(argument);
                step.State.SetResource(resourceId, CreateFacts(Provenance.Lease, false));
            }
            else
            {
                resourceId = context.NoneResourceId;
            }
            step.State.SetBinding(symbol, resourceId);
        }

        private static bool IsMetadataMethod(IMethodSymbol? method)
        {
            if (method == null)
            {
                return false;
            }
            return method.DeclaringSyntaxReferences.IsEmpty;
        }

        private static int ProcessConditional(IConditionalOperation conditional, Step step, AnalysisContext context)
        {
            GetOrCreateResource(conditional.Condition, step, context);
            int trueResource = GetOrCreateResource(conditional.WhenTrue, step, context);
            int falseResource = GetOrCreateResource(conditional.WhenFalse, step, context);
            return CreateJoinedSynthetic(
                conditional,
                trueResource,
                falseResource,
                conditional.Type,
                step.State,
                context);
        }

        private static int ProcessConditionalAccess(
            IConditionalAccessOperation conditionalAccess,
            Step step,
            AnalysisContext context)
        {
            int operationResource = GetOrCreateResource(conditionalAccess.Operation, step, context);
            int whenNotNullResource = GetOrCreateResource(conditionalAccess.WhenNotNull, step, context);
            return CreateJoinedSynthetic(
                conditionalAccess,
                operationResource,
                whenNotNullResource,
                conditionalAccess.Type,
                step.State,
                context);
        }

        private static int ProcessCoalesce(ICoalesceOperation coalesce, Step step, AnalysisContext context)
        {
            int valueResource = GetOrCreateResource(coalesce.Value, step, context);
            int whenNullResource = GetOrCreateResource(coalesce.WhenNull, step, context);
            return CreateJoinedSynthetic(
                coalesce,
                valueResource,
                whenNullResource,
                coalesce.Type,
                step.State,
                context);
        }

        private static int CreateJoinedSynthetic(
            IOperation operation,
            int firstResource,
            int secondResource,
            ITypeSymbol? resultType,
            StateBuilder state,
            AnalysisContext context)
        {
            Provenance provenance = JoinProvenance(
                GetResourceProvenance(firstResource, state),
                GetResourceProvenance(secondResource, state));
            bool isCopy = provenance == Provenance.None || OwnershipSymbols.IsCopyType(resultType);
            return GetOrCreateSyntheticResource(operation, provenance, isCopy, state, context);
        }

        private static int ProcessTuple(ITupleOperation tuple, Step step, AnalysisContext context)
        {
            Provenance provenance = Provenance.None;
            foreach (IOperation element in tuple.Elements)
            {
                int elementResource = GetOrCreateResource(element, step, context);
                provenance = JoinProvenance(provenance, GetResourceProvenance(elementResource, step.State));
            }
            bool isCopy = provenance == Provenance.None || OwnershipSymbols.IsCopyType(tuple.Type);
            return GetOrCreateSyntheticResource(tuple, provenance, isCopy, step.State, context);
        }

        private static int ProcessArrayCreation(
            IArrayCreationOperation arrayCreation,
            Step step,
            AnalysisContext context)
        {
            Provenance provenance = Provenance.None;
            bool allCopies = true;
            IArrayInitializerOperation? initializer = arrayCreation.Initializer;
            if (initializer != null)
            {
                foreach (IOperation element in initializer.ElementValues)
                {
                    int elementResource = GetOrCreateResource(element, step, context);
                    provenance = JoinProvenance(provenance, GetResourceProvenance(elementResource, step.State));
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
            bool isCopy = provenance == Provenance.None;
            return GetOrCreateSyntheticResource(arrayCreation, provenance, isCopy, step.State, context);
        }

        private static int ProcessArrayElementReference(
            IArrayElementReferenceOperation element,
            Step step,
            AnalysisContext context)
        {
            int arrayResource = GetOrCreateResource(element.ArrayReference, step, context);
            foreach (IOperation index in element.Indices)
            {
                GetOrCreateResource(index, step, context);
            }
            if (arrayResource < 0 || GetResourceProvenance(arrayResource, step.State) != Provenance.Lease)
            {
                return -1;
            }
            return GetOrCreateLeaseMemberResource(element, arrayResource, element.Type, step.State, context);
        }

        private static int GetOrCreateSyntheticResource(
            IOperation operation,
            Provenance provenance,
            bool isCopy,
            StateBuilder state,
            AnalysisContext context)
        {
            int existing;
            if (context.TryGetSyntheticResource(operation, out existing))
            {
                state.SetResource(existing, CreateSyntheticFacts(provenance, isCopy));
                return existing;
            }
            int resourceId = context.AllocateResourceId();
            state.SetResource(resourceId, CreateSyntheticFacts(provenance, isCopy));
            context.AddSyntheticResource(operation, resourceId);
            return resourceId;
        }

        private static ResourceFacts CreateSyntheticFacts(Provenance provenance, bool isCopy)
        {
            return new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Provenance = provenance,
                Owned = provenance == Provenance.Owner,
                IsCopy = isCopy,
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
            };
        }

        private static int CreateOwnedResource(IOperation operation, StateBuilder state, AnalysisContext context)
        {
            int resourceId = context.GetOrCreateOperationResource(operation);
            state.SetResource(resourceId, CreateFacts(Provenance.Owner, true));
            return resourceId;
        }

        private static int CreateLeaseResource(IOperation operation, StateBuilder state, AnalysisContext context)
        {
            int resourceId = context.GetOrCreateOperationResource(operation);
            state.SetResource(resourceId, CreateFacts(Provenance.Lease, false));
            return resourceId;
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

        private static void RecordStoreEscape(
            IOperation target,
            IOperation value,
            int valueResource,
            Step step,
            AnalysisContext context)
        {
            if (valueResource < 0)
            {
                return;
            }
            ResourceFacts? facts = step.State.GetFacts(valueResource);
            bool accepted = IsOwnedFieldTarget(target)
                && facts != null
                && facts.Provenance == Provenance.Owner;
            RecordEscape(EscapeSiteKind.FieldStore, value, valueResource, step, context, accepted);
        }

        private static bool IsOwnedFieldTarget(IOperation target)
        {
            IFieldReferenceOperation? fieldReference = target as IFieldReferenceOperation;
            if (fieldReference != null)
            {
                return OwnershipSymbols.HasOwnershipAttribute(fieldReference.Field, "OwnedField");
            }
            IPropertyReferenceOperation? propertyReference = target as IPropertyReferenceOperation;
            if (propertyReference != null)
            {
                IFieldSymbol? backing = ResolveBackingField(propertyReference.Property);
                return backing != null && OwnershipSymbols.HasOwnershipAttribute(backing, "OwnedField");
            }
            return false;
        }

        private static IFieldSymbol? ResolveBackingField(IPropertySymbol property)
        {
            if (property.ContainingType == null)
            {
                return null;
            }
            string expectedName = "<" + property.Name + ">k__BackingField";
            foreach (ISymbol member in property.ContainingType.GetMembers())
            {
                IFieldSymbol? field = member as IFieldSymbol;
                if (field == null)
                {
                    continue;
                }
                if (ReferenceEquals(field.AssociatedSymbol, property)
                    || string.Equals(field.Name, expectedName, StringComparison.Ordinal))
                {
                    return field;
                }
            }
            return null;
        }

        private static void RecordEscape(
            EscapeSiteKind kind,
            IOperation value,
            int resourceId,
            Step step,
            AnalysisContext context,
            bool accepted)
        {
            if (resourceId < 0)
            {
                return;
            }
            ResourceFacts? facts = step.State.GetFacts(resourceId);
            if (facts == null || facts.Provenance == Provenance.None || facts.IsCopy || accepted)
            {
                return;
            }
            EscapeValueKind valueKind = ToEscapeValueKind(facts.Provenance);
            if (!context.TryRecordEscape((value, kind, valueKind)))
            {
                return;
            }
            context.AddEscape(new EscapeSite(kind, value.Syntax.GetLocation(), valueKind)
            {
                Operation = value
            });
        }

        private static void RecordNestedCaptureIfNeeded(
            IOperation operation,
            ISymbol symbol,
            Step step,
            AnalysisContext context)
        {
            if (!step.RecordEscapes || !IsCapturedOuterSymbol(symbol, context))
            {
                return;
            }
            int resourceId = step.State.GetBinding(symbol);
            ResourceFacts? facts = step.State.GetFacts(resourceId);
            if (facts == null || facts.Provenance == Provenance.None || facts.IsCopy)
            {
                return;
            }
            EscapeValueKind valueKind = ToEscapeValueKind(facts.Provenance);
            if (!context.TryRecordEscape((operation, EscapeSiteKind.Capture, valueKind)))
            {
                return;
            }
            context.AddEscape(new EscapeSite(
                EscapeSiteKind.Capture,
                operation.Syntax.GetLocation(),
                valueKind)
            {
                Operation = operation
            });
        }

        private static bool IsCapturedOuterSymbol(ISymbol symbol, AnalysisContext context)
        {
            if (!context.IsNested || context.NestedIsStatic)
            {
                return false;
            }
            HashSet<ISymbol>? outer = context.OuterSymbols;
            if (outer == null)
            {
                return false;
            }
            return outer.Contains(symbol);
        }

        private static bool ReferencesOuterSymbol(IOperation operation, AnalysisContext context)
        {
            HashSet<ISymbol>? outer = context.OuterSymbols;
            if (outer == null)
            {
                return false;
            }
            Stack<IOperation> pending = new Stack<IOperation>();
            pending.Push(operation);
            while (pending.Count > 0)
            {
                IOperation current = pending.Pop();
                ILocalReferenceOperation? local = current as ILocalReferenceOperation;
                if (local != null && outer.Contains(local.Local))
                {
                    return true;
                }
                IParameterReferenceOperation? parameter = current as IParameterReferenceOperation;
                if (parameter != null && outer.Contains(parameter.Parameter))
                {
                    return true;
                }
                foreach (IOperation child in current.ChildOperations)
                {
                    pending.Push(child);
                }
            }
            return false;
        }

        private static void RecordUseIfMoved(
            IOperation operation,
            int resourceId,
            StateBuilder state,
            AnalysisContext context)
        {
            ResourceFacts? facts = state.GetFacts(resourceId);
            if (facts == null || !facts.Flags.HasFlag(OwnerStates.Moved))
            {
                return;
            }
            bool uncertain = facts.Flags != OwnerStates.Moved;
            context.RecordUse(operation, operation.Syntax.GetLocation(), uncertain);
        }

        private static EscapeValueKind ToEscapeValueKind(Provenance provenance)
        {
            return provenance == Provenance.Owner ? EscapeValueKind.Owner : EscapeValueKind.Lease;
        }

        private static ISymbol? TryGetVariableSymbol(IOperation operation)
        {
            IOperation current = Unwrap(operation);
            ILocalReferenceOperation? localReference = current as ILocalReferenceOperation;
            if (localReference != null)
            {
                return localReference.Local;
            }
            IParameterReferenceOperation? parameterReference = current as IParameterReferenceOperation;
            if (parameterReference != null)
            {
                return parameterReference.Parameter;
            }
            IDeclarationExpressionOperation? declaration = current as IDeclarationExpressionOperation;
            if (declaration != null)
            {
                return TryGetVariableSymbol(declaration.Expression);
            }
            return null;
        }

        /// <summary>
        /// Joins two states. A local that refers to different resources on the two paths gets a phi
        /// resource for this join block built only from the facts of the resources it refers to on each side.
        /// </summary>
        private static OwnershipState Join(
            OwnershipState existing,
            OwnershipState incoming,
            AnalysisContext context,
            int joinBlockOrdinal)
        {
            Dictionary<ISymbol, int> bindings = new Dictionary<ISymbol, int>(SymbolEqualityComparer.Default);
            Dictionary<int, ResourceFacts> resources = new Dictionary<int, ResourceFacts>();
            HashSet<ISymbol> symbols = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (ISymbol symbol in existing.Bindings.Keys)
            {
                symbols.Add(symbol);
            }
            foreach (ISymbol symbol in incoming.Bindings.Keys)
            {
                symbols.Add(symbol);
            }

            foreach (ISymbol symbol in symbols)
            {
                JoinBinding(symbol, existing, incoming, context, joinBlockOrdinal, bindings, resources);
            }

            return new OwnershipState
            {
                Bindings = ToImmutableBindings(bindings),
                Resources = ToImmutableResources(resources)
            };
        }

        private static void JoinBinding(
            ISymbol symbol,
            OwnershipState existing,
            OwnershipState incoming,
            AnalysisContext context,
            int joinBlockOrdinal,
            Dictionary<ISymbol, int> bindings,
            Dictionary<int, ResourceFacts> resources)
        {
            int firstId;
            int secondId;
            bool hasFirst = existing.Bindings.TryGetValue(symbol, out firstId);
            bool hasSecond = incoming.Bindings.TryGetValue(symbol, out secondId);

            if (hasFirst && hasSecond)
            {
                if (firstId == secondId)
                {
                    ResourceFacts joined = JoinFacts(GetFacts(existing, firstId), GetFacts(incoming, secondId));
                    bindings[symbol] = firstId;
                    AddResource(resources, firstId, joined);
                    return;
                }
                ResourceFacts combined = JoinFacts(GetFacts(existing, firstId), GetFacts(incoming, secondId));
                int phi = context.GetOrCreatePhiResource(symbol, joinBlockOrdinal, combined);
                bindings[symbol] = phi;
                AddResource(resources, phi, context.GetPhiFacts(symbol, joinBlockOrdinal));
                return;
            }

            if (hasFirst)
            {
                bindings[symbol] = firstId;
                AddResource(resources, firstId, GetFacts(existing, firstId));
                return;
            }

            if (hasSecond)
            {
                bindings[symbol] = secondId;
                AddResource(resources, secondId, GetFacts(incoming, secondId));
            }
        }

        private static void AddResource(Dictionary<int, ResourceFacts> resources, int resourceId, ResourceFacts facts)
        {
            ResourceFacts current;
            if (resources.TryGetValue(resourceId, out current))
            {
                resources[resourceId] = JoinFacts(current, facts);
            }
            else
            {
                resources[resourceId] = facts;
            }
        }

        private static ResourceFacts GetFacts(OwnershipState state, int resourceId)
        {
            ResourceFacts? facts;
            if (state.Resources.TryGetValue(resourceId, out facts))
            {
                return facts;
            }
            return CreateFacts(Provenance.None, false);
        }

        private static ResourceFacts JoinFacts(ResourceFacts first, ResourceFacts second)
        {
            Provenance provenance = JoinProvenance(first.Provenance, second.Provenance);
            bool isCopy = JoinIsCopy(first, second);
            return new ResourceFacts
            {
                Flags = first.Flags | second.Flags,
                Owned = first.Owned || second.Owned,
                Provenance = provenance,
                IsCopy = isCopy,
                LiveLeases = first.LiveLeases.Union(second.LiveLeases)
            };
        }

        private static bool JoinIsCopy(ResourceFacts first, ResourceFacts second)
        {
            if (first.Provenance == Provenance.None)
            {
                return second.IsCopy;
            }
            if (second.Provenance == Provenance.None)
            {
                return first.IsCopy;
            }
            return first.IsCopy && second.IsCopy;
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

        private static bool FactsEqual(ResourceFacts first, ResourceFacts second)
        {
            return first.Flags == second.Flags
                && first.Owned == second.Owned
                && first.IsCopy == second.IsCopy
                && first.Provenance == second.Provenance
                && first.LiveLeases.SetEquals(second.LiveLeases);
        }

        private static bool StateEquals(OwnershipState first, OwnershipState second)
        {
            if (first.Bindings.Count != second.Bindings.Count || first.Resources.Count != second.Resources.Count)
            {
                return false;
            }
            foreach (KeyValuePair<ISymbol, int> pair in first.Bindings)
            {
                int value;
                if (!second.Bindings.TryGetValue(pair.Key, out value) || value != pair.Value)
                {
                    return false;
                }
            }
            foreach (KeyValuePair<int, ResourceFacts> pair in first.Resources)
            {
                ResourceFacts? value;
                if (!second.Resources.TryGetValue(pair.Key, out value) || !FactsEqual(pair.Value, value))
                {
                    return false;
                }
            }
            return true;
        }

        private static ImmutableDictionary<ISymbol, int> ToImmutableBindings(Dictionary<ISymbol, int> bindings)
        {
            ImmutableDictionary<ISymbol, int>.Builder builder =
                ImmutableDictionary.CreateBuilder<ISymbol, int>(SymbolEqualityComparer.Default);
            foreach (KeyValuePair<ISymbol, int> pair in bindings)
            {
                builder.Add(pair.Key, pair.Value);
            }
            return builder.ToImmutable();
        }

        private static ImmutableDictionary<int, ResourceFacts> ToImmutableResources(Dictionary<int, ResourceFacts> resources)
        {
            ImmutableDictionary<int, ResourceFacts>.Builder builder =
                ImmutableDictionary.CreateBuilder<int, ResourceFacts>();
            foreach (KeyValuePair<int, ResourceFacts> pair in resources)
            {
                builder.Add(pair.Key, pair.Value);
            }
            return builder.ToImmutable();
        }

        private readonly struct Step
        {
            internal Step(StateBuilder state, bool recordEscapes, bool collectUses)
            {
                State = state;
                RecordEscapes = recordEscapes;
                CollectUses = collectUses;
            }

            internal bool CollectUses { get; }

            internal bool RecordEscapes { get; }

            internal StateBuilder State { get; }
        }

        private sealed class PhiInfo
        {
            internal PhiInfo(int resourceId, ResourceFacts facts)
            {
                ResourceId = resourceId;
                Facts = facts;
            }

            internal ResourceFacts Facts { get; set; }

            internal int ResourceId { get; }
        }

        private sealed class AnalysisContext
        {
            private readonly List<EscapeSite> _escapes = new List<EscapeSite>();
            private readonly Dictionary<(IOperation, int), int> _leaseValueResources = new Dictionary<(IOperation, int), int>();
            private readonly Dictionary<IOperation, int> _operationResources = new Dictionary<IOperation, int>();
            private readonly Dictionary<ISymbol, Dictionary<int, PhiInfo>> _phiResources =
                new Dictionary<ISymbol, Dictionary<int, PhiInfo>>(SymbolEqualityComparer.Default);
            private readonly HashSet<(IOperation, EscapeSiteKind, EscapeValueKind)> _recordedEscapes =
                new HashSet<(IOperation, EscapeSiteKind, EscapeValueKind)>();
            private readonly HashSet<IOperation> _recordedUses = new HashSet<IOperation>();
            private readonly Dictionary<IOperation, int> _syntheticResources = new Dictionary<IOperation, int>();
            private readonly List<OwnershipUse> _uses = new List<OwnershipUse>();
            private OwnershipState _aggregate = OwnershipState.Empty;
            private int _nextResourceId;

            internal AnalysisContext(OwnershipSymbols symbols, bool strict, CancellationToken token)
            {
                Symbols = symbols;
                Strict = strict;
                Token = token;
                NoneResourceId = AllocateResourceId();
                NoneFacts = CreateFacts(Provenance.None, false);
            }

            internal ControlFlowGraph? CurrentCfg { get; set; }

            internal IMethodSymbol? CurrentMethod { get; set; }

            internal bool IsNested { get; set; }

            internal bool NestedIsStatic { get; set; }

            internal ResourceFacts NoneFacts { get; }

            internal int NoneResourceId { get; }

            internal HashSet<ISymbol>? OuterSymbols { get; set; }

            internal bool Strict { get; }

            internal OwnershipSymbols Symbols { get; }

            internal CancellationToken Token { get; }

            internal void AddAggregate(OwnershipState state)
            {
                _aggregate = Join(_aggregate, state, this, -1);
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

            internal ResourceFacts GetPhiFacts(ISymbol symbol, int joinBlockOrdinal)
            {
                Dictionary<int, PhiInfo>? blocks;
                PhiInfo? phi;
                if (_phiResources.TryGetValue(symbol, out blocks) && blocks.TryGetValue(joinBlockOrdinal, out phi))
                {
                    return phi.Facts;
                }
                return CreateFacts(Provenance.None, false);
            }

            internal int GetOrCreateOperationResource(IOperation operation)
            {
                int resourceId;
                if (_operationResources.TryGetValue(operation, out resourceId))
                {
                    return resourceId;
                }
                resourceId = AllocateResourceId();
                _operationResources.Add(operation, resourceId);
                return resourceId;
            }

            internal int GetOrCreatePhiResource(ISymbol symbol, int joinBlockOrdinal, ResourceFacts facts)
            {
                Dictionary<int, PhiInfo>? blocks;
                if (!_phiResources.TryGetValue(symbol, out blocks))
                {
                    blocks = new Dictionary<int, PhiInfo>();
                    _phiResources.Add(symbol, blocks);
                }
                PhiInfo? phi;
                if (blocks.TryGetValue(joinBlockOrdinal, out phi))
                {
                    phi.Facts = JoinFacts(phi.Facts, facts);
                    return phi.ResourceId;
                }
                int resourceId = AllocateResourceId();
                blocks.Add(joinBlockOrdinal, new PhiInfo(resourceId, facts));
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

            internal void ThrowIfCancellationRequested()
            {
                Token.ThrowIfCancellationRequested();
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
                int resourceId;
                if (_bindings.TryGetValue(symbol, out resourceId))
                {
                    return resourceId;
                }
                return -1;
            }

            internal ResourceFacts? GetFacts(int resourceId)
            {
                ResourceFacts? facts;
                if (_resources.TryGetValue(resourceId, out facts))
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
                ImmutableDictionary<ISymbol, int>.Builder bindings =
                    ImmutableDictionary.CreateBuilder<ISymbol, int>(SymbolEqualityComparer.Default);
                foreach (KeyValuePair<ISymbol, int> pair in _bindings)
                {
                    bindings.Add(pair.Key, pair.Value);
                }

                ImmutableDictionary<int, ResourceFacts>.Builder resources =
                    ImmutableDictionary.CreateBuilder<int, ResourceFacts>();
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
                if (flags == facts.Flags)
                {
                    return;
                }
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
