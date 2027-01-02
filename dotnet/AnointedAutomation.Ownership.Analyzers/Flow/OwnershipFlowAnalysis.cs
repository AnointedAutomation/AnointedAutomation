// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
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
        private static void CollectCapturesFromLambda(
            IAnonymousFunctionOperation anonymous,
            IInvocationOperation invocation,
            int delegateIndex,
            bool parallelSelf,
            bool strictUnknown,
            OwnershipSymbols symbols,
            List<CaptureRecord> captures)
        {
            if (anonymous.Body == null)
            {
                return;
            }

            List<SymbolReference> lambdaReferences = new List<SymbolReference>();
            CollectSymbolReferences(anonymous.Body, lambdaReferences);
            foreach (SymbolReference reference in lambdaReferences)
            {
                if (!IsCapturedFromOutside(reference.Symbol, anonymous.Syntax))
                {
                    continue;
                }

                CaptureKind kind = GetCaptureKind(reference.Symbol, symbols, out ITypeSymbol? viewType);
                if (kind == CaptureKind.None)
                {
                    continue;
                }

                bool shareable = kind == CaptureKind.ReadLease && viewType != null && symbols.HasThreadShareable(viewType);
                captures.Add(new CaptureRecord(reference.Symbol, reference.Operation, invocation, delegateIndex)
                {
                    Kind = kind,
                    ParallelSelf = parallelSelf,
                    StrictUnknown = strictUnknown,
                    ViewShareable = shareable
                });
            }
        }
        private static void CollectConflictingCaptures(
            ControlFlowGraph cfg,
            OwnershipSymbols symbols,
            bool strict,
            AnalysisContext analysisContext)
        {
            IOperation root = cfg.OriginalOperation;
            List<SymbolReference> allReferences = new List<SymbolReference>();
            CollectSymbolReferences(root, allReferences);
            Dictionary<ISymbol, List<IOperation>> references = new Dictionary<ISymbol, List<IOperation>>(SymbolEqualityComparer.Default);
            foreach (SymbolReference reference in allReferences)
            {
                if (!references.TryGetValue(reference.Symbol, out List<IOperation>? list))
                {
                    list = new List<IOperation>();
                    references.Add(reference.Symbol, list);
                }

                list.Add(reference.Operation);
            }

            List<CaptureRecord> captures = new List<CaptureRecord>();
            ScanConcurrentInvocations(root, symbols, strict, captures);
            ReportCaptureConflicts(captures, references, analysisContext);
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
        private static void CollectSymbolReferences(IOperation operation, List<SymbolReference> output)
        {
            if (operation is ILocalReferenceOperation localReference)
            {
                output.Add(new SymbolReference(localReference.Local, operation));
            }
            else if (operation is IParameterReferenceOperation parameterReference)
            {
                output.Add(new SymbolReference(parameterReference.Parameter, operation));
            }
            else if (operation is IFieldReferenceOperation fieldReference)
            {
                output.Add(new SymbolReference(fieldReference.Field, operation));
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
            return first.Flags == second.Flags
                && first.Owned == second.Owned
                && first.LiveLeases.SetEquals(second.LiveLeases);
        }
        private static IAnonymousFunctionOperation? FindAnonymousFunction(IOperation operation)
        {
            IOperation? current = operation;
            while (current != null)
            {
                if (current is IAnonymousFunctionOperation anonymous)
                {
                    return anonymous;
                }

                if (current is IDelegateCreationOperation delegateCreation)
                {
                    current = delegateCreation.Target;
                    continue;
                }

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
        private static bool HasOtherDelegateWriteLease(List<CaptureRecord> captures, CaptureRecord capture)
        {
            foreach (CaptureRecord other in captures)
            {
                if (ReferenceEquals(other, capture))
                {
                    continue;
                }

                if (other.Kind != CaptureKind.WriteLease)
                {
                    continue;
                }

                if (other.Invocation.Syntax.SpanStart != capture.Invocation.Syntax.SpanStart)
                {
                    continue;
                }

                if (other.DelegateIndex != capture.DelegateIndex)
                {
                    return true;
                }
            }

            return false;
        }
        private static bool HasUseAfter(Dictionary<ISymbol, List<IOperation>> references, ISymbol symbol, int callEnd)
        {
            if (!references.TryGetValue(symbol, out List<IOperation>? operations))
            {
                return false;
            }

            foreach (IOperation operation in operations)
            {
                if (operation.Syntax.SpanStart >= callEnd)
                {
                    return true;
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
            OwnershipSymbols symbols,
            bool strict,
            List<CaptureRecord> captures)
        {
            IMethodSymbol method = invocation.TargetMethod;
            bool recognized = symbols.ConcurrentOperations.IsRecognizedConcurrent(method);
            bool strictUnknown = false;
            if (!recognized)
            {
                if (!strict || method.DeclaringSyntaxReferences.Length != 0)
                {
                    return;
                }

                strictUnknown = true;
            }

            bool parallelSelf = recognized && symbols.ConcurrentOperations.IsParallelSelfConcurrent(method);
            int delegateIndex = 0;
            foreach (IArgumentOperation argument in invocation.Arguments)
            {
                ProcessDelegateArgument(argument.Value, invocation, ref delegateIndex, parallelSelf, strictUnknown, symbols, captures);
            }
        }
        private static void ProcessDelegateArgument(
            IOperation value,
            IInvocationOperation invocation,
            ref int delegateIndex,
            bool parallelSelf,
            bool strictUnknown,
            OwnershipSymbols symbols,
            List<CaptureRecord> captures)
        {
            IOperation current = value;
            while (current is IConversionOperation conversion)
            {
                current = conversion.Operand;
            }

            while (current is IParenthesizedOperation parenthesized)
            {
                current = parenthesized.Operand;
            }

            if (current is IArrayCreationOperation arrayCreation && arrayCreation.Initializer != null)
            {
                foreach (IOperation element in arrayCreation.Initializer.ElementValues)
                {
                    ProcessDelegateArgument(element, invocation, ref delegateIndex, parallelSelf, strictUnknown, symbols, captures);
                }

                return;
            }

            IAnonymousFunctionOperation? anonymous = FindAnonymousFunction(current);
            if (anonymous == null)
            {
                return;
            }

            CollectCapturesFromLambda(anonymous, invocation, delegateIndex, parallelSelf, strictUnknown, symbols, captures);
            delegateIndex++;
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
        private static void ReportCaptureConflict(
            CaptureRecord capture,
            ISymbol symbol,
            int delegateCount,
            List<CaptureRecord> captures,
            Dictionary<ISymbol, List<IOperation>> references,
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

            bool callerUsesAfter = HasUseAfter(references, symbol, capture.Invocation.Syntax.Span.End);
            bool otherDelegateSameSymbol = delegateCount > 1;
            bool otherDelegateWriteLease = capture.Kind == CaptureKind.WriteLease && HasOtherDelegateWriteLease(captures, capture);
            if (callerUsesAfter)
            {
                analysisContext.RecordConcurrentCapture(capture.Operation, "the caller uses the resource after the call.");
            }
            else if (otherDelegateSameSymbol)
            {
                analysisContext.RecordConcurrentCapture(capture.Operation, "another concurrent delegate captures the resource.");
            }
            else if (capture.ParallelSelf)
            {
                analysisContext.RecordConcurrentCapture(capture.Operation, "the parallel loop body runs concurrently with itself.");
            }
            else if (otherDelegateWriteLease)
            {
                analysisContext.RecordConcurrentCapture(capture.Operation, "another concurrent delegate holds a write lease.");
            }
        }
        private static void ReportCaptureConflicts(
            List<CaptureRecord> captures,
            Dictionary<ISymbol, List<IOperation>> references,
            AnalysisContext analysisContext)
        {
            Dictionary<ISymbol, List<CaptureRecord>> groups = new Dictionary<ISymbol, List<CaptureRecord>>(SymbolEqualityComparer.Default);
            foreach (CaptureRecord capture in captures)
            {
                if (!groups.TryGetValue(capture.Symbol, out List<CaptureRecord>? list))
                {
                    list = new List<CaptureRecord>();
                    groups.Add(capture.Symbol, list);
                }

                list.Add(capture);
            }

            foreach (KeyValuePair<ISymbol, List<CaptureRecord>> group in groups)
            {
                HashSet<(int Start, int Index)> delegates = new HashSet<(int Start, int Index)>();
                foreach (CaptureRecord capture in group.Value)
                {
                    delegates.Add((capture.Invocation.Syntax.SpanStart, capture.DelegateIndex));
                }

                foreach (CaptureRecord capture in group.Value)
                {
                    ReportCaptureConflict(capture, group.Key, delegates.Count, captures, references, analysisContext);
                }
            }
        }
        private static void ScanConcurrentInvocations(
            IOperation operation,
            OwnershipSymbols symbols,
            bool strict,
            List<CaptureRecord> captures)
        {
            if (operation is IInvocationOperation invocation)
            {
                ProcessConcurrentInvocation(invocation, symbols, strict, captures);
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                ScanConcurrentInvocations(child, symbols, strict, captures);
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
        private sealed class AnalysisContext
        {
            private readonly List<ConflictingCapture> _captures = new List<ConflictingCapture>();
            private readonly Dictionary<IOperation, int> _operationResources = new Dictionary<IOperation, int>();
            private readonly HashSet<SyntaxNode> _recordedCaptureSyntax = new HashSet<SyntaxNode>();
            private readonly HashSet<IOperation> _recordedUses = new HashSet<IOperation>();
            private readonly List<OwnershipUse> _uses = new List<OwnershipUse>();
            private int _nextResourceId;
            private OwnershipState _aggregate = OwnershipState.Empty;

            internal AnalysisContext(OwnershipSymbols symbols, bool strict)
            {
                Symbols = symbols;
                Strict = strict;
            }

            internal SemanticModel? Model { get; set; }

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
        private enum CaptureKind
        {
            None,
            Owner,
            ReadLease,
            WriteLease
        }
        private sealed class CaptureRecord
        {
            internal CaptureRecord(ISymbol symbol, IOperation operation, IInvocationOperation invocation, int delegateIndex)
            {
                Symbol = symbol;
                Operation = operation;
                Invocation = invocation;
                DelegateIndex = delegateIndex;
            }

            internal int DelegateIndex { get; }

            internal IInvocationOperation Invocation { get; }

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
        private sealed class SymbolReference
        {
            internal SymbolReference(ISymbol symbol, IOperation operation)
            {
                Symbol = symbol;
                Operation = operation;
            }

            internal IOperation Operation { get; }

            internal ISymbol Symbol { get; }
        }
}
}
