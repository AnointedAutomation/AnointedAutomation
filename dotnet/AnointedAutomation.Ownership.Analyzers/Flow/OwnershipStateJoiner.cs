// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Joins ownership states and resources and builds the shared resource facts.
    /// </summary>
    internal static class OwnershipStateJoiner
    {

    internal static void AddResource(Dictionary<int, ResourceFacts> resources, int resourceId, ResourceFacts facts)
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


    internal static ResourceFacts CreateFacts(Provenance provenance, bool owned)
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


    internal static ResourceFacts CreateSyntheticFacts(Provenance provenance, bool isCopy)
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


    internal static bool FactsEqual(ResourceFacts first, ResourceFacts second)
    {
        return first.Flags == second.Flags
            && first.Owned == second.Owned
            && first.IsCopy == second.IsCopy
            && first.Provenance == second.Provenance
            && first.LiveLeases.SetEquals(second.LiveLeases);
    }


    internal static ResourceFacts GetFacts(OwnershipState state, int resourceId)
    {
        ResourceFacts? facts;
        if (state.Resources.TryGetValue(resourceId, out facts))
        {
            return facts;
        }
        return CreateFacts(Provenance.None, false);
    }


    /// <summary>
    /// Joins two states. A local that refers to different resources on the two paths gets a phi
    /// resource for this join block built only from the facts of the resources it refers to on each side.
    /// </summary>
    internal static OwnershipState Join(
        OwnershipState existing,
        OwnershipState incoming,
        OwnershipAnalysisContext context,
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


    internal static void JoinBinding(
        ISymbol symbol,
        OwnershipState existing,
        OwnershipState incoming,
        OwnershipAnalysisContext context,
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


    internal static ResourceFacts JoinFacts(ResourceFacts first, ResourceFacts second)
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


    internal static bool JoinIsCopy(ResourceFacts first, ResourceFacts second)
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


    internal static Provenance JoinProvenance(Provenance first, Provenance second)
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


    internal static bool StateEquals(OwnershipState first, OwnershipState second)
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


    internal static ImmutableDictionary<ISymbol, int> ToImmutableBindings(Dictionary<ISymbol, int> bindings)
    {
        ImmutableDictionary<ISymbol, int>.Builder builder =
            ImmutableDictionary.CreateBuilder<ISymbol, int>(SymbolEqualityComparer.Default);
        foreach (KeyValuePair<ISymbol, int> pair in bindings)
        {
            builder.Add(pair.Key, pair.Value);
        }
        return builder.ToImmutable();
    }


    internal static ImmutableDictionary<int, ResourceFacts> ToImmutableResources(Dictionary<int, ResourceFacts> resources)
    {
        ImmutableDictionary<int, ResourceFacts>.Builder builder =
            ImmutableDictionary.CreateBuilder<int, ResourceFacts>();
        foreach (KeyValuePair<int, ResourceFacts> pair in resources)
        {
            builder.Add(pair.Key, pair.Value);
        }
        return builder.ToImmutable();
    }
    }
}
