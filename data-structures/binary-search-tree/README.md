# Binary Search Tree in C#

[![binary-search-tree](https://github.com/mycplus/csharp-examples/actions/workflows/binary-search-tree.yml/badge.svg)](https://github.com/mycplus/csharp-examples/actions/workflows/binary-search-tree.yml)

Companion code for [Binary Search Tree in C, C++, Java, Python and C#: Ordered Operations and the Three Delete Cases](https://www.mycplus.com/computer-science/data-structures/binary-search-tree/) on MYCPLUS.

| Path | What it is |
| --- | --- |
| `src/BstDemo/BinarySearchTree.cs` | A generic binary search tree with unique keys and subtree sizes: ordered lookups, rank and select, and in-order iteration |
| `src/BstDemo/Program.cs` | The article's ordered operations demo |
| `tests/BstTests/` | Dependency-free tests, plus the expected demo output in `tests/expected/ordered.txt` |

Requires the .NET 10 SDK.

## Absence, rank and successors

Optional results use the Try pattern: `TryMin`, `TryMax`, `TrySuccessor`, `TryPredecessor`, `TryFloor`, `TryCeiling` and `TrySelect` return `false` and leave the `out` value at its default. The tree stores real keys only, so no sentinel value can be confused with a stored key, and `null` keys are rejected with `ArgumentNullException`.

`select(k)` is rank-indexed and 0-based: it returns the key with exactly `k` stored keys smaller than it. `select(0)` is the minimum, `select(size - 1)` is the maximum, `rank(select(k))` equals `k`, and a `k` outside `0` to `size - 1` is absent. `successor` and `predecessor` are defined for absent keys as well: the smallest stored key greater than the given key, and the largest stored key smaller than it, like `upper_bound` and `lower_bound`.

## Build and test

```sh
dotnet build BinarySearchTree.slnx -c Release
dotnet run --project tests/BstTests -c Release --no-build
dotnet run --project src/BstDemo -c Release --no-build
```

## What the build checks

- Builds on Linux, Windows and macOS with nullable reference types on, the `latest-recommended` analyzer set, and warnings as errors.
- Every operation agrees with `System.Collections.Generic.SortedSet<int>` for membership and the ordered lookups, and with a `List<int>` kept sorted for rank and select, over 100,000 random operations with churn, duplicate inserts, removals of absent keys, `int.MinValue` and `int.MaxValue`.
- A duplicate insert returns `false` and changes neither the size nor the height.
- Leaf, one-child and two-child removals: the two-child case replaces the node's key with its in-order successor's key and keeps every subtree size consistent.
- Rank and select are cross-checked against the sorted model after every 1,000 operations: `select(0)` is the minimum, `select(size - 1)` is the maximum, `select(size)` is absent, and `rank(select(k))` equals `k`.
- Height is counted in edges: `-1` for an empty tree, `0` for a single node, `3` for the demo tree, and `1,999` after inserting 2,000 keys in ascending order.
- Empty tree lookups return `false`, rank returns 0, and in-order iteration is empty.
- The demo prints exactly the output shown in the article.

The build does not check timings or memory use; only behaviour and the demo output are checked.
