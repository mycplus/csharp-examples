# Priority Queue in C#

[![priority-queue](https://github.com/mycplus/csharp-examples/actions/workflows/priority-queue.yml/badge.svg)](https://github.com/mycplus/csharp-examples/actions/workflows/priority-queue.yml)

Companion code for [Priority Queue and Binary Heap in C, C++, Java, Python and C#](https://www.mycplus.com/computer-science/data-structures/priority-queue/) on MYCPLUS.

| Path | What it is |
| --- | --- |
| `src/HeapDemo/MinHeap.cs` | A minimum binary heap over integer priorities with stable handles, an index map and an O(n) heapify |
| `src/HeapDemo/Program.cs` | The article's priority queue demo |
| `tests/HeapTests/` | Dependency-free tests, plus the expected demo output in `tests/expected/ordered.txt` |

Requires the .NET 10 SDK.

## Handles and change of priority

A smaller priority wins, so the root of the heap is always the element with the highest priority. `Add` returns an `int` handle that stays valid for the life of the element, and `ChangePriority(handle, priority)` moves that element to a new priority without searching the heap. An index map from handle to heap slot is repaired on every swap, then the element sifts up or down from its position. Both directions are covered, and the method returns `false` for a handle that is not valid.

Handles are non-negative and never reused. A handle stops being valid when its element is popped, and `Heapify` invalidates the handles of the elements it replaces, so a stale handle cannot resolve to a later element. Passing one to `ChangePriority` returns `false` and leaves the heap unchanged.

`Heapify(int[] priorities)` replaces the contents of the heap in O(n). It copies the array into the heap slots and repairs the tree bottom-up, starting at the last parent. Building the same heap with repeated `Add` calls costs O(n log n) by comparison.

Equal priorities are allowed, but the order between them is unspecified: the demo and the tests compare priority values, never the identity of an element among equal priorities.

`Peek` and `Pop` throw `InvalidOperationException` on an empty heap. `Count` and `IsEmpty` report the size without removing anything. `Heapify(null)` throws `ArgumentNullException`.

## Build and test

```sh
dotnet build PriorityQueue.slnx -c Release
dotnet run --project tests/HeapTests -c Release --no-build
dotnet run --project src/HeapDemo -c Release --no-build
```

## What the build checks

- Builds on Linux, Windows and macOS with nullable reference types on, the `latest-recommended` analyzer set, and warnings as errors.
- Every operation agrees with a `SortedSet<int>` model over 100,000 random add, pop and change operations with churn. The model uses unique priorities in that test, so it knows exactly which handle each pop invalidated.
- Change of priority works in both directions, including to `int.MinValue` and `int.MaxValue`, and a handle is rejected after its element is popped, when it is negative, or when it was never issued.
- The index map is exercised after thousands of swaps: every live handle still resolves, setting a handle to `int.MinValue` moves that element to the root, and the final drain is the sorted multiset.
- `Heapify` from random arrays equals adding the same priorities one at a time, replaces the previous contents, and invalidates the old handles.
- Duplicates pop in non-decreasing order, and equal priorities are compared by value only.
- Empty `Peek` and `Pop` throw `InvalidOperationException`, `ChangePriority` returns `false` for an invalid handle, and `Heapify(null)` throws `ArgumentNullException`.
- The demo prints exactly the output shown in the article.

The build does not check timings or memory use; only behaviour and the demo output are checked.
