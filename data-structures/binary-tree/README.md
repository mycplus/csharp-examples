# Binary Search Tree in C#

[![binary-tree](https://github.com/mycplus/csharp-examples/actions/workflows/binary-tree.yml/badge.svg)](https://github.com/mycplus/csharp-examples/actions/workflows/binary-tree.yml)

Companion code for [Binary Trees in C, C++, Java, Python and C#](https://www.mycplus.com/computer-science/data-structures/binary-trees/) on MYCPLUS.

| Project | What it is |
| --- | --- |
| `src/BstDemo` | `BinarySearchTree<T>`, a generic binary search tree with unique keys whose insert, search, remove and traversals do not recurse, and the article's demo |
| `src/RecursiveHeight` | A recursive height on a chain of N nodes; at a million levels the stack overflow ends the process |
| `tests/BstTests` | Dependency-free tests; `tests/expected/BstDemo.txt` is the demo's expected output |

## Build and test

```sh
dotnet build BinaryTree.slnx -c Release
dotnet run --project tests/BstTests -c Release --no-build
dotnet run --project src/BstDemo -c Release --no-build
```

## What the build checks

- Builds with .NET 10 on Linux, Windows and macOS, with analyzer and code-style warnings as errors.
- The demo tree's four traversal orders, height and count, and every removal case.
- An empty tree, an ordinal `string` tree, and a `null` key rejected with `ArgumentNullException`.
- 200,000 random inserts, removes and searches agree with `SortedSet<int>`, including `int.MinValue` and `int.MaxValue`.
- A 20,000-node chain (sorted insertion) is walked in every order on a thread with a 256 KiB stack, where a recursive walk would end the process.
- The demo prints exactly the output shown in the article.
- `RecursiveHeight` succeeds at 1,000 levels and, at 1,000,000, ends the process with a stack overflow, which .NET does not let a program catch.
