# Queue in C#

[![queue](https://github.com/mycplus/csharp-examples/actions/workflows/queue.yml/badge.svg)](https://github.com/mycplus/csharp-examples/actions/workflows/queue.yml)

Companion code for [Queue Implementation in C, C++, Java, Python and C#](https://www.mycplus.com/computer-science/data-structures/queue-implementation/) on MYCPLUS.

| Path | What it is |
| --- | --- |
| `src/QueueDemo/ArrayQueue.cs` | A generic growable queue over a circular array with doubling growth |
| `src/QueueDemo/RingQueue.cs` | A generic fixed-capacity circular queue whose `Push` returns `false` when full |
| `src/QueueDemo/Program.cs` | The article's growable array queue and ring queue demo |
| `src/LinkedDemo/LinkedQueue.cs` | A generic queue built on a singly linked list with head and tail pointers |
| `src/LinkedDemo/Program.cs` | The article's linked queue demo |
| `src/DequeDemo/Program.cs` | The article's deque demo, on `LinkedList<int>` with a monotonic sliding window maximum |
| `tests/QueueTests/` | Dependency-free tests, plus the three expected demo outputs in `tests/expected/` |

Requires the .NET 10 SDK.

## Build and test

```sh
dotnet build Queue.slnx -c Release
dotnet run --project tests/QueueTests -c Release --no-build
dotnet run --project src/QueueDemo -c Release --no-build
dotnet run --project src/LinkedDemo -c Release --no-build
dotnet run --project src/DequeDemo -c Release --no-build
```

## What the build checks

- Builds on Linux, Windows and macOS with nullable reference types on, the `latest-recommended` analyzer set, and warnings as errors. CA1711 (the `Queue` name suffix) is suppressed so the class names match the article.
- `ArrayQueue` and `LinkedQueue` agree with `System.Collections.Generic.Queue<int>` over 100,000 random operations, including `int.MinValue` and `int.MaxValue`.
- `RingQueue` accepts exactly `capacity` items, refuses the next push, and keeps FIFO order over 100,000 pushes and pops at capacity 8.
- Array queue growth after the tail has wrapped keeps FIFO order.
- `Pop()` and `Peek()` on an empty queue throw `InvalidOperationException`; `TryPop` and `TryPeek` return `false`.
- A 1,000,000-element queue drains in FIFO order.
- .NET 10 has no `Deque<T>` in the BCL, so `DequeDemo` uses `LinkedList<T>` with `AddFirst` and `AddLast`.
- The three demos print exactly the output shown in the article.

The build does not check timings or memory use, and the tests assert no allocator-dependent figure; only behaviour and the demo output are checked.
