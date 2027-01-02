// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using Microsoft.CodeAnalysis.FlowAnalysis;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Builds the successor edges of an ownership control-flow graph, including try, catch and finally edges.
    /// </summary>
    internal static class OwnershipFlowGraph
    {

    internal static void AddBranchEdges(BasicBlock source, ControlFlowBranch? branch, ControlFlowGraph cfg, HashSet<int>[] successors)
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
            List<int> exits = GetFinallyExitBlocks(branch.FinallyRegions[i], cfg);
            foreach (int exit in exits)
            {
                AddEdge(successors, exit, branch.FinallyRegions[i + 1].FirstBlockOrdinal);
            }
        }

        if (branch.Destination != null)
        {
            int destination = branch.Destination.Ordinal;
            List<int> lastExits = GetFinallyExitBlocks(branch.FinallyRegions[branch.FinallyRegions.Length - 1], cfg);
            foreach (int exit in lastExits)
            {
                AddEdge(successors, exit, destination);
            }
        }
    }


    internal static void AddCatchRegionEdges(ControlFlowRegion region, HashSet<int>[] successors)
    {
        if (region.Kind == ControlFlowRegionKind.TryAndCatch)
        {
            AddCatchEdgesForTryAndCatch(region, successors);
        }

        foreach (ControlFlowRegion nested in region.NestedRegions)
        {
            AddCatchRegionEdges(nested, successors);
        }
    }


    internal static void AddEdge(HashSet<int>[] successors, int from, int to)
    {
        if (from < 0 || to < 0 || from >= successors.Length || to >= successors.Length)
        {
            return;
        }
        successors[from].Add(to);
    }


    internal static void AddTryRegionEdges(ControlFlowRegion region, HashSet<int>[] successors)
    {
        if (region.Kind == ControlFlowRegionKind.TryAndFinally)
        {
            ControlFlowRegion? tryRegion = null;
            ControlFlowRegion? finallyRegion = null;
            foreach (ControlFlowRegion child in region.NestedRegions)
            {
                if (child.Kind == ControlFlowRegionKind.Try)
                {
                    tryRegion = child;
                }
                else if (child.Kind == ControlFlowRegionKind.Finally)
                {
                    finallyRegion = child;
                }
            }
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


    internal static List<int>[] BuildSuccessors(ControlFlowGraph cfg)
    {
        int blockCount = cfg.Blocks.Length;
        HashSet<int>[] successorSets = new HashSet<int>[blockCount];
        for (int i = 0; i < blockCount; i++)
        {
            successorSets[i] = new HashSet<int>();
        }

        foreach (BasicBlock block in cfg.Blocks)
        {
            AddBranchEdges(block, block.FallThroughSuccessor, cfg, successorSets);
            if (block.ConditionalSuccessor != null)
            {
                AddBranchEdges(block, block.ConditionalSuccessor, cfg, successorSets);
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


    internal static void CollectNestedRegions(ControlFlowRegion region, ControlFlowRegionKind kind, List<ControlFlowRegion> found)
    {
        foreach (ControlFlowRegion nested in region.NestedRegions)
        {
            if (nested.Kind == kind)
            {
                found.Add(nested);
            }
        }
    }


    internal static ControlFlowRegion? FindNestedRegion(ControlFlowRegion region, ControlFlowRegionKind kind)
    {
        foreach (ControlFlowRegion nested in region.NestedRegions)
        {
            if (nested.Kind == kind)
            {
                return nested;
            }
        }
        return null;
    }


    internal static List<int> GetFinallyExitBlocks(ControlFlowRegion region, ControlFlowGraph cfg)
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


    internal static bool IsStructuredExit(ControlFlowBranch? branch)
    {
        if (branch == null)
        {
            return false;
        }
        return branch.Semantics == ControlFlowBranchSemantics.StructuredExceptionHandling;
    }

    internal static void PropagateTryEntryStates(
        ControlFlowGraph cfg,
        OwnershipState?[] entries,
        OwnershipAnalysisContext context)
    {
        PropagateTryEntryStates(cfg.Root, entries, context);
    }

    private static void AddCatchEdgesForTryAndCatch(ControlFlowRegion region, HashSet<int>[] successors)
    {
        ControlFlowRegion? tryRegion = FindDirectChild(region, ControlFlowRegionKind.Try);
        if (tryRegion == null)
        {
            return;
        }
        foreach (ControlFlowRegion child in region.NestedRegions)
        {
            if (child.Kind != ControlFlowRegionKind.Catch
                && child.Kind != ControlFlowRegionKind.FilterAndHandler)
            {
                continue;
            }
            for (int ordinal = tryRegion.FirstBlockOrdinal; ordinal <= tryRegion.LastBlockOrdinal; ordinal++)
            {
                AddEdge(successors, ordinal, child.FirstBlockOrdinal);
            }
        }
    }

    private static ControlFlowRegion? FindDirectChild(ControlFlowRegion region, ControlFlowRegionKind kind)
    {
        foreach (ControlFlowRegion child in region.NestedRegions)
        {
            if (child.Kind == kind)
            {
                return child;
            }
        }
        return null;
    }

    private static void PropagateOneTryRegion(ControlFlowRegion region, OwnershipState?[] entries, OwnershipAnalysisContext context)
    {
        ControlFlowRegion? tryRegion = FindDirectChild(region, ControlFlowRegionKind.Try);
        if (tryRegion == null)
        {
            return;
        }
        if (tryRegion.FirstBlockOrdinal < 0 || tryRegion.FirstBlockOrdinal >= entries.Length)
        {
            return;
        }
        OwnershipState? tryEntry = entries[tryRegion.FirstBlockOrdinal];
        if (tryEntry == null)
        {
            return;
        }
        foreach (ControlFlowRegion child in region.NestedRegions)
        {
            PropagateToCatch(entries, tryEntry, child, context);
        }
    }

    private static void PropagateToCatch(
        OwnershipState?[] entries,
        OwnershipState tryEntry,
        ControlFlowRegion child,
        OwnershipAnalysisContext context)
    {
        if (child.Kind != ControlFlowRegionKind.Catch
            && child.Kind != ControlFlowRegionKind.FilterAndHandler)
        {
            return;
        }
        int catchFirst = child.FirstBlockOrdinal;
        if (catchFirst < 0 || catchFirst >= entries.Length)
        {
            return;
        }
        if (entries[catchFirst] == null)
        {
            entries[catchFirst] = tryEntry;
            return;
        }
        entries[catchFirst] = OwnershipStateJoiner.Join(entries[catchFirst]!, tryEntry, context, catchFirst);
    }

    private static void PropagateOneTryFinallyRegion(ControlFlowRegion region, OwnershipState?[] entries, OwnershipAnalysisContext context)
    {
        if (region.Kind == ControlFlowRegionKind.TryAndCatch)
        {
            PropagateOneTryRegion(region, entries, context);
        }
        if (region.Kind == ControlFlowRegionKind.TryAndFinally)
        {
            PropagateOneTryFinallyRegion(region, entries, context);
        }

        foreach (ControlFlowRegion nested in region.NestedRegions)
        {
            PropagateTryEntryStates(nested, entries, context);
        }
    }

    private static void PropagateTryEntryStates(ControlFlowRegion region, OwnershipState?[] entries, OwnershipAnalysisContext context)
    {
        if (region.Kind == ControlFlowRegionKind.TryAndCatch)
        {
            PropagateOneTryRegion(region, entries, context);
        }
        if (region.Kind == ControlFlowRegionKind.TryAndFinally)
        {
            PropagateOneTryFinallyRegion(region, entries, context);
        }

        foreach (ControlFlowRegion nested in region.NestedRegions)
        {
            PropagateTryEntryStates(nested, entries, context);
        }
    }
    {
        ControlFlowRegion? tryRegion = FindDirectChild(region, ControlFlowRegionKind.Try);
        ControlFlowRegion? finallyRegion = FindDirectChild(region, ControlFlowRegionKind.Finally);
        if (tryRegion == null || finallyRegion == null)
        {
            return;
        }
        if (tryRegion.FirstBlockOrdinal < 0 || tryRegion.FirstBlockOrdinal >= entries.Length)
        {
            return;
        }
        OwnershipState? tryEntry = entries[tryRegion.FirstBlockOrdinal];
        if (tryEntry == null)
        {
            return;
        }
        int finallyFirst = finallyRegion.FirstBlockOrdinal;
        if (finallyFirst < 0 || finallyFirst >= entries.Length)
        {
            return;
        }
        if (entries[finallyFirst] == null)
        {
            entries[finallyFirst] = tryEntry;
            return;
        }
        entries[finallyFirst] = OwnershipStateJoiner.Join(entries[finallyFirst]!, tryEntry, context, finallyFirst);
    }
    }
}
