using System;
using System.Collections.Generic;

namespace MyCPlus.Graph;

/// <summary>
/// A simple undirected, unweighted graph over vertex ids 0 to V - 1. Both
/// representations stay in step: a V by V byte matrix where a set cell means an
/// edge, and one ascending adjacency list per vertex.
///
/// Self-loops and duplicate edges are input errors that are ignored:
/// <see cref="AddEdge"/> returns false and changes nothing. A vertex id outside
/// 0 to V - 1 throws <see cref="ArgumentOutOfRangeException"/>.
///
/// The matrix costs V * V bytes whatever the density, so it sets a practical
/// vertex cap around a few tens of thousands of vertices. The adjacency lists
/// cost 2E entries, which is why the large-graph test drives the traversal core
/// through <see cref="DfsOrder"/> instead of building both representations.
/// Not thread-safe.
/// </summary>
public sealed class Graph
{
    // Matrix cell (u, v) is 1 when the undirected edge is present and 0
    // otherwise. The V * V cells are the complete memory cost of this
    // representation.
    private readonly byte[,] _matrix;

    // One list per vertex, kept in ascending neighbour order, so BFS and DFS
    // visit neighbours in the contract's order without sorting them per
    // traversal.
    private readonly List<List<int>> _adjacency;

    // Number of undirected edges, 2E matrix cells and 2E list entries.
    private int _edgeCount;

    /// <summary>Creates an empty graph with the given number of vertices.</summary>
    public Graph(int vertices)
    {
        if (vertices < 0)
            throw new ArgumentOutOfRangeException(nameof(vertices), vertices, "The vertex count cannot be negative.");

        _matrix = new byte[vertices, vertices];
        _adjacency = new List<List<int>>(vertices);
        for (int vertex = 0; vertex < vertices; vertex++)
            _adjacency.Add(new List<int>());
    }

    /// <summary>Number of vertices, V.</summary>
    public int VertexCount => _adjacency.Count;

    /// <summary>Number of undirected edges, E.</summary>
    public int EdgeCount => _edgeCount;

    /// <summary>
    /// Adds the undirected edge between u and v to both representations.
    /// Returns false and changes nothing when the edge is a self-loop or is
    /// already present.
    /// </summary>
    public bool AddEdge(int u, int v)
    {
        ValidateVertex(u, nameof(u));
        ValidateVertex(v, nameof(v));
        if (u == v || _matrix[u, v] != 0)
            return false;

        _matrix[u, v] = 1;
        _matrix[v, u] = 1;
        InsertSorted(_adjacency[u], v);
        InsertSorted(_adjacency[v], u);
        _edgeCount++;
        return true;
    }

    /// <summary>
    /// Whether the edge between u and v is present, answered by the matrix: one
    /// cell read, O(1), paid for with V * V bytes of memory.
    /// </summary>
    public bool HasEdgeMatrix(int u, int v)
    {
        ValidateVertex(u, nameof(u));
        ValidateVertex(v, nameof(v));
        return _matrix[u, v] != 0;
    }

    /// <summary>
    /// Whether the edge between u and v is present, answered by scanning the
    /// adjacency list of u: O(degree(u)), paid for with 2E list entries.
    /// </summary>
    public bool HasEdgeList(int u, int v)
    {
        ValidateVertex(u, nameof(u));
        ValidateVertex(v, nameof(v));
        foreach (int neighbour in _adjacency[u])
        {
            if (neighbour == v)
                return true;
        }
        return false;
    }

    /// <summary>Number of set cells in the adjacency matrix, 2E for a simple undirected graph.</summary>
    public int MatrixOnes()
    {
        int ones = 0;
        int vertices = VertexCount;
        for (int row = 0; row < vertices; row++)
        {
            for (int column = 0; column < vertices; column++)
                ones += _matrix[row, column];
        }
        return ones;
    }

    /// <summary>Total entries across all adjacency lists, 2E for a simple undirected graph.</summary>
    public int ListEntries()
    {
        int entries = 0;
        foreach (List<int> neighbours in _adjacency)
            entries += neighbours.Count;
        return entries;
    }

    /// <summary>
    /// Breadth-first traversal from the source. Returns the visit order and the
    /// distance to every vertex, with -1 for vertices the source cannot reach.
    /// A vertex is marked when it is enqueued and neighbours are enqueued in
    /// ascending id order, so the order is by increasing distance.
    /// </summary>
    public (int[] Order, int[] Distances) Bfs(int source)
    {
        ValidateVertex(source, nameof(source));

        int[] distances = new int[VertexCount];
        Array.Fill(distances, -1);
        distances[source] = 0;

        var order = new List<int>(VertexCount);
        var queue = new Queue<int>();
        queue.Enqueue(source);
        while (queue.Count > 0)
        {
            int vertex = queue.Dequeue();
            order.Add(vertex);
            foreach (int neighbour in _adjacency[vertex])
            {
                if (distances[neighbour] >= 0)
                    continue;
                distances[neighbour] = distances[vertex] + 1;
                queue.Enqueue(neighbour);
            }
        }
        return (order.ToArray(), distances);
    }

    /// <summary>
    /// Iterative depth-first preorder from the source. The explicit stack
    /// replaces the call stack, so a deep path cannot overflow it. Neighbours
    /// are pushed in reverse ascending order and a vertex is marked when it is
    /// popped, which is what makes the order equal to the recursive preorder.
    /// </summary>
    public int[] Dfs(int source)
    {
        ValidateVertex(source, nameof(source));
        return DfsOrder(_adjacency, source);
    }

    /// <summary>
    /// Number of connected components. An empty graph has zero components and
    /// every isolated vertex is a component of its own.
    /// </summary>
    public int Components()
    {
        int vertices = VertexCount;
        bool[] visited = new bool[vertices];
        var stack = new Stack<int>();
        int components = 0;
        for (int start = 0; start < vertices; start++)
        {
            if (visited[start])
                continue;

            components++;
            visited[start] = true;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int vertex = stack.Pop();
                foreach (int neighbour in _adjacency[vertex])
                {
                    if (visited[neighbour])
                        continue;
                    visited[neighbour] = true;
                    stack.Push(neighbour);
                }
            }
        }
        return components;
    }

    // The iterative preorder shared by Dfs and the tests. It is internal so the
    // 1,000,000-vertex path test can run the real traversal without allocating
    // a matrix of 10^12 bytes; the test assembly sees it through
    // InternalsVisibleTo. The caller owns the semantic promise that the lists
    // are in ascending order.
    internal static int[] DfsOrder(List<List<int>> adjacency, int source)
    {
        bool[] visited = new bool[adjacency.Count];
        var order = new List<int>(adjacency.Count);
        var stack = new Stack<int>();
        stack.Push(source);
        while (stack.Count > 0)
        {
            int vertex = stack.Pop();
            if (visited[vertex])
                continue;

            visited[vertex] = true;
            order.Add(vertex);
            List<int> neighbours = adjacency[vertex];
            for (int index = neighbours.Count - 1; index >= 0; index--)
                stack.Push(neighbours[index]);
        }
        return order.ToArray();
    }

    private static void InsertSorted(List<int> neighbours, int vertex)
    {
        int index = neighbours.BinarySearch(vertex);
        if (index < 0)
            neighbours.Insert(~index, vertex);
    }

    private void ValidateVertex(int vertex, string parameterName)
    {
        if (vertex < 0 || vertex >= VertexCount)
            throw new ArgumentOutOfRangeException(parameterName, vertex, "The vertex id must be between 0 and VertexCount - 1.");
    }
}
