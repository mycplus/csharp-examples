# Hash Table in C#

[![hash-table](https://github.com/mycplus/csharp-examples/actions/workflows/hash-table.yml/badge.svg)](https://github.com/mycplus/csharp-examples/actions/workflows/hash-table.yml)

Companion code for [Hash Table in C, C++, Java, Python and C#: Chaining, Open Addressing and Load Factor](https://www.mycplus.com/computer-science/data-structures/hash-table/) on MYCPLUS.

| Path | What it is |
| --- | --- |
| `src/ChainDemo/ChainMap.cs` | A generic hash map with separate chaining: one singly linked list per bucket |
| `src/ChainDemo/Program.cs` | The article's chaining demo |
| `src/OpenDemo/OpenMap.cs` | A generic hash map with open addressing, linear probing and tombstones |
| `src/OpenDemo/Program.cs` | The article's open addressing demo |
| `tests/MapTests/` | Dependency-free differential tests, and the two expected demo outputs in `tests/expected/` |

Requires the .NET 10 SDK.

## Build and test

```sh
dotnet build HashTable.slnx -c Release
dotnet run --project tests/MapTests -c Release --no-build
dotnet run --project src/ChainDemo -c Release --no-build
dotnet run --project src/OpenDemo -c Release --no-build
```

## What the build checks

- Builds on Linux, Windows and macOS with nullable reference types on, the `latest-recommended` analyzer set, and warnings as errors.
- `ChainMap` and `OpenMap` agree with `System.Collections.Generic.Dictionary<TKey,TValue>` over 100,000 random operations each, with churn, duplicate updates, removals of absent keys, `int.MinValue` and `int.MaxValue`.
- Both maps start at 8 slots, double before a new key pushes the live count above the 3/4 load factor, and never grow on an update to an existing key.
- `OpenMap` marks a removed slot as a tombstone: lookups probe past it, inserts reuse the first one on the probe chain, and a rehash drops every tombstone.
- Empty maps report size 0, capacity 8 and a miss from `TryGet`, `Remove` and `ContainsKey`.
- Null keys and null values throw `ArgumentNullException`.
- The two demos print exactly the output shown in the article.

The build does not check timings or memory use; only behaviour and the demo output are checked.
