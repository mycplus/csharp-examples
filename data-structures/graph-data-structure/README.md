# Graph Data Structure in C#

[![graph-data-structure](https://github.com/mycplus/csharp-examples/actions/workflows/graph-data-structure.yml/badge.svg)](https://github.com/mycplus/csharp-examples/actions/workflows/graph-data-structure.yml)

Companion code for [Graph Data Structure: Adjacency Matrix and Adjacency List, BFS and DFS in C, C++, Java, Python and C#](https://www.mycplus.com/computer-science/data-structures/graph-data-structure/) on MYCPLUS.

| Path | What it is |
| --- | --- |
| `src/GraphDemo/Graph.cs` | A simple undirected graph with a `byte[,]` adjacency matrix, sorted adjacency lists, BFS with distances, iterative DFS and connected components |
| `src/GraphDemo/Program.cs` | The article's graph demo |
| `tests/GraphTests/` | Dependency-free tests, plus the expected demo output in `tests/expected/ordered.txt` |

Requires the .NET 10 SDK.

## Two representations behind one graph

`Graph(vertices)` creates an empty graph with vertex ids `0` to `V - 1` and both representations ready. The adjacency matrix is a `byte[V, V]`, where a set cell means an edge: a membership query is one array read, and the memory cost is `V * V` bytes whether the graph is sparse or dense. The adjacency lists are one sorted `List<int>` per vertex: a membership query scans one list, and the memory cost is `2E` entries for a simple undirected graph.

`AddEdge(u, v)` writes both representations, so `HasEdgeMatrix` and `HasEdgeList` cannot disagree. It returns `true` when the edge was added and `false` when the input was a self-loop or a duplicate, which are documented as input errors and are ignored. The lists stay in ascending neighbour order, so BFS and DFS visit neighbours in that order without sorting at traversal time.

The matrix sets the practical vertex cap. At 1,000,000 vertices the matrix alone would need 10^12 bytes, so the large-graph test builds the adjacency list directly and runs the production iterative DFS core over it. That is the representation trade-off the article measures: the matrix is the fast lookup, the lists are the memory that scales with the edges.

## BFS, DFS and components

`Bfs(source)` returns the visit order and a distance array, with `-1` for vertices the source cannot reach. A vertex is marked when it is enqueued and its distance is the parent distance plus one, so the order is by increasing distance and, within one distance, by the order the vertices were discovered.

`Dfs(source)` returns the preorder of a depth-first traversal whose explicit stack replaces the call stack. Neighbours are pushed in reverse ascending order and a vertex is marked when it is popped, which makes the order equal to the recursive preorder. The recursive reference DFS appears only in the tests, on graphs small enough for the call stack.

`Components()` counts connected components with one traversal per component. An empty graph has zero components and every isolated vertex is a component of its own.

A vertex id outside `0` to `V - 1` throws `ArgumentOutOfRangeException` from `AddEdge`, `HasEdgeMatrix`, `HasEdgeList`, `Bfs` and `Dfs`. The class is not thread-safe.

Weighted shortest paths are not implemented here. Dijkstra belongs to the Shortest Path article.

## Build and test

```sh
dotnet build Graph.slnx -c Release
dotnet run --project tests/GraphTests -c Release --no-build
dotnet run --project src/GraphDemo -c Release --no-build
```

## What the build checks

- Builds on Linux, Windows and macOS with nullable reference types on, the `latest-recommended` analyzer set, and warnings as errors.
- Every add and query agrees with a sorted adjacency model over 100,000 random operations, including self-loops and duplicates, and both membership methods agree with the model and with each other.
- BFS order and distances agree with a level-by-level reference BFS, and DFS preorder agrees with a recursive reference DFS, on 200 random graphs and on a 200-vertex path.
- Connected components agree with a union-find model on every random graph, and the empty, disconnected, single-vertex and isolated-vertex cases are checked directly.
- The adjacency matrix has `2E` set cells and the adjacency lists have `2E` entries after every checked batch of operations.
- The iterative DFS visits a 1,000,000-vertex path from the start and from the middle without recursion.
- The demo prints exactly the output shown in the article.

The build does not check timings or memory use; only behaviour and the demo output are checked.
