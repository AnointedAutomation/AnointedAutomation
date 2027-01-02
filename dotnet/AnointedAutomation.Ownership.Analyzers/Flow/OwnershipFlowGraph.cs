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
            CollectNestedRegions(nested, kind, found);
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
            ControlFlowRegion? deeper = FindNestedRegion(nested, kind);
            if (deeper != null)
            {
                return deeper;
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
    }
}
