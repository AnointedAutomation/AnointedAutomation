# AnointedAutomation.GraphTheory

Jesus is King ✝️

Generic directed graph algorithms for .NET: insertion-ordered vertices and edges, breadth-first and depth-first traversal, stable topological sort that returns a cycle when ordering fails, and Dijkstra shortest paths for nonnegative edge weights.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.GraphTheory.svg)](https://www.nuget.org/packages/AnointedAutomation.GraphTheory) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.GraphTheory.svg)](https://www.nuget.org/packages/AnointedAutomation.GraphTheory)

## Installation

```bash
dotnet add package AnointedAutomation.GraphTheory
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Algorithms

## Quick start

```csharp
using System;
using AnointedAutomation.GraphTheory;

DirectedGraph<string> graph = new DirectedGraph<string>(StringComparer.Ordinal);
graph.AddVertex("A");
graph.AddVertex("B");
graph.AddVertex("C");
graph.AddEdge("A", "B", 2.0);
graph.AddEdge("A", "C", 1.0);
graph.AddEdge("B", "C", 1.0);

IReadOnlyList<string> breadth = GraphTraversal.BreadthFirst(graph, "A"); // A, B, C
IReadOnlyList<string> depth = GraphTraversal.DepthFirst(graph, "A");     // A, B, C
TopologicalSortResult<string> sorted = TopologicalSort.Sort(graph);      // A, B, C
ShortestPathResult<string>? path = ShortestPaths.Dijkstra(graph, "A", "C"); // distance 1, path A, C
```

## Public contract

- `DirectedGraph<TVertex>` is a sealed directed graph over any non-null vertex type. You give its constructor an `IEqualityComparer<TVertex>`.
- Vertices are added one at a time with `AddVertex`. `Vertices` returns them in insertion order.
- `AddEdge(from, to, weight)` adds a directed edge. Vertices must already be in the graph. Self-loops are allowed. A duplicate edge between the same two vertices throws. `OutEdges(vertex)` returns the outgoing edges in insertion order.
- Model an undirected graph by adding both directions for every edge.
- All algorithms follow edge insertion order, so results are deterministic.
- `GraphTraversal.BreadthFirst(graph, start)` uses a queue. `GraphTraversal.DepthFirst(graph, start)` is iterative preorder and pushes neighbors in reverse so the first neighbor is visited first. Each reachable vertex is returned once, even with cycles.
- `TopologicalSort.Sort(graph)` calls `AnointedAutomation.Algorithms.Graphs.TopologicalSort.TryStableOrder`. It returns `IsAcyclic` true with every vertex in `Order`, or false with one cycle in `Cycle`. Disconnected vertices are included in insertion order. The sort is stable: the lowest available vertex index comes first.
- `ShortestPaths.Dijkstra(graph, source, target)` uses a lazy-deletion priority queue. It returns `null` when the target is unreachable, and zero weights are allowed. Among equal-length paths the first discovered in insertion order wins. Zero or more weights are required.
- Complexity: `BreadthFirst` and `DepthFirst` are O(V + E). `TopologicalSort.Sort` is O((V + E) log V). `Dijkstra` is O((V + E) log V).

## Failure behavior

Every invalid input throws at once and names the parameter and the bad value:

| Exception | When |
|---|---|
| `ArgumentNullException` | `DirectedGraph` gets a null comparer; a vertex, graph, source or target is null; `AddEdge` gets a null end. |
| `ArgumentException` | `AddVertex` gets a vertex already in the graph; `AddEdge` gets an unknown vertex or a duplicate edge; `OutEdges`, `BreadthFirst`, `DepthFirst` or `Dijkstra` gets a vertex not in the graph; `Dijkstra` finds a negative edge weight. |
| `ArgumentOutOfRangeException` | `AddEdge` or the `Edge` constructor gets a NaN or infinite weight. |

## API overview

Namespace: `AnointedAutomation.GraphTheory`.

| Type | Kind | Purpose |
|---|---|---|
| `DirectedGraph<TVertex>` | sealed class | Vertices in insertion order, directed weighted edges, `AddVertex`, `AddEdge`, `ContainsVertex`, `OutEdges`, `Vertices`. |
| `Edge<TVertex>` | readonly struct | One edge: `From`, `To`, `Weight`. |
| `GraphTraversal` | static class | `BreadthFirst(graph, start)` and `DepthFirst(graph, start)` return the reachable vertices once each. |
| `TopologicalSort` | static class | `Sort(graph)` returns a `TopologicalSortResult<TVertex>`. |
| `TopologicalSortResult<TVertex>` | sealed class | `IsAcyclic`, `Order` and `Cycle`. |
| `ShortestPaths` | static class | `Dijkstra(graph, source, target)` returns a `ShortestPathResult<TVertex>?`, null when unreachable. |
| `ShortestPathResult<TVertex>` | sealed class | `Distance` and `Path` (source first, target last). |

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
