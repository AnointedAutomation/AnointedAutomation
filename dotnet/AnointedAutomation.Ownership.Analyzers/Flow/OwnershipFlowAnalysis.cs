// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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
        private static readonly ImmutableHashSet<OperationKind> ResourceProducingKinds =
            ImmutableHashSet.Create(
                OperationKind.Invocation,
                OperationKind.ObjectCreation,
                OperationKind.PropertyReference,
                OperationKind.FieldReference,
                OperationKind.ArrayElementReference,
                OperationKind.LocalReference,
                OperationKind.ParameterReference,
                OperationKind.Conversion,
                OperationKind.Parenthesized,
                OperationKind.Conditional,
                OperationKind.ConditionalAccess,
                OperationKind.Coalesce,
                OperationKind.Tuple,
                OperationKind.ArrayCreation,
                OperationKind.DelegateCreation,
                OperationKind.FlowCapture,
                OperationKind.FlowCaptureReference,
                OperationKind.SwitchExpression);

        internal static int GetOrCreateResource(IOperation? operation, Step step, OwnershipAnalysisContext context)
        {
            if (operation == null)
            {
                return -1;
            }

            int result = ProcessUnaryResource(operation, step, context);
            if (result != int.MinValue)
            {
                return result;
            }
            result = ProcessReferenceResource(operation, step, context);
            if (result != int.MinValue)
            {
                return result;
            }
            result = ProcessMemberResource(operation, step, context);
            if (result != int.MinValue)
            {
                return result;
            }
            result = ProcessCallResource(operation, step, context);
            if (result != int.MinValue)
            {
                return result;
            }
            result = ProcessCompositeResource(operation, step, context);
            if (result != int.MinValue)
            {
                return result;
            }
            ProcessChildren(operation, step, context);
            return -1;
        }

        internal static void RecordEscape(
            EscapeSiteKind kind,
            IOperation value,
            int resourceId,
            Step step,
            OwnershipAnalysisContext context,
            bool accepted)
        {
            if (resourceId < 0)
            {
                return;
            }
            ResourceFacts? facts = step.State.GetResourceFacts(resourceId);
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

        internal static void RecordStoreEscape(
            IOperation target,
            IOperation value,
            int valueResource,
            Step step,
            OwnershipAnalysisContext context)
        {
            if (valueResource < 0)
            {
                return;
            }
            ResourceFacts? facts = step.State.GetResourceFacts(valueResource);
            bool accepted = IsOwnedFieldTarget(target, context)
                && facts != null
                && facts.Provenance == Provenance.Owner;
            if (!accepted)
            {
                throw new InvalidOperationException($"STORE target={target.Kind} {target.Syntax} facts={facts == null ? "null" : facts.Provenance.ToString()} isOwned={IsOwnedFieldTarget(target, context)}");
            }
            RecordEscape(EscapeSiteKind.FieldStore, value, valueResource, step, context, accepted);
        }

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

            OwnershipAnalysisContext analysisContext = new OwnershipAnalysisContext(symbols, strict, cancellationToken);
            OwnershipState initial = CreateInitialState(method, analysisContext, null);
            AnalyzeGraph(cfg, method, analysisContext, initial);
            return analysisContext.CreateResult();
        }

        private static void AnalyzeAnonymousFunction(
            IAnonymousFunctionOperation anonymousFunction,
            Step step,
            OwnershipAnalysisContext context)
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

        private static void AnalyzeFlowAnonymousFunction(
            IFlowAnonymousFunctionOperation flowAnonymous,
            Step step,
            OwnershipAnalysisContext context)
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

        private static void AnalyzeGraph(
            ControlFlowGraph cfg,
            IMethodSymbol method,
            OwnershipAnalysisContext context,
            OwnershipState initial)
        {
            context.ThrowIfCancellationRequested();
            IMethodSymbol? previousMethod = context.CurrentMethod;
            ControlFlowGraph? previousCfg = context.CurrentCfg;
            context.CurrentMethod = method;
            context.CurrentCfg = cfg;
            try
            {
                List<int>[] successors = OwnershipFlowGraph.BuildSuccessors(cfg);
                OwnershipState?[] entries = ComputeFixedPoint(cfg, context, successors, initial);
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
            OwnershipAnalysisContext context,
            OwnershipState?[] entries,
            OwnershipState?[] exits)
        {
            foreach (IMethodSymbol localFunction in cfg.LocalFunctions)
            {
                context.ThrowIfCancellationRequested();
                OwnershipState? seed = null;
                if (!localFunction.IsStatic)
                {
                    seed = FindCallSiteSeed(cfg, entries, localFunction, context);
                    if (seed == null)
                    {
                        seed = FindSeedState(cfg, entries, exits, localFunction);
                    }
                }
                ControlFlowGraph? localCfg = cfg.GetLocalFunctionControlFlowGraphInScope(localFunction, context.Token);
                AnalyzeNestedFunction(localFunction, seed, localCfg, null, localFunction.IsStatic, context);
            }
        }

        private static void AnalyzeNestedFunction(
            IMethodSymbol nestedMethod,
            OwnershipState? seedState,
            ControlFlowGraph? nestedCfg,
            IOperation? nestedBody,
            bool isStatic,
            OwnershipAnalysisContext context)
        {
            OwnershipState effectiveSeed = OwnershipState.Empty;
            if (seedState != null)
            {
                effectiveSeed = seedState;
            }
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

        private static void BindOutArgument(
            IArgumentOperation argument,
            IParameterSymbol parameter,
            Step step,
            OwnershipAnalysisContext context)
        {
            ISymbol? symbol = OwnershipAssignmentProcessor.TryGetVariableSymbol(argument.Value);
            if (symbol == null)
            {
                return;
            }
            int resourceId;
            if (OwnershipSymbols.IsOwnerType(parameter.Type))
            {
                resourceId = context.GetOrCreateOperationResource(argument);
                step.State.SetResource(resourceId, OwnershipStateJoiner.CreateFacts(Provenance.Owner, true));
            }
            else if (OwnershipSymbols.IsLeaseType(parameter.Type))
            {
                resourceId = context.GetOrCreateOperationResource(argument);
                step.State.SetResource(resourceId, OwnershipStateJoiner.CreateFacts(Provenance.Lease, false));
            }
            else
            {
                resourceId = context.NoneResourceId;
            }
            step.State.SetBinding(symbol, resourceId);
        }

        private static OwnershipState?[] CollectUsesAndEscapes(
            ControlFlowGraph cfg,
            OwnershipAnalysisContext context,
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
                aggregate = OwnershipStateJoiner.Join(aggregate, blockExit, context, -1);
            }
            context.AddAggregate(aggregate);
            return exits;
        }

        private static OwnershipState?[] ComputeFixedPoint(
            ControlFlowGraph cfg,
            OwnershipAnalysisContext context,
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

        private static OwnershipState CreateInitialState(
            IMethodSymbol method,
            OwnershipAnalysisContext context,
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
                    resources[resourceId] = OwnershipStateJoiner.CreateFacts(Provenance.Owner, OwnershipSymbols.HasTransfersOwnership(parameter));
                }
                else if (OwnershipSymbols.IsLeaseType(parameter.Type))
                {
                    resourceId = context.AllocateResourceId();
                    resources[resourceId] = OwnershipStateJoiner.CreateFacts(Provenance.Lease, false);
                }
                else
                {
                    resourceId = context.NoneResourceId;
                }
                bindings[parameter] = resourceId;
            }

            return new OwnershipState
            {
                Bindings = OwnershipStateJoiner.ToImmutableBindings(bindings),
                Resources = OwnershipStateJoiner.ToImmutableResources(resources)
            };
        }

        private static int CreateJoinedSynthetic(
            IOperation operation,
            int firstResource,
            int secondResource,
            ITypeSymbol? resultType,
            StateBuilder state,
            OwnershipAnalysisContext context)
        {
            Provenance provenance = OwnershipStateJoiner.JoinProvenance(
                GetResourceProvenance(firstResource, state),
                GetResourceProvenance(secondResource, state));
            bool isCopy = provenance == Provenance.None || OwnershipSymbols.IsCopyType(resultType);
            return GetOrCreateSyntheticResource(operation, provenance, isCopy, state, context);
        }

        private static int CreateLeaseResource(IOperation operation, StateBuilder state, OwnershipAnalysisContext context)
        {
            int resourceId = context.GetOrCreateOperationResource(operation);
            state.SetResource(resourceId, OwnershipStateJoiner.CreateFacts(Provenance.Lease, false));
            return resourceId;
        }

        private static int CreateOwnedResource(IOperation operation, StateBuilder state, OwnershipAnalysisContext context)
        {
            int resourceId = context.GetOrCreateOperationResource(operation);
            state.SetResource(resourceId, OwnershipStateJoiner.CreateFacts(Provenance.Owner, true));
            return resourceId;
        }

        private static void EnqueueSuccessors(
            List<int> successors,
            OwnershipState blockExit,
            OwnershipState?[] entries,
            bool[] inQueue,
            Queue<int> queue,
            OwnershipAnalysisContext context)
        {
            foreach (int successor in successors)
            {
                OwnershipState? existing = entries[successor];
                OwnershipState joined = existing == null
                    ? blockExit
                    : OwnershipStateJoiner.Join(existing, blockExit, context, successor);
                if (existing != null && OwnershipStateJoiner.StateEquals(existing, joined))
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

        private static OwnershipState? FindCallSiteSeed(
            ControlFlowGraph cfg,
            OwnershipState?[] entries,
            IMethodSymbol localFunction,
            OwnershipAnalysisContext context)
        {
            List<OwnershipState> states = FindCallSiteStates(cfg, entries, localFunction, context);
            if (states.Count == 0)
            {
                return null;
            }
            OwnershipState joined = states[0];
            for (int index = 1; index < states.Count; index++)
            {
                joined = OwnershipStateJoiner.Join(joined, states[index], context, -1);
            }
            return joined;
        }

        private static OwnershipState FindCallSiteState(
            BasicBlock block,
            IOperation containing,
            OwnershipState entry,
            OwnershipAnalysisContext context)
        {
            StateBuilder builder = new StateBuilder(entry);
            Step step = new Step(builder, recordEscapes: false, collectUses: false);
            foreach (IOperation blockOperation in block.Operations)
            {
                ProcessOperation(blockOperation, step, context);
                if (ReferenceEquals(blockOperation, containing))
                {
                    break;
                }
            }
            return builder.ToState();
        }

        private static List<OwnershipState> FindCallSiteStates(
            ControlFlowGraph cfg,
            OwnershipState?[] entries,
            IMethodSymbol localFunction,
            OwnershipAnalysisContext context)
        {
            List<OwnershipState> states = new List<OwnershipState>();
            foreach (int ordinal in Enumerable.Range(0, cfg.Blocks.Length))
            {
                OwnershipState? entry = entries[ordinal];
                if (entry == null)
                {
                    continue;
                }
                IOperation? containing = FindContainingCall(cfg.Blocks[ordinal].Operations, localFunction);
                if (containing == null)
                {
                    continue;
                }
                states.Add(FindCallSiteState(cfg.Blocks[ordinal], containing, entry, context));
            }
            return states;
        }

        private static IOperation? FindContainingCall(IEnumerable<IOperation> operations, IMethodSymbol localFunction)
        {
            foreach (IOperation operation in operations)
            {
                if (IsCallToLocalFunction(operation, localFunction))
                {
                    return operation;
                }
                IOperation? nested = FindContainingCall(operation.ChildOperations, localFunction);
                if (nested != null)
                {
                    return operation;
                }
            }
            return null;
        }

        private static OwnershipState FindFirstState(OwnershipState?[] entries)
        {
            OwnershipState? first = entries.FirstOrDefault(state => state != null);
            if (first != null)
            {
                return first;
            }
            return OwnershipState.Empty;
        }

        private static OwnershipState FindSeedState(
            ControlFlowGraph cfg,
            OwnershipState?[] entries,
            OwnershipState?[] exits,
            IMethodSymbol localFunction)
        {
            int position = OwnershipMethodBody.GetDeclarationPosition(localFunction);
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

        private static int GetOperationEndBefore(BasicBlock block, int position)
        {
            int[] ends = block.Operations
                .Select(operation => operation.Syntax)
                .Where(syntax => syntax != null)
                .Select(syntax => syntax.Span.End)
                .Where(end => end <= position)
                .ToArray();
            if (ends.Length == 0)
            {
                return -1;
            }
            return ends.Max();
        }

        private static int GetOrCreateLeaseMemberResource(
            IOperation member,
            int instanceResource,
            ITypeSymbol? memberType,
            StateBuilder state,
            OwnershipAnalysisContext context)
        {
            (IOperation, int) key = (member, instanceResource);
            int existing;
            if (context.TryGetLeaseValueResource(key, out existing))
            {
                ResourceFacts leaseFacts = OwnershipStateJoiner.CreateFacts(Provenance.Lease, false);
                leaseFacts.IsCopy = OwnershipSymbols.IsCopyType(memberType);
                state.SetResource(existing, leaseFacts);
                return existing;
            }
            int resourceId = context.AllocateResourceId();
            ResourceFacts facts = OwnershipStateJoiner.CreateFacts(Provenance.Lease, false);
            facts.IsCopy = OwnershipSymbols.IsCopyType(memberType);
            state.SetResource(resourceId, facts);
            context.AddLeaseValueResource(key, resourceId);
            return resourceId;
        }

        private static int GetOrCreateSyntheticResource(
            IOperation operation,
            Provenance provenance,
            bool isCopy,
            StateBuilder state,
            OwnershipAnalysisContext context)
        {
            int existing;
            if (context.TryGetSyntheticResource(operation, out existing))
            {
                state.SetResource(existing, OwnershipStateJoiner.CreateSyntheticFacts(provenance, isCopy));
                return existing;
            }
            int resourceId = context.AllocateResourceId();
            state.SetResource(resourceId, OwnershipStateJoiner.CreateSyntheticFacts(provenance, isCopy));
            context.AddSyntheticResource(operation, resourceId);
            return resourceId;
        }

        private static int GetResourceIdOfExpression(IOperation? expression, Step step, OwnershipAnalysisContext context)
        {
            if (expression == null)
            {
                return -1;
            }
            ISymbol? symbol = OwnershipAssignmentProcessor.TryGetVariableSymbol(expression);
            if (symbol != null)
            {
                RecordNestedCaptureIfNeeded(expression, symbol, step, context);
                return step.State.GetBinding(symbol);
            }
            return GetOrCreateResource(expression, step, context);
        }

        private static Provenance GetResourceProvenance(int resourceId, StateBuilder state)
        {
            ResourceFacts? facts = state.GetResourceFacts(resourceId);
            if (facts == null)
            {
                return Provenance.None;
            }
            return facts.Provenance;
        }

        private static bool IsAssignmentKind(OperationKind kind)
        {
            return kind == OperationKind.SimpleAssignment
                || kind == OperationKind.CompoundAssignment
                || kind == OperationKind.CoalesceAssignment
                || kind == OperationKind.DeconstructionAssignment;
        }

        private static bool IsCallToLocalFunction(IOperation operation, IMethodSymbol localFunction)
        {
            IInvocationOperation? invocation = operation as IInvocationOperation;
            return invocation != null && SymbolEqualityComparer.Default.Equals(invocation.TargetMethod, localFunction);
        }

        private static bool IsCapturedOuterSymbol(ISymbol symbol, OwnershipAnalysisContext context)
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

        private static bool IsCompoundOperationKind(OperationKind kind)
        {
            return kind == OperationKind.Tuple
                || kind == OperationKind.ArrayCreation
                || kind == OperationKind.Conditional
                || kind == OperationKind.Coalesce
                || kind == OperationKind.PropertyReference
                || kind == OperationKind.FieldReference
                || kind == OperationKind.ArrayElementReference
                || kind == OperationKind.Conversion
                || kind == OperationKind.Parenthesized;
        }

        private static bool IsMetadataMethod(IMethodSymbol? method)
        {
            if (method == null)
            {
                return false;
            }
            return method.DeclaringSyntaxReferences.IsEmpty;
        }

        private static bool IsOuterResource(
            int resourceId,
            StateBuilder state,
            OwnershipAnalysisContext context)
        {
            HashSet<ISymbol>? outer = context.OuterSymbols;
            if (outer == null)
            {
                return false;
            }
            return outer.Any(symbol => state.GetBinding(symbol) == resourceId);
        }

        private static bool IsOwnedFieldTarget(IOperation target, OwnershipAnalysisContext context)
        {
            IFlowCaptureReferenceOperation? captureReference = target as IFlowCaptureReferenceOperation;
            if (captureReference != null)
            {
                if (!context.TryGetFlowCaptureOperation(context.CurrentCfg, captureReference.Id, out IOperation? captured))
                {
                    return false;
                }
                if (captured != null)
                {
                    throw new InvalidOperationException($"CAPTURED {captured.Kind} {captured.Syntax}");
                }
                return IsOwnedFieldTarget(captured!, context);
            }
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

        private static bool IsVariableDeclarationKind(OperationKind kind)
        {
            return kind == OperationKind.VariableDeclarator
                || kind == OperationKind.VariableDeclaration
                || kind == OperationKind.VariableDeclarationGroup;
        }

        private static void ProcessArgument(
            IArgumentOperation argument,
            IMethodSymbol? method,
            Step step,
            OwnershipAnalysisContext context)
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
            if (OwnershipSymbols.HasTransfersOwnership(parameter))
            {
                ProcessTransfersArgument(valueResource, step);
                return;
            }

            if (parameter.RefKind == RefKind.Ref)
            {
                RecordEscape(EscapeSiteKind.OutParameter, argument.Value, valueResource, step, context, false);
                return;
            }

            if (step.RecordEscapes && context.Strict && IsMetadataMethod(method))
            {
                ProcessMetadataArgument(argument, parameter, valueResource, step, context);
            }
        }

        private static void ProcessArguments(
            ImmutableArray<IArgumentOperation> arguments,
            IMethodSymbol? method,
            Step step,
            OwnershipAnalysisContext context)
        {
            foreach (IArgumentOperation argument in arguments)
            {
                ProcessArgument(argument, method, step, context);
            }
        }

        private static int ProcessArrayCreation(
            IArrayCreationOperation arrayCreation,
            Step step,
            OwnershipAnalysisContext context)
        {
            Provenance provenance = Provenance.None;
            bool allCopies = true;
            IArrayInitializerOperation? initializer = arrayCreation.Initializer;
            if (initializer != null)
            {
                foreach (IOperation element in initializer.ElementValues)
                {
                    int elementResource = GetOrCreateResource(element, step, context);
                    provenance = OwnershipStateJoiner.JoinProvenance(provenance, GetResourceProvenance(elementResource, step.State));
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
            OwnershipAnalysisContext context)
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

        private static OwnershipState ProcessBlock(
            BasicBlock block,
            OwnershipState entry,
            OwnershipAnalysisContext context,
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

        private static int ProcessCallResource(IOperation operation, Step step, OwnershipAnalysisContext context)
        {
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
            return int.MinValue;
        }

        private static void ProcessChildren(IOperation operation, Step step, OwnershipAnalysisContext context)
        {
            foreach (IOperation child in operation.ChildOperations)
            {
                ProcessOperation(child, step, context);
            }
        }

        private static int ProcessCoalesce(ICoalesceOperation coalesce, Step step, OwnershipAnalysisContext context)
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

        private static int ProcessCompositeResource(IOperation operation, Step step, OwnershipAnalysisContext context)
        {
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
            ISwitchExpressionOperation? switchExpression = operation as ISwitchExpressionOperation;
            if (switchExpression != null)
            {
                return ProcessSwitchExpression(switchExpression, step, context);
            }
            return int.MinValue;
        }

        private static int ProcessConditional(IConditionalOperation conditional, Step step, OwnershipAnalysisContext context)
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
            OwnershipAnalysisContext context)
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

        private static void ProcessDisposeInvocation(IInvocationOperation invocation, Step step, OwnershipAnalysisContext context)
        {
            int targetResource = GetResourceIdOfExpression(invocation.Instance, step, context);
            if (targetResource >= 0)
            {
                step.State.Transition(targetResource, OwnerStates.Released);
            }
        }

        private static int ProcessFieldReference(IFieldReferenceOperation fieldReference, Step step, OwnershipAnalysisContext context)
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

        private static int ProcessFlowCapture(IFlowCaptureOperation flowCapture, Step step, OwnershipAnalysisContext context)
        {
            int resource = GetOrCreateResource(flowCapture.Value, step, context);
            ResourceFacts? facts = step.State.GetResourceFacts(resource);
            if (facts != null)
            {
                context.SetFlowCapture(context.CurrentCfg, flowCapture.Id, resource, facts, flowCapture.Value);
            }
            return resource;
        }

        private static int ProcessFlowCaptureReference(
            IFlowCaptureReferenceOperation flowCaptureReference,
            Step step,
            OwnershipAnalysisContext context)
        {
            int resourceId;
            ResourceFacts? facts;
            if (!context.TryGetFlowCapture(context.CurrentCfg, flowCaptureReference.Id, out resourceId, out facts))
            {
                return -1;
            }
            if (facts != null)
            {
                step.State.SetResource(resourceId, facts);
            }
            return resourceId;
        }

        private static void ProcessInstanceAndArguments(
            IInvocationOperation invocation,
            IMethodSymbol method,
            Step step,
            OwnershipAnalysisContext context)
        {
            if (invocation.Instance != null)
            {
                GetOrCreateResource(invocation.Instance, step, context);
            }
            ProcessArguments(invocation.Arguments, method, step, context);
        }

        private static int ProcessInvocation(IInvocationOperation invocation, Step step, OwnershipAnalysisContext context)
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

        private static int ProcessMemberResource(IOperation operation, Step step, OwnershipAnalysisContext context)
        {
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
            return int.MinValue;
        }

        private static void ProcessMetadataArgument(
            IArgumentOperation argument,
            IParameterSymbol parameter,
            int valueResource,
            Step step,
            OwnershipAnalysisContext context)
        {
            ResourceFacts? facts = step.State.GetResourceFacts(valueResource);
            if (facts != null
                && facts.Provenance == Provenance.Lease
                && parameter.ScopedKind != ScopedKind.None)
            {
                return;
            }
            RecordEscape(EscapeSiteKind.MetadataCall, argument.Value, valueResource, step, context, false);
        }

        private static int ProcessMoveInvocation(IInvocationOperation invocation, Step step, OwnershipAnalysisContext context)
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
            ResourceFacts? original = step.State.GetResourceFacts(targetResource);
            bool owned = original != null && original.Owned;
            step.State.Transition(targetResource, OwnerStates.Moved);
            int successor = context.GetOrCreateOperationResource(invocation);
            step.State.SetResource(successor, OwnershipStateJoiner.CreateFacts(Provenance.Owner, owned));
            return successor;
        }

        private static int ProcessObjectCreation(
            IObjectCreationOperation creation,
            Step step,
            OwnershipAnalysisContext context)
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

        private static void ProcessOperation(IOperation operation, Step step, OwnershipAnalysisContext context)
        {
            IFlowAnonymousFunctionOperation? flowAnonymous = operation as IFlowAnonymousFunctionOperation;
            if (flowAnonymous != null)
            {
                AnalyzeFlowAnonymousFunction(flowAnonymous, step, context);
                return;
            }

            if (IsVariableDeclarationKind(operation.Kind))
            {
                OwnershipAssignmentProcessor.ProcessVariableDeclaration(operation, step, context);
                return;
            }

            if (IsAssignmentKind(operation.Kind))
            {
                OwnershipAssignmentProcessor.ProcessAssignmentOperation(operation, step, context);
                return;
            }

            if (operation.Kind == OperationKind.Return)
            {
                ProcessReturnOperation((IReturnOperation)operation, step, context);
                return;
            }

            if (operation.Kind == OperationKind.YieldReturn)
            {
                foreach (IOperation child in operation.ChildOperations)
                {
                    int resource = GetOrCreateResource(child, step, context);
                    ProcessReturnValue(child, resource, step, context);
                }
                return;
            }

            if (operation.Kind == OperationKind.LocalFunction)
            {
                return;
            }

            if (operation.Kind == OperationKind.AnonymousFunction)
            {
                AnalyzeAnonymousFunction((IAnonymousFunctionOperation)operation, step, context);
                return;
            }

            if (operation.Kind == OperationKind.ExpressionStatement)
            {
                IExpressionStatementOperation statement = (IExpressionStatementOperation)operation;
                ProcessOperation(statement.Operation, step, context);
                return;
            }

            ProcessRemainingOperation(operation, step, context);
        }

        private static void ProcessOperationBasedBody(
            IOperation body,
            IMethodSymbol method,
            OwnershipAnalysisContext context,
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

        private static int ProcessOwnerInvocation(
            IInvocationOperation invocation,
            IMethodSymbol method,
            Step step,
            OwnershipAnalysisContext context)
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

        private static int ProcessPropertyReference(
            IPropertyReferenceOperation propertyReference,
            Step step,
            OwnershipAnalysisContext context)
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

        private static int ProcessReferenceResource(IOperation operation, Step step, OwnershipAnalysisContext context)
        {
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
            IArrayElementReferenceOperation? arrayElement = operation as IArrayElementReferenceOperation;
            if (arrayElement != null)
            {
                return ProcessArrayElementReference(arrayElement, step, context);
            }
            IFlowCaptureOperation? flowCapture = operation as IFlowCaptureOperation;
            if (flowCapture != null)
            {
                return ProcessFlowCapture(flowCapture, step, context);
            }
            IFlowCaptureReferenceOperation? flowCaptureReference = operation as IFlowCaptureReferenceOperation;
            if (flowCaptureReference != null)
            {
                return ProcessFlowCaptureReference(flowCaptureReference, step, context);
            }
            IDelegateCreationOperation? delegateCreation = operation as IDelegateCreationOperation;
            if (delegateCreation != null)
            {
                ProcessOperation(delegateCreation.Target, step, context);
                return -1;
            }
            return int.MinValue;
        }

        private static void ProcessRemainingOperation(IOperation operation, Step step, OwnershipAnalysisContext context)
        {
            if (ResourceProducingKinds.Contains(operation.Kind))
            {
                GetOrCreateResource(operation, step, context);
                return;
            }
            ProcessChildren(operation, step, context);
        }

        private static void ProcessReturnOperation(IReturnOperation returnOperation, Step step, OwnershipAnalysisContext context)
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
            OwnershipAnalysisContext context)
        {
            if (!step.RecordEscapes)
            {
                return;
            }
            if (OwnershipSymbols.IsLeaseType(value.Type) && value is IInvocationOperation)
            {
                return;
            }
            if (context.IsNested && ReturnsOuterLeaseOrOwner(value, step, context))
            {
                return;
            }
            ResourceFacts? facts = step.State.GetResourceFacts(valueResource);
            IMethodSymbol? method = context.CurrentMethod;
            bool accepted = method != null
                && OwnershipSymbols.HasReturnsOwnership(method)
                && facts != null
                && facts.Provenance == Provenance.Owner;
            RecordEscape(EscapeSiteKind.Return, value, valueResource, step, context, accepted);
        }

        private static int ProcessSwitchExpression(
            ISwitchExpressionOperation switchExpression,
            Step step,
            OwnershipAnalysisContext context)
        {
            Provenance provenance = Provenance.None;
            foreach (ISwitchExpressionArmOperation arm in switchExpression.Arms)
            {
                if (arm.Guard != null)
                {
                    GetOrCreateResource(arm.Guard, step, context);
                }
                int armResource = GetOrCreateResource(arm.Value, step, context);
                provenance = OwnershipStateJoiner.JoinProvenance(provenance, GetResourceProvenance(armResource, step.State));
            }
            bool isCopy = provenance == Provenance.None || OwnershipSymbols.IsCopyType(switchExpression.Type);
            return GetOrCreateSyntheticResource(switchExpression, provenance, isCopy, step.State, context);
        }

        private static int ProcessSymbolReference(
            IOperation operation,
            ISymbol symbol,
            Step step,
            OwnershipAnalysisContext context)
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

        private static void ProcessTransfersArgument(int valueResource, Step step)
        {
            ResourceFacts? facts = step.State.GetResourceFacts(valueResource);
            if (facts != null && facts.Provenance == Provenance.Owner && valueResource >= 0)
            {
                step.State.Transition(valueResource, OwnerStates.Moved);
            }
        }

        private static int ProcessTuple(ITupleOperation tuple, Step step, OwnershipAnalysisContext context)
        {
            Provenance provenance = Provenance.None;
            foreach (IOperation element in tuple.Elements)
            {
                int elementResource = GetOrCreateResource(element, step, context);
                provenance = OwnershipStateJoiner.JoinProvenance(provenance, GetResourceProvenance(elementResource, step.State));
            }
            bool isCopy = provenance == Provenance.None || OwnershipSymbols.IsCopyType(tuple.Type);
            return GetOrCreateSyntheticResource(tuple, provenance, isCopy, step.State, context);
        }

        private static int ProcessUnaryResource(IOperation operation, Step step, OwnershipAnalysisContext context)
        {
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
            IArgumentOperation? argument = operation as IArgumentOperation;
            if (argument != null)
            {
                return GetOrCreateResource(argument.Value, step, context);
            }
            return int.MinValue;
        }

        private static void RecordNestedCaptureIfNeeded(
            IOperation operation,
            ISymbol symbol,
            Step step,
            OwnershipAnalysisContext context)
        {
            if (!step.RecordEscapes || !IsCapturedOuterSymbol(symbol, context))
            {
                return;
            }
            int resourceId = step.State.GetBinding(symbol);
            ResourceFacts? facts = step.State.GetResourceFacts(resourceId);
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

        private static void RecordUseIfMoved(
            IOperation operation,
            int resourceId,
            StateBuilder state,
            OwnershipAnalysisContext context)
        {
            ResourceFacts? facts = state.GetResourceFacts(resourceId);
            if (facts == null || !facts.Flags.HasFlag(OwnerStates.Moved))
            {
                return;
            }
            bool uncertain = facts.Flags != OwnerStates.Moved;
            context.AddUse(operation, operation.Syntax.GetLocation(), uncertain);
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

        private static bool ReturnsOuterArrayCreationResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            IArrayCreationOperation arrayCreation = (IArrayCreationOperation)operation;
            return arrayCreation.Initializer != null
                && arrayCreation.Initializer.ElementValues.Any(element => ReturnsOuterResource(element, step, context));
        }

        private static bool ReturnsOuterArrayElementResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            IArrayElementReferenceOperation arrayElement = (IArrayElementReferenceOperation)operation;
            IOperation? arrayReference = arrayElement.ArrayReference;
            return arrayReference != null && ReturnsOuterResource(arrayReference, step, context);
        }

        private static bool ReturnsOuterCoalesceResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            ICoalesceOperation coalesce = (ICoalesceOperation)operation;
            if (coalesce.Value == null || coalesce.WhenNull == null)
            {
                return false;
            }
            return ReturnsOuterResource(coalesce.Value, step, context)
                || ReturnsOuterResource(coalesce.WhenNull, step, context);
        }

        private static bool ReturnsOuterCompoundResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            switch (operation.Kind)
            {
                case OperationKind.Tuple:
                    return ReturnsOuterTupleResource(operation, step, context);
                case OperationKind.ArrayCreation:
                    return ReturnsOuterArrayCreationResource(operation, step, context);
                case OperationKind.Conditional:
                    return ReturnsOuterConditionalResource(operation, step, context);
                case OperationKind.Coalesce:
                    return ReturnsOuterCoalesceResource(operation, step, context);
                case OperationKind.PropertyReference:
                case OperationKind.FieldReference:
                    return ReturnsOuterMemberResource(operation, step, context);
                case OperationKind.ArrayElementReference:
                    return ReturnsOuterArrayElementResource(operation, step, context);
                case OperationKind.Conversion:
                case OperationKind.Parenthesized:
                    return ReturnsOuterUnaryResource(operation, step, context);
            }
            return false;
        }

        private static bool ReturnsOuterConditionalResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            IConditionalOperation conditional = (IConditionalOperation)operation;
            if (conditional.WhenTrue == null || conditional.WhenFalse == null)
            {
                return false;
            }
            return ReturnsOuterResource(conditional.WhenTrue, step, context)
                || ReturnsOuterResource(conditional.WhenFalse, step, context);
        }

        private static bool ReturnsOuterFlowCaptureResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            int resourceId = GetOrCreateResource(operation, step, context);
            if (!IsOuterResource(resourceId, step.State, context))
            {
                return false;
            }
            ResourceFacts? facts = step.State.GetResourceFacts(resourceId);
            return facts != null
                && (facts.Provenance == Provenance.Owner || facts.Provenance == Provenance.Lease)
                && !facts.IsCopy;
        }

        private static bool ReturnsOuterLeaseOrOwner(
            IOperation value,
            Step step,
            OwnershipAnalysisContext context)
        {
            if (!context.IsNested)
            {
                return false;
            }
            return ReturnsOuterResource(value, step, context);
        }

        private static bool ReturnsOuterLocalOrParameterResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            ISymbol symbol = operation is ILocalReferenceOperation local
                ? local.Local
                : ((IParameterReferenceOperation)operation).Parameter;
            if (!IsCapturedOuterSymbol(symbol, context))
            {
                return false;
            }
            int boundResource = step.State.GetBinding(symbol);
            ResourceFacts? boundFacts = step.State.GetResourceFacts(boundResource);
            return boundFacts != null
                && (boundFacts.Provenance == Provenance.Owner || boundFacts.Provenance == Provenance.Lease)
                && !boundFacts.IsCopy;
        }

        private static bool ReturnsOuterMemberResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            IMemberReferenceOperation member = (IMemberReferenceOperation)operation;
            return member.Instance != null && ReturnsOuterResource(member.Instance, step, context);
        }

        private static bool ReturnsOuterReferenceResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            switch (operation.Kind)
            {
                case OperationKind.FlowCapture:
                case OperationKind.FlowCaptureReference:
                    return ReturnsOuterFlowCaptureResource(operation, step, context);
                case OperationKind.LocalReference:
                case OperationKind.ParameterReference:
                    return ReturnsOuterLocalOrParameterResource(operation, step, context);
                default:
                    return false;
            }
        }

        private static bool ReturnsOuterResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            if (IsCompoundOperationKind(operation.Kind))
            {
                return ReturnsOuterCompoundResource(operation, step, context);
            }
            return ReturnsOuterReferenceResource(operation, step, context);
        }

        private static bool ReturnsOuterTupleResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            return ((ITupleOperation)operation).Elements.Any(element => ReturnsOuterResource(element, step, context));
        }

        private static bool ReturnsOuterUnaryResource(
            IOperation operation,
            Step step,
            OwnershipAnalysisContext context)
        {
            IConversionOperation? conversion = operation as IConversionOperation;
            if (conversion != null)
            {
                return ReturnsOuterResource(conversion.Operand, step, context);
            }
            IParenthesizedOperation? parenthesized = operation as IParenthesizedOperation;
            if (parenthesized != null)
            {
                return ReturnsOuterResource(parenthesized.Operand, step, context);
            }
            return false;
        }

        private static EscapeValueKind ToEscapeValueKind(Provenance provenance)
        {
            return provenance == Provenance.Owner ? EscapeValueKind.Owner : EscapeValueKind.Lease;
        }
    }
}
