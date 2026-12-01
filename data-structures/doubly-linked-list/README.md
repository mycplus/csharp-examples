# Doubly Linked List in C#

[![doubly-linked-list](https://github.com/mycplus/csharp-examples/actions/workflows/doubly-linked-list.yml/badge.svg)](https://github.com/mycplus/csharp-examples/actions/workflows/doubly-linked-list.yml)

Companion code for [Doubly Linked List in C, C++, Java, Python and C#: Sentinels, Circular Lists and O(1) Removal](https://www.mycplus.com/computer-science/data-structures/doubly-linked-list/) on MYCPLUS.

| Path | What it is |
| --- | --- |
| `src/ListDemo/CircularList.cs` | A circular doubly linked list with a private sentinel node, node handles, forward and reverse walks, rotation and O(1) removal by handle |
| `src/ListDemo/Program.cs` | The article's demo |
| `tests/ListTests/` | Dependency-free tests, plus the expected demo output in `tests/expected/ordered.txt` |

Requires the .NET 10 SDK.

## The sentinel ring

`CircularList<T>` keeps one private sentinel node and a maintained `Count`. The sentinel is not a stored value: when the list is empty its next and prev links point at itself, and otherwise the sentinel's next is the first node, its prev is the last node, and both end nodes point back at the sentinel. Every real node has a previous and a next, so the ring has no null boundary. `AddFirst` and `AddLast` call the same link primitive, and `RemoveFirst` and `RemoveLast` call the same unlink primitive, which is the boundary case count the article compares against a head/tail list.

`Forward()` walks next links and `Reverse()` walks prev links. Both return a new array, so a caller cannot change the list through the returned values.

## Handles and rotation

`Find(value)` returns a `CircularList<T>.Node` handle for the first node that holds the value, or null. `RemoveNode(handle)` unlinks that exact node in O(1) with no search, which is the operation a head/tail list cannot offer once the node is in hand. A handle is live only while its node is linked: a removed node has its links cleared, and a stale handle or a handle from another list is rejected with `false` instead of being dereferenced. `RemoveValue(value)` combines the search and the unlink.

`RotateLeft(k)` cuts the ring after the kth node and splices the two pieces back together, so it costs O(k) pointer moves and no value copies. A k of 0 or a multiple of `Count` changes nothing. `Clear()` unlinks every node and leaves the empty ring, so there is no recursive teardown.

`Front`, `Back`, `RemoveFirst` and `RemoveLast` throw `InvalidOperationException` on an empty list, and `RotateLeft` throws `ArgumentOutOfRangeException` for a negative count. The class is not thread-safe.

## Build and test

```sh
dotnet build DoublyLinkedList.slnx -c Release
dotnet run --project tests/ListTests -c Release --no-build
dotnet run --project src/ListDemo -c Release --no-build
```

## What the build checks

- Builds on Linux, Windows and macOS with nullable reference types on, the `latest-recommended` analyzer set, and warnings as errors.
- Every operation agrees with a `List<T>` model over 100,000 random operations: add and remove at both ends, insert before and after a value, remove by value, find plus remove by node handle, rotation and clear.
- The ring invariants hold after every checked batch: `sentinel.next.prev` and `sentinel.prev.next` are the sentinel, every node's neighbours point back at it, every node belongs to the list, and walks in both directions visit exactly `Count` nodes.
- `RotateLeft(k)` equals k single left rotations and equals k modulo `Count`, a full turn changes nothing, the empty and one-value cases change nothing, and a negative count throws.
- The forward walk and the reverse walk agree, and the reverse walk reads prev links so it checks the pointers the forward walk does not read.
- A node handle removes its node in O(1), a stale handle and a handle from another list are rejected, and removing every node through handles leaves the empty ring.
- The empty list, one-value list and duplicate-value cases are checked directly, including the exception for front, back and both pops on an empty list.
- A 100,000-node list is built, walked in both directions, checked for the ring invariants, has a middle node removed through its handle, and is cleared.
- The demo prints exactly the output shown in the article.

The build does not check timings or memory use; only behaviour and the demo output are checked.
