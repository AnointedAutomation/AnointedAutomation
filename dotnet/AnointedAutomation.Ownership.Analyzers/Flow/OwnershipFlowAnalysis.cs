// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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
            analysisContext.Model = cfg.OriginalOperation.SemanticModel;
            IMethodSymbol? method = GetMethodSymbol(cfg);
            AnalyzeGraph(cfg, method, analysisContext);
            CollectConflictingCaptures(cfg, symbols, strict, analysisContext);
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
        private static void AddCaptureIfEligible(
            List<CaptureRecord> captures,
            SymbolReference reference,
            SyntaxNode bodySyntax,
            AnalysisContext analysisContext,
            IOperation call,
            int delegateIndex)
        {
            if (!TryResolveConcurrentMethod(call, analysisContext, out OwnershipSymbols symbols, out bool strictUnknown, out bool parallelSelf))
            {
                return;
            }

            if (!IsCapturedFromOutside(reference.Symbol, bodySyntax))
            {
                return;
            }

            CaptureKind kind = GetCaptureKind(reference.Symbol, symbols, out ITypeSymbol? viewType);
            if (kind == CaptureKind.None)
            {
                return;
            }

            bool shareable = kind == CaptureKind.ReadLease && viewType != null && symbols.HasThreadShareable(viewType);
            captures.Add(new CaptureRecord(reference.Key, reference.Symbol, reference.Operation, call, delegateIndex)
            {
                Kind = kind,
                ParallelSelf = parallelSelf,
                StrictUnknown = strictUnknown,
                ViewShareable = shareable
            });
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
        private static void AnalyzeFlowAnonymousFunction(IFlowAnonymousFunctionOperation flow, StateBuilder state, AnalysisContext analysisContext)
        {
            ControlFlowGraph? lambdaCfg = null;
            if (analysisContext.CurrentGraph != null)
            {
                lambdaCfg = analysisContext.CurrentGraph.GetAnonymousFunctionControlFlowGraphInScope(flow, CancellationToken.None);
            }

            if (lambdaCfg != null)
            {
                AnalyzeGraph(lambdaCfg, flow.Symbol, analysisContext, state.ToState());
                return;
            }

            SemanticModel? model = analysisContext.Model;
            if (model == null)
            {
                return;
            }

            foreach (SyntaxReference syntaxReference in flow.Symbol.DeclaringSyntaxReferences)
            {
                SyntaxNode syntax = syntaxReference.GetSyntax();
                IOperation? operation = model.GetOperation(syntax);
                if (operation is IAnonymousFunctionOperation anonymous && anonymous.Body != null)
                {
                    StateBuilder lambdaState = new StateBuilder(state.ToState());
                    ProcessOperation(anonymous.Body, lambdaState, analysisContext, collectUses: true);
                }
            }
        }
        private static void AnalyzeGraph(ControlFlowGraph cfg, IMethodSymbol? method, AnalysisContext analysisContext)
        {
            AnalyzeGraph(cfg, method, analysisContext, seed: null);
        }
        private static void AnalyzeGraph(ControlFlowGraph cfg, IMethodSymbol? method, AnalysisContext analysisContext, OwnershipState? seed)
        {
            ControlFlowGraph? previousGraph = analysisContext.CurrentGraph;
            analysisContext.CurrentGraph = cfg;
            try
            {
                List<int>[] successors = BuildSuccessors(cfg);
                OwnershipState?[] entries = ComputeFixedPoint(cfg, method, analysisContext, successors, seed);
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
            finally
            {
                analysisContext.CurrentGraph = previousGraph;
            }
        }
        private static Dictionary<SyntaxNode, BlockLocation> BuildBlockLocations(ControlFlowGraph cfg)
        {
            Dictionary<SyntaxNode, BlockLocation> locations = new Dictionary<SyntaxNode, BlockLocation>();
            foreach (BasicBlock block in cfg.Blocks)
            {
                int order = 0;
                foreach (IOperation operation in block.Operations)
                {
                    RegisterLocations(operation, block.Ordinal, order, locations);
                    order++;
                }

                if (block.BranchValue != null)
                {
                    RegisterLocations(block.BranchValue, block.Ordinal, order, locations);
                }
            }

            return locations;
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
        private static void CollectCapturesFromBody(
            IOperation? body,
            SyntaxNode bodySyntax,
            IOperation call,
            int delegateIndex,
            AnalysisContext analysisContext,
            List<CaptureRecord> captures)
        {
            if (body == null)
            {
                return;
            }

            if (!TryResolveConcurrentMethod(call, analysisContext, out _, out _, out _))
            {
                return;
            }

            List<SymbolReference> lambdaReferences = new List<SymbolReference>();
            CollectSymbolReferences(body, lambdaReferences);
            foreach (SymbolReference reference in lambdaReferences)
            {
                AddCaptureIfEligible(captures, reference, bodySyntax, analysisContext, call, delegateIndex);
            }
        }
        private static void CollectConflictingCaptures(
            ControlFlowGraph cfg,
            OwnershipSymbols symbols,
            bool strict,
            AnalysisContext analysisContext)
        {
            HashSet<IMethodSymbol> visited = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
            IMethodSymbol? method = GetMethodSymbol(cfg);
            if (method != null)
            {
                visited.Add(method);
            }

            CollectConflictingCaptures(cfg, symbols, strict, analysisContext, visited);
        }
        private static void CollectConflictingCaptures(
            ControlFlowGraph cfg,
            OwnershipSymbols symbols,
            bool strict,
            AnalysisContext analysisContext,
            HashSet<IMethodSymbol> visited)
        {
            List<IOperation> topLevelOperations = new List<IOperation>();
            List<IOperation> allOperations = new List<IOperation>();
            List<IFlowAnonymousFunctionOperation> flows = new List<IFlowAnonymousFunctionOperation>();
            CollectGraphOperations(cfg, topLevelOperations, allOperations, flows);

            Dictionary<SyntaxNode, BlockLocation> locations = BuildBlockLocations(cfg);
            Dictionary<SymbolKey, List<SyntaxNode>> references = CollectReferences(topLevelOperations);

            List<CaptureRecord> captures = new List<CaptureRecord>();
            ScanConcurrentOperations(allOperations, analysisContext, captures);
            if (captures.Count > 0)
            {
                List<int>[] successors = BuildSuccessors(cfg);
                ReportCaptureConflicts(captures, references, locations, successors, analysisContext);
            }

            RecurseNestedGraphs(cfg, flows, symbols, strict, analysisContext, visited);
        }
        private static void CollectGraphOperations(
            ControlFlowGraph cfg,
            List<IOperation> topLevelOperations,
            List<IOperation> allOperations,
            List<IFlowAnonymousFunctionOperation> flows)
        {
            foreach (BasicBlock block in cfg.Blocks)
            {
                foreach (IOperation operation in block.Operations)
                {
                    topLevelOperations.Add(operation);
                    CollectOperationTree(operation, allOperations, flows);
                }

                if (block.BranchValue != null)
                {
                    topLevelOperations.Add(block.BranchValue);
                    CollectOperationTree(block.BranchValue, allOperations, flows);
                }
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
        private static void CollectOperationTree(
            IOperation operation,
            List<IOperation> allOperations,
            List<IFlowAnonymousFunctionOperation> flows)
        {
            allOperations.Add(operation);
            if (operation is IFlowAnonymousFunctionOperation flow)
            {
                flows.Add(flow);
                return;
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                CollectOperationTree(child, allOperations, flows);
            }
        }
        private static Dictionary<SymbolKey, List<SyntaxNode>> CollectReferences(List<IOperation> topLevelOperations)
        {
            Dictionary<SymbolKey, List<SyntaxNode>> references = new Dictionary<SymbolKey, List<SyntaxNode>>();
            foreach (IOperation operation in topLevelOperations)
            {
                List<SymbolReference> operationReferences = new List<SymbolReference>();
                CollectSymbolReferences(operation, operationReferences);
                foreach (SymbolReference reference in operationReferences)
                {
                    if (!references.TryGetValue(reference.Key, out List<SyntaxNode>? list))
                    {
                        list = new List<SyntaxNode>();
                        references.Add(reference.Key, list);
                    }

                    list.Add(reference.Operation.Syntax);
                }
            }

            return references;
        }
        private static void CollectSymbolReferences(IOperation operation, List<SymbolReference> output)
        {
            if (operation is INameOfOperation)
            {
                return;
            }

            if (operation is IAnonymousFunctionOperation
                || operation is IFlowAnonymousFunctionOperation
                || operation is ILocalFunctionOperation)
            {
                return;
            }

            if (operation is ILocalReferenceOperation localReference)
            {
                output.Add(new SymbolReference(CreateSymbolKey(localReference.Local, operation), localReference.Local, operation));
            }
            else if (operation is IParameterReferenceOperation parameterReference)
            {
                output.Add(new SymbolReference(CreateSymbolKey(parameterReference.Parameter, operation), parameterReference.Parameter, operation));
            }
            else if (operation is IFieldReferenceOperation fieldReference)
            {
                output.Add(new SymbolReference(CreateSymbolKey(fieldReference.Field, operation), fieldReference.Field, operation));
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                CollectSymbolReferences(child, output);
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
            List<int>[] successors,
            OwnershipState? seed)
        {
            OwnershipState?[] entries = new OwnershipState?[cfg.Blocks.Length];
            bool[] inQueue = new bool[cfg.Blocks.Length];
            Queue<int> queue = new Queue<int>();
            OwnershipState? initialState = seed;
            if (initialState == null)
            {
                initialState = CreateInitialState(method, analysisContext);
            }

            entries[0] = initialState;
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
                    LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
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
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
            });
            return resourceId;
        }
        private static SymbolKey CreateSymbolKey(ISymbol symbol, IOperation operation)
        {
            if (symbol is IFieldSymbol && operation is IFieldReferenceOperation fieldReference)
            {
                IOperation? instance = fieldReference.Instance;
                while (instance is IConversionOperation conversion)
                {
                    instance = conversion.Operand;
                }

                while (instance is IParenthesizedOperation parenthesized)
                {
                    instance = parenthesized.Operand;
                }

                if (instance == null)
                {
                    return new SymbolKey(symbol, null, false, null);
                }

                if (instance is ILocalReferenceOperation localReference)
                {
                    return new SymbolKey(symbol, localReference.Local, false, null);
                }

                if (instance is IParameterReferenceOperation parameterReference)
                {
                    return new SymbolKey(symbol, parameterReference.Parameter, false, null);
                }

                if (instance is IInstanceReferenceOperation)
                {
                    return new SymbolKey(symbol, null, true, null);
                }

                return new SymbolKey(symbol, null, false, instance);
            }

            return new SymbolKey(symbol, null, false, null);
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
                OwnershipState joined;
                if (existing == null)
                {
                    joined = blockExit;
                }
                else
                {
                    joined = Join(existing, blockExit);
                }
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
                && first.LiveLeases.SetEquals(second.LiveLeases);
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
        private static IOperation? GetAnonymousBody(IFlowAnonymousFunctionOperation flow, SemanticModel? model, out SyntaxNode? bodySyntax)
        {
            bodySyntax = null;
            if (model == null)
            {
                return null;
            }

            foreach (SyntaxReference syntaxReference in flow.Symbol.DeclaringSyntaxReferences)
            {
                SyntaxNode syntax = syntaxReference.GetSyntax();
                IOperation? operation = model.GetOperation(syntax);
                if (operation is IAnonymousFunctionOperation anonymous && anonymous.Body != null)
                {
                    bodySyntax = anonymous.Syntax;
                    return anonymous.Body;
                }
            }

            return null;
        }
        private static SyntaxNode? GetBodyNode(SyntaxNode syntax)
        {
            if (syntax is LocalFunctionStatementSyntax localFunction)
            {
                if (localFunction.Body != null)
                {
                    return localFunction.Body;
                }

                if (localFunction.ExpressionBody != null)
                {
                    return localFunction.ExpressionBody.Expression;
                }
            }
            else if (syntax is MethodDeclarationSyntax methodDeclaration)
            {
                if (methodDeclaration.Body != null)
                {
                    return methodDeclaration.Body;
                }

                if (methodDeclaration.ExpressionBody != null)
                {
                    return methodDeclaration.ExpressionBody.Expression;
                }
            }

            return null;
        }
        private static CaptureKind GetCaptureKind(ISymbol symbol, OwnershipSymbols symbols, out ITypeSymbol? viewType)
        {
            viewType = null;
            ITypeSymbol? type = null;
            if (symbol is ILocalSymbol local)
            {
                type = local.Type;
            }
            else if (symbol is IParameterSymbol parameter)
            {
                type = parameter.Type;
            }
            else if (symbol is IFieldSymbol field)
            {
                type = field.Type;
            }

            if (type == null)
            {
                return CaptureKind.None;
            }

            if (symbols.IsOwnerType(type))
            {
                return CaptureKind.Owner;
            }

            if (symbols.IsWriteLeaseType(type))
            {
                return CaptureKind.WriteLease;
            }

            if (symbols.IsReadLeaseType(type))
            {
                if (type is INamedTypeSymbol named && named.TypeArguments.Length > 0)
                {
                    viewType = named.TypeArguments[0];
                }

                return CaptureKind.ReadLease;
            }

            return CaptureKind.None;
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
        private static ISymbol? GetLeaseOwnerKey(ISymbol leaseSymbol, SemanticModel? model)
        {
            if (model == null)
            {
                return null;
            }

            foreach (SyntaxReference syntaxReference in leaseSymbol.DeclaringSyntaxReferences)
            {
                SyntaxNode syntax = syntaxReference.GetSyntax();
                if (!(syntax is VariableDeclaratorSyntax declarator) || declarator.Initializer == null)
                {
                    continue;
                }

                IOperation? initializer = model.GetOperation(declarator.Initializer.Value);
                ISymbol? ownerKey = GetOwnerFromLeaseCreation(initializer);
                if (ownerKey != null)
                {
                    return ownerKey;
                }
            }

            return null;
        }
        private static IOperation? GetMethodBodyOperation(IMethodSymbol method, SemanticModel? model, out SyntaxNode? bodySyntax)
        {
            bodySyntax = null;
            if (model == null)
            {
                return null;
            }

            foreach (SyntaxReference syntaxReference in method.DeclaringSyntaxReferences)
            {
                SyntaxNode syntax = syntaxReference.GetSyntax();
                SyntaxNode? body = GetBodyNode(syntax);
                if (body == null)
                {
                    continue;
                }

                IOperation? operation = model.GetOperation(body);
                if (operation != null)
                {
                    bodySyntax = body;
                    return operation;
                }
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
        private static ISymbol? GetOwnerFromInvocation(IInvocationOperation invocation)
        {
            if (invocation.Instance == null)
            {
                return null;
            }

            if (TryGetReferencedSymbol(invocation.Instance, out ISymbol? owner))
            {
                return owner;
            }

            return null;
        }
        private static ISymbol? GetOwnerFromLeaseCreation(IOperation? operation)
        {
            if (operation == null)
            {
                return null;
            }

            IOperation current = operation;
            while (current is IConversionOperation conversion)
            {
                current = conversion.Operand;
            }

            while (current is IParenthesizedOperation parenthesized)
            {
                current = parenthesized.Operand;
            }

            if (current is IObjectCreationOperation creation)
            {
                return GetOwnerFromObjectCreation(creation);
            }

            if (current is IInvocationOperation invocation)
            {
                return GetOwnerFromInvocation(invocation);
            }

            return null;
        }
        private static ISymbol? GetOwnerFromObjectCreation(IObjectCreationOperation creation)
        {
            if (creation.Arguments.Length == 0)
            {
                return null;
            }

            IOperation argument = creation.Arguments[0].Value;
            while (argument is IConversionOperation argumentConversion)
            {
                argument = argumentConversion.Operand;
            }

            if (argument is IPropertyReferenceOperation propertyReference && propertyReference.Instance != null && TryGetReferencedSymbol(propertyReference.Instance, out ISymbol? owner))
            {
                return owner;
            }

            if (TryGetReferencedSymbol(argument, out ISymbol? directOwner))
            {
                return directOwner;
            }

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
        private static bool HasCallerUseAfter(
            CaptureRecord capture,
            BlockLocation callLocation,
            bool callBlockInCycle,
            Dictionary<SymbolKey, List<SyntaxNode>> references,
            Dictionary<SyntaxNode, BlockLocation> locations,
            List<int>[] successors)
        {
            if (!references.TryGetValue(capture.Key, out List<SyntaxNode>? useSyntaxes))
            {
                return false;
            }

            foreach (SyntaxNode useSyntax in useSyntaxes)
            {
                if (!locations.TryGetValue(useSyntax, out BlockLocation? useLocation))
                {
                    continue;
                }

                if (ReferenceEquals(useSyntax, capture.Operation.Syntax))
                {
                    continue;
                }

                if (IsLocationAfter(callLocation, capture.Call.Syntax, useLocation, useSyntax, callBlockInCycle, successors))
                {
                    return true;
                }
            }

            return false;
        }
        private static bool HasConcurrentCaptureConflict(
            CaptureRecord capture,
            List<CaptureRecord> captures,
            BlockLocation callLocation,
            bool callBlockInCycle,
            Dictionary<SyntaxNode, BlockLocation> locations,
            List<int>[] successors,
            AnalysisContext analysisContext)
        {
            foreach (CaptureRecord other in captures)
            {
                if (ReferenceEquals(other, capture))
                {
                    continue;
                }

                if (!locations.TryGetValue(other.Call.Syntax, out BlockLocation? otherLocation))
                {
                    continue;
                }

                if (!IsConcurrent(capture, other, callLocation, otherLocation, callBlockInCycle, successors))
                {
                    continue;
                }

                if (capture.Key.Equals(other.Key))
                {
                    return true;
                }

                if (HasWriteLeaseOwnerConflict(capture, other, analysisContext))
                {
                    return true;
                }
            }

            return false;
        }
        private static bool HasWriteLeaseOwnerConflict(CaptureRecord capture, CaptureRecord other, AnalysisContext analysisContext)
        {
            if (capture.Kind != CaptureKind.WriteLease || other.Kind != CaptureKind.WriteLease)
            {
                return false;
            }

            ISymbol? thisOwner = GetLeaseOwnerKey(capture.Symbol, analysisContext.Model);
            ISymbol? otherOwner = GetLeaseOwnerKey(other.Symbol, analysisContext.Model);
            return thisOwner != null && otherOwner != null && SymbolEqualityComparer.Default.Equals(thisOwner, otherOwner);
        }
        private static bool IsBlockInCycle(List<int>[] successors, int block)
        {
            Queue<int> queue = new Queue<int>();
            HashSet<int> visited = new HashSet<int>();
            foreach (int next in successors[block])
            {
                if (next == block)
                {
                    return true;
                }

                if (visited.Add(next))
                {
                    queue.Enqueue(next);
                }
            }

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (int next in successors[current])
                {
                    if (next == block)
                    {
                        return true;
                    }

                    if (visited.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return false;
        }
        private static bool IsCapturedFromOutside(ISymbol symbol, SyntaxNode lambdaSyntax)
        {
            if (symbol is ILocalSymbol || symbol is IParameterSymbol)
            {
                foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
                {
                    SyntaxNode declaration = reference.GetSyntax();
                    if (declaration.SpanStart >= lambdaSyntax.SpanStart && declaration.Span.End <= lambdaSyntax.Span.End)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static bool IsConcurrent(
            CaptureRecord capture,
            CaptureRecord other,
            BlockLocation callLocation,
            BlockLocation otherLocation,
            bool callBlockInCycle,
            List<int>[] successors)
        {
            if (capture.Call.Syntax == other.Call.Syntax)
            {
                return capture.DelegateIndex != other.DelegateIndex || callBlockInCycle;
            }

            bool otherBlockInCycle = IsBlockInCycle(successors, otherLocation.BlockOrdinal);
            return IsLocationAfter(callLocation, capture.Call.Syntax, otherLocation, other.Call.Syntax, callBlockInCycle, successors)
                || IsLocationAfter(otherLocation, other.Call.Syntax, callLocation, capture.Call.Syntax, otherBlockInCycle, successors);
        }
        private static bool IsLocationAfter(
            BlockLocation call,
            SyntaxNode callSyntax,
            BlockLocation use,
            SyntaxNode useSyntax,
            bool callBlockInCycle,
            List<int>[] successors)
        {
            if (call.BlockOrdinal == use.BlockOrdinal)
            {
                if (callBlockInCycle)
                {
                    return true;
                }

                if (use.Order != call.Order)
                {
                    return use.Order > call.Order;
                }

                return useSyntax.SpanStart >= callSyntax.Span.End;
            }

            return IsReachable(successors, call.BlockOrdinal, use.BlockOrdinal);
        }
        private static bool IsReachable(List<int>[] successors, int from, int to)
        {
            Queue<int> queue = new Queue<int>();
            HashSet<int> visited = new HashSet<int>();
            foreach (int next in successors[from])
            {
                if (next == to)
                {
                    return true;
                }

                if (visited.Add(next))
                {
                    queue.Enqueue(next);
                }
            }

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (int next in successors[current])
                {
                    if (next == to)
                    {
                        return true;
                    }

                    if (visited.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return false;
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
                LiveLeases = first.LiveLeases.Union(second.LiveLeases)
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
                if (parameter != null && analysisContext.Symbols.HasTransfersOwnership(parameter))
                {
                    int transferred = GetResourceIdOfExpression(argument.Value, state, analysisContext, collectUses);
                    if (transferred >= 0)
                    {
                        if (collectUses)
                        {
                            RecordUseIfMoved(argument.Value, transferred, state, analysisContext);
                        }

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
            return state.ToState();
        }
        private static void ProcessConcurrentInvocation(
            IInvocationOperation invocation,
            AnalysisContext analysisContext,
            List<CaptureRecord> captures)
        {
            ProcessConcurrentOperation(invocation, invocation.TargetMethod, invocation.Arguments, analysisContext, captures);
        }
        private static void ProcessConcurrentObjectCreation(
            IObjectCreationOperation creation,
            AnalysisContext analysisContext,
            List<CaptureRecord> captures)
        {
            ProcessConcurrentOperation(creation, creation.Constructor, creation.Arguments, analysisContext, captures);
        }
        private static void ProcessConcurrentOperation(
            IOperation call,
            IMethodSymbol? method,
            ImmutableArray<IArgumentOperation> arguments,
            AnalysisContext analysisContext,
            List<CaptureRecord> captures)
        {
            if (method == null)
            {
                return;
            }

            int delegateIndex = 0;
            foreach (IArgumentOperation argument in arguments)
            {
                ProcessDelegateArgument(argument.Value, call, ref delegateIndex, analysisContext, captures);
            }
        }
        private static void ProcessDelegateArgument(
            IOperation value,
            IOperation call,
            ref int delegateIndex,
            AnalysisContext analysisContext,
            List<CaptureRecord> captures)
        {
            IOperation? current = value;
            while (current is IConversionOperation conversion)
            {
                current = conversion.Operand;
            }

            while (current is IParenthesizedOperation parenthesized)
            {
                current = parenthesized.Operand;
            }

            if (current == null)
            {
                return;
            }

            if (TryProcessArrayCreation(current, call, ref delegateIndex, analysisContext, captures))
            {
                return;
            }

            if (TryProcessCollectionExpression(current, call, ref delegateIndex, analysisContext, captures))
            {
                return;
            }

            if (TryProcessDelegateCreation(current, call, ref delegateIndex, analysisContext, captures))
            {
                return;
            }

            if (TryProcessFlowAnonymous(current, call, ref delegateIndex, analysisContext, captures))
            {
                return;
            }

            if (TryProcessAnonymous(current, call, ref delegateIndex, analysisContext, captures))
            {
                return;
            }

            if (TryProcessMethodReference(current, call, ref delegateIndex, analysisContext, captures))
            {
                return;
            }

            TryProcessLocalReference(current, call, ref delegateIndex, analysisContext, captures);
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
                ProcessInvocationOperands(invocation, state, analysisContext, collectUses);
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
            if (collectUses && invocation.Instance != null)
            {
                RecordUseIfMoved(invocation.Instance, targetResource, state, analysisContext);
            }

            bool owned = original != null && original.Owned;
            state.Transition(targetResource, OwnerStates.Moved);
            int successor = analysisContext.GetOrCreateOperationResource(invocation);
            state.SetResource(successor, new ResourceFacts
            {
                Flags = OwnerStates.Live,
                Owned = owned,
                LiveLeases = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default)
            });
            return successor;
        }
        private static int ProcessOperation(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (operation is INameOfOperation)
            {
                return -1;
            }
            if (TryProcessDeclaration(operation, state, analysisContext, collectUses, out int declarationResult))
            {
                return declarationResult;
            }
            if (TryProcessAnonymousFunction(operation, state, analysisContext, collectUses))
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
        private static int ProcessVariableDeclaration(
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
                    foreach (IVariableDeclaratorOperation declarator in declaration.Declarators)
                    {
                        state.SetBinding(declarator.Symbol, valueResource);
                    }
                }
            }
            return -1;
        }
        private static int ProcessVariableDeclarationGroup(
            IVariableDeclarationGroupOperation group,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            foreach (IVariableDeclarationOperation declaration in group.Declarations)
            {
                ProcessOperation(declaration, state, analysisContext, collectUses);
            }
            return -1;
        }
        private static int ProcessVariableDeclarator(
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
                }
            }
            return -1;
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
        private static void RecurseNestedGraphs(
            ControlFlowGraph cfg,
            List<IFlowAnonymousFunctionOperation> flows,
            OwnershipSymbols symbols,
            bool strict,
            AnalysisContext analysisContext,
            HashSet<IMethodSymbol> visited)
        {
            foreach (IFlowAnonymousFunctionOperation flow in flows)
            {
                if (!visited.Add(flow.Symbol))
                {
                    continue;
                }

                ControlFlowGraph? lambdaCfg = cfg.GetAnonymousFunctionControlFlowGraphInScope(flow, CancellationToken.None);
                if (lambdaCfg != null)
                {
                    CollectConflictingCaptures(lambdaCfg, symbols, strict, analysisContext, visited);
                }
            }

            foreach (IMethodSymbol localFunction in cfg.LocalFunctions)
            {
                if (!visited.Add(localFunction))
                {
                    continue;
                }

                ControlFlowGraph? localCfg = cfg.GetLocalFunctionControlFlowGraphInScope(localFunction, CancellationToken.None);
                if (localCfg != null)
                {
                    CollectConflictingCaptures(localCfg, symbols, strict, analysisContext, visited);
                }
            }
        }
        private static void RegisterLocations(
            IOperation operation,
            int blockOrdinal,
            int order,
            Dictionary<SyntaxNode, BlockLocation> locations)
        {
            locations[operation.Syntax] = new BlockLocation(blockOrdinal, order, operation.Syntax.SpanStart);
            foreach (IOperation child in operation.ChildOperations)
            {
                RegisterLocations(child, blockOrdinal, order, locations);
            }
        }
        private static void ReportCaptureConflict(
            CaptureRecord capture,
            List<CaptureRecord> captures,
            Dictionary<SymbolKey, List<SyntaxNode>> references,
            Dictionary<SyntaxNode, BlockLocation> locations,
            List<int>[] successors,
            AnalysisContext analysisContext)
        {
            if (capture.StrictUnknown)
            {
                analysisContext.RecordConcurrentCapture(capture.Operation, "the call is not a recognized concurrent operation and has no source in the compilation.");
                return;
            }

            if (capture.Kind == CaptureKind.ReadLease)
            {
                if (!capture.ViewShareable)
                {
                    analysisContext.RecordConcurrentCapture(capture.Operation, "the read lease view type is not marked [ThreadShareable].");
                }

                return;
            }

            if (!locations.TryGetValue(capture.Call.Syntax, out BlockLocation? callLocation))
            {
                return;
            }

            bool callBlockInCycle = IsBlockInCycle(successors, callLocation.BlockOrdinal);
            if (HasCallerUseAfter(capture, callLocation, callBlockInCycle, references, locations, successors))
            {
                analysisContext.RecordConcurrentCapture(capture.Operation, "the caller uses the resource after the call.");
                return;
            }

            if (capture.ParallelSelf)
            {
                analysisContext.RecordConcurrentCapture(capture.Operation, "the parallel loop body runs concurrently with itself.");
                return;
            }

            if (HasConcurrentCaptureConflict(capture, captures, callLocation, callBlockInCycle, locations, successors, analysisContext))
            {
                analysisContext.RecordConcurrentCapture(capture.Operation, "another concurrent delegate captures the resource.");
                return;
            }

            if (callBlockInCycle)
            {
                analysisContext.RecordConcurrentCapture(capture.Operation, "the call runs more than once in a loop and starts several delegates on the resource.");
            }
        }
        private static void ReportCaptureConflicts(
            List<CaptureRecord> captures,
            Dictionary<SymbolKey, List<SyntaxNode>> references,
            Dictionary<SyntaxNode, BlockLocation> locations,
            List<int>[] successors,
            AnalysisContext analysisContext)
        {
            foreach (CaptureRecord capture in captures)
            {
                ReportCaptureConflict(capture, captures, references, locations, successors, analysisContext);
            }
        }
        private static void ScanConcurrentOperations(
            List<IOperation> operations,
            AnalysisContext analysisContext,
            List<CaptureRecord> captures)
        {
            foreach (IOperation operation in operations)
            {
                if (operation is IInvocationOperation invocation)
                {
                    ProcessConcurrentInvocation(invocation, analysisContext, captures);
                }
                else if (operation is IObjectCreationOperation creation)
                {
                    ProcessConcurrentObjectCreation(creation, analysisContext, captures);
                }
            }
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
        private static bool TryProcessAnonymous(IOperation current, IOperation call, ref int delegateIndex, AnalysisContext analysisContext, List<CaptureRecord> captures)
        {
            if (current is not IAnonymousFunctionOperation anonymous)
            {
                return false;
            }

            if (anonymous.Body != null)
            {
                CollectCapturesFromBody(anonymous.Body, anonymous.Syntax, call, delegateIndex, analysisContext, captures);
                delegateIndex++;
            }

            return true;
        }
        private static bool TryProcessAnonymousFunction(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses)
        {
            if (operation is IFlowAnonymousFunctionOperation flowAnonymousFunction)
            {
                if (collectUses)
                {
                    AnalyzeFlowAnonymousFunction(flowAnonymousFunction, state, analysisContext);
                }

                return true;
            }
            if (operation is IAnonymousFunctionOperation anonymousFunction)
            {
                if (collectUses && anonymousFunction.Body != null)
                {
                    StateBuilder lambdaState = new StateBuilder(state.ToState());
                    ProcessOperation(anonymousFunction.Body, lambdaState, analysisContext, collectUses: true);
                }

                return true;
            }

            return false;
        }
        private static bool TryProcessArrayCreation(IOperation current, IOperation call, ref int delegateIndex, AnalysisContext analysisContext, List<CaptureRecord> captures)
        {
            if (current is not IArrayCreationOperation arrayCreation || arrayCreation.Initializer == null)
            {
                return false;
            }

            foreach (IOperation element in arrayCreation.Initializer.ElementValues)
            {
                ProcessDelegateArgument(element, call, ref delegateIndex, analysisContext, captures);
            }

            return true;
        }
        private static bool TryProcessCollectionExpression(IOperation current, IOperation call, ref int delegateIndex, AnalysisContext analysisContext, List<CaptureRecord> captures)
        {
            if (current is not ICollectionExpressionOperation collectionExpression)
            {
                return false;
            }

            foreach (IOperation element in collectionExpression.Elements)
            {
                ProcessDelegateArgument(element, call, ref delegateIndex, analysisContext, captures);
            }

            return true;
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
        private static bool TryProcessDeclaration(
            IOperation operation,
            StateBuilder state,
            AnalysisContext analysisContext,
            bool collectUses,
            out int result)
        {
            result = -1;
            if (operation is IVariableDeclarationGroupOperation group)
            {
                result = ProcessVariableDeclarationGroup(group, state, analysisContext, collectUses);
                return true;
            }
            if (operation is IVariableDeclarationOperation declaration)
            {
                result = ProcessVariableDeclaration(declaration, state, analysisContext, collectUses);
                return true;
            }
            if (operation is IVariableDeclaratorOperation declarator)
            {
                result = ProcessVariableDeclarator(declarator, state, analysisContext, collectUses);
                return true;
            }

            return false;
        }
        private static bool TryProcessDelegateCreation(IOperation current, IOperation call, ref int delegateIndex, AnalysisContext analysisContext, List<CaptureRecord> captures)
        {
            if (current is not IDelegateCreationOperation delegateCreation)
            {
                return false;
            }

            ProcessDelegateArgument(delegateCreation.Target, call, ref delegateIndex, analysisContext, captures);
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
                state.Transition(targetResource, OwnerStates.Released);
            }
            return true;
        }
        private static bool TryProcessFlowAnonymous(IOperation current, IOperation call, ref int delegateIndex, AnalysisContext analysisContext, List<CaptureRecord> captures)
        {
            if (current is not IFlowAnonymousFunctionOperation flow)
            {
                return false;
            }

            IOperation? body = GetAnonymousBody(flow, analysisContext.Model, out SyntaxNode? bodySyntax);
            if (body != null && bodySyntax != null)
            {
                CollectCapturesFromBody(body, bodySyntax, call, delegateIndex, analysisContext, captures);
                delegateIndex++;
            }

            return true;
        }
        private static void TryProcessLocalReference(IOperation current, IOperation call, ref int delegateIndex, AnalysisContext analysisContext, List<CaptureRecord> captures)
        {
            if (current is not ILocalReferenceOperation localReference)
            {
                return;
            }

            if (analysisContext.Model == null)
            {
                return;
            }

            if (!analysisContext.VisitedDelegateVariables.Add(localReference.Local))
            {
                return;
            }

            foreach (SyntaxReference syntaxReference in localReference.Local.DeclaringSyntaxReferences)
            {
                SyntaxNode syntax = syntaxReference.GetSyntax();
                if (syntax is VariableDeclaratorSyntax declarator && declarator.Initializer != null)
                {
                    IOperation? initializer = analysisContext.Model.GetOperation(declarator.Initializer.Value);
                    if (initializer != null)
                    {
                        ProcessDelegateArgument(initializer, call, ref delegateIndex, analysisContext, captures);
                    }

                    return;
                }
            }
        }
        private static bool TryProcessMethodReference(IOperation current, IOperation call, ref int delegateIndex, AnalysisContext analysisContext, List<CaptureRecord> captures)
        {
            if (current is not IMethodReferenceOperation methodReference)
            {
                return false;
            }

            IOperation? body = GetMethodBodyOperation(methodReference.Method, analysisContext.Model, out SyntaxNode? bodySyntax);
            if (body != null && bodySyntax != null)
            {
                CollectCapturesFromBody(body, bodySyntax, call, delegateIndex, analysisContext, captures);
                delegateIndex++;
            }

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

        private static bool TryResolveConcurrentMethod(
            IOperation call,
            AnalysisContext analysisContext,
            out OwnershipSymbols symbols,
            out bool strictUnknown,
            out bool parallelSelf)
        {
            symbols = analysisContext.Symbols;
            strictUnknown = false;
            parallelSelf = false;
            IMethodSymbol? method = null;
            if (call is IInvocationOperation invocationOperation)
            {
                method = invocationOperation.TargetMethod;
            }
            else if (call is IObjectCreationOperation objectCreationOperation)
            {
                method = objectCreationOperation.Constructor;
            }

            bool recognized = method != null && symbols.ConcurrentOperations.IsRecognizedConcurrent(method);
            bool strict = analysisContext.Strict;
            if (!recognized)
            {
                if (!strict || (method != null && method.DeclaringSyntaxReferences.Length != 0))
                {
                    return false;
                }

                strictUnknown = true;
            }

            parallelSelf = recognized && method != null && symbols.ConcurrentOperations.IsParallelSelfConcurrent(method);
            return true;
        }
        private sealed class AnalysisContext
        {
            private readonly List<ConflictingCapture> _captures = new List<ConflictingCapture>();
            private readonly Dictionary<IOperation, int> _operationResources = new Dictionary<IOperation, int>();
            private readonly HashSet<SyntaxNode> _recordedCaptureSyntax = new HashSet<SyntaxNode>();
            private readonly HashSet<IOperation> _recordedUses = new HashSet<IOperation>();
            private readonly List<OwnershipUse> _uses = new List<OwnershipUse>();
            private readonly HashSet<ISymbol> _visitedDelegateVariables = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            private int _nextResourceId;
            private OwnershipState _aggregate = OwnershipState.Empty;

            internal AnalysisContext(OwnershipSymbols symbols, bool strict)
            {
                Symbols = symbols;
                Strict = strict;
            }

            internal ControlFlowGraph? CurrentGraph { get; set; }

            internal SemanticModel? Model { get; set; }

            internal bool Strict { get; }

            internal OwnershipSymbols Symbols { get; }

            internal HashSet<ISymbol> VisitedDelegateVariables => _visitedDelegateVariables;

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
                    ConcurrentCaptures = ImmutableArray.CreateRange(_captures)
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

            internal void RecordConcurrentCapture(IOperation operation, string reason)
            {
                if (!_recordedCaptureSyntax.Add(operation.Syntax))
                {
                    return;
                }

                _captures.Add(new ConflictingCapture(operation.Syntax.GetLocation(), reason));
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
        private sealed class BlockLocation
        {
            internal BlockLocation(int blockOrdinal, int order, int spanStart)
            {
                BlockOrdinal = blockOrdinal;
                Order = order;
                SpanStart = spanStart;
            }

            internal int BlockOrdinal { get; }

            internal int Order { get; }

            internal int SpanStart { get; }
        }
        private enum CaptureKind
        {
            None,
            Owner,
            ReadLease,
            WriteLease
        }
        private sealed class CaptureRecord
        {
            internal CaptureRecord(SymbolKey key, ISymbol symbol, IOperation operation, IOperation call, int delegateIndex)
            {
                Key = key;
                Symbol = symbol;
                Operation = operation;
                Call = call;
                DelegateIndex = delegateIndex;
            }

            internal IOperation Call { get; }

            internal int DelegateIndex { get; }

            internal SymbolKey Key { get; }

            internal CaptureKind Kind { get; set; }

            internal IOperation Operation { get; }

            internal bool ParallelSelf { get; set; }

            internal bool StrictUnknown { get; set; }

            internal ISymbol Symbol { get; }

            internal bool ViewShareable { get; set; }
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
        private sealed class SymbolKey : IEquatable<SymbolKey>
        {
            internal SymbolKey(ISymbol symbol, ISymbol? instanceSymbol, bool isThis, IOperation? instanceOperation)
            {
                Symbol = symbol;
                InstanceSymbol = instanceSymbol;
                IsThis = isThis;
                InstanceOperation = instanceOperation;
            }

            internal IOperation? InstanceOperation { get; }

            internal ISymbol? InstanceSymbol { get; }

            internal bool IsThis { get; }

            internal ISymbol Symbol { get; }

            public bool Equals(SymbolKey? other)
            {
                if (other == null)
                {
                    return false;
                }

                if (!SymbolEqualityComparer.Default.Equals(Symbol, other.Symbol))
                {
                    return false;
                }

                if (!SymbolEqualityComparer.Default.Equals(InstanceSymbol, other.InstanceSymbol))
                {
                    return false;
                }

                if (IsThis != other.IsThis)
                {
                    return false;
                }

                return ReferenceEquals(InstanceOperation, other.InstanceOperation);
            }

            public override bool Equals(object? obj)
            {
                return Equals(obj as SymbolKey);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = SymbolEqualityComparer.Default.GetHashCode(Symbol);
                    hash = (hash * 397) ^ SymbolEqualityComparer.Default.GetHashCode(InstanceSymbol);
                    hash = (hash * 397) ^ (IsThis ? 1 : 0);
                    int instanceHash = 0;
                    if (InstanceOperation != null)
                    {
                        instanceHash = InstanceOperation.GetHashCode();
                    }

                    hash = (hash * 397) ^ instanceHash;
                    return hash;
                }
            }
        }
        private sealed class SymbolReference
        {
            internal SymbolReference(SymbolKey key, ISymbol symbol, IOperation operation)
            {
                Key = key;
                Symbol = symbol;
                Operation = operation;
            }

            internal SymbolKey Key { get; }

            internal IOperation Operation { get; }

            internal ISymbol Symbol { get; }
        }
}
}
