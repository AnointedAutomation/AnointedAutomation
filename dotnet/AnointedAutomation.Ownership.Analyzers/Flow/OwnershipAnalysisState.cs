// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    internal readonly struct Step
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

    internal sealed class PhiInfo
    {
        internal PhiInfo(int resourceId, ResourceFacts facts)
        {
            ResourceId = resourceId;
            Facts = facts;
        }

        internal ResourceFacts Facts { get; set; }

        internal int ResourceId { get; }
    }

    internal sealed class OwnershipAnalysisContext
    {
        private readonly List<EscapeSite> _escapes = new List<EscapeSite>();
        private readonly Dictionary<(ControlFlowGraph, CaptureId), CaptureInfo> _flowCaptures =
            new Dictionary<(ControlFlowGraph, CaptureId), CaptureInfo>();
        private readonly Dictionary<(IOperation, int), int> _leaseValueResources = new Dictionary<(IOperation, int), int>();
        private readonly Dictionary<IOperation, int> _operationResources = new Dictionary<IOperation, int>();
        private readonly Dictionary<ISymbol, Dictionary<int, PhiInfo>> _phiResources =
            new Dictionary<ISymbol, Dictionary<int, PhiInfo>>(SymbolEqualityComparer.Default);
        private readonly HashSet<(IOperation, EscapeSiteKind, EscapeValueKind)> _recordedEscapes =
            new HashSet<(IOperation, EscapeSiteKind, EscapeValueKind)>();
        private readonly HashSet<IOperation> _recordedUses = new HashSet<IOperation>();
        private readonly Dictionary<IOperation, int> _syntheticResources = new Dictionary<IOperation, int>();
        private readonly List<OwnershipUse> _uses = new List<OwnershipUse>();
        private int _nextResourceId;
        private OwnershipState _aggregate = OwnershipState.Empty;

        internal OwnershipAnalysisContext(OwnershipSymbols symbols, bool strict, CancellationToken token)
        {
            Symbols = symbols;
            Strict = strict;
            Token = token;
            NoneResourceId = AllocateResourceId();
            NoneFacts = OwnershipStateJoiner.CreateFacts(Provenance.None, false);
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
            _aggregate = OwnershipStateJoiner.Join(_aggregate, state, this, -1);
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

        internal void AddUse(IOperation operation, Location location, bool uncertain)
        {
            if (!_recordedUses.Add(operation))
            {
                return;
            }
            _uses.Add(new OwnershipUse(location, uncertain));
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
                phi.Facts = OwnershipStateJoiner.JoinFacts(phi.Facts, facts);
                return phi.ResourceId;
            }
            int resourceId = AllocateResourceId();
            blocks.Add(joinBlockOrdinal, new PhiInfo(resourceId, facts));
            return resourceId;
        }

        internal ResourceFacts GetPhiFacts(ISymbol symbol, int joinBlockOrdinal)
        {
            Dictionary<int, PhiInfo>? blocks;
            PhiInfo? phi;
            if (_phiResources.TryGetValue(symbol, out blocks) && blocks.TryGetValue(joinBlockOrdinal, out phi))
            {
                return phi.Facts;
            }
            return OwnershipStateJoiner.CreateFacts(Provenance.None, false);
        }

        internal void SetFlowCapture(
            ControlFlowGraph? cfg,
            CaptureId captureId,
            int resourceId,
            ResourceFacts facts,
            IOperation? capturedOperation)
        {
            if (cfg == null)
            {
                return;
            }
            _flowCaptures[(cfg, captureId)] = new CaptureInfo(resourceId, facts, capturedOperation);
        }

        internal void ThrowIfCancellationRequested()
        {
            Token.ThrowIfCancellationRequested();
        }

        internal bool TryGetFlowCapture(
            ControlFlowGraph? cfg,
            CaptureId captureId,
            out int resourceId,
            out ResourceFacts? facts)
        {
            resourceId = -1;
            facts = null;
            if (cfg == null)
            {
                return false;
            }
            CaptureInfo? capture;
            if (!_flowCaptures.TryGetValue((cfg, captureId), out capture))
            {
                return false;
            }
            resourceId = capture.ResourceId;
            facts = capture.Facts;
            return true;
        }

        internal bool TryGetFlowCaptureOperation(
            ControlFlowGraph? cfg,
            CaptureId captureId,
            out IOperation? capturedOperation)
        {
            capturedOperation = null;
            if (cfg == null)
            {
                return false;
            }
            CaptureInfo? capture;
            if (!_flowCaptures.TryGetValue((cfg, captureId), out capture))
            {
                return false;
            }
            capturedOperation = capture.CapturedOperation;
            return true;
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

    internal sealed class CaptureInfo
    {
        internal CaptureInfo(int resourceId, ResourceFacts facts, IOperation? capturedOperation)
        {
            ResourceId = resourceId;
            Facts = facts;
            CapturedOperation = capturedOperation;
        }

        internal IOperation? CapturedOperation { get; }

        internal ResourceFacts Facts { get; }

        internal int ResourceId { get; }
    }

    internal sealed class StateBuilder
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

        internal ResourceFacts? GetResourceFacts(int resourceId)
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
            ResourceFacts? facts = GetResourceFacts(resourceId);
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
