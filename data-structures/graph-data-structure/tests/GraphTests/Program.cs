using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MyCPlus.Graph.Tests;

// Dependency-free tests: dotnet run --project tests/GraphTests
public static class Program
{
    private static int s_failures;
    private static int s_checks;
    private static ulong s_state = 88172645463325252UL;

    private static void Check(bool ok, string what)
    {
        s_checks++;
        if (!ok)
        {
            Console.Error.WriteLine($"CHECK failed: {what}");
            s_failures++;
        }
    }

    private static ulong NextRand()
    {
        s_state ^= s_state << 13;
        s_state ^= s_state >> 7;
        s_state ^= s_state << 17;
        return s_state;
    }

    private static int NextVertex(int vertices) => (int)(NextRand() % (ulong)vertices);

    private static void CheckThrowsArgumentOutOfRange(string what, Action action)
    {
        try
        {
            action();
            Check(false, $"{what} throws ArgumentOutOfRangeException");
        }
        catch (ArgumentOutOfRangeException)
        {
            Check(true, $"{what} throws ArgumentOutOfRangeException");
        }
    }

    // The reference model: the contract's sorted adjacency lists, plus a
    // union-find over the accepted edges so components are counted by a second
    // data structure rather than by the graph under test.
    private sealed class Model
    {
        private readonly UnionFind _unionFind;

        public Model(int vertices)
        {
            Adjacency = new List<List<int>>(vertices);
            for (int vertex = 0; vertex < vertices; vertex++)
                Adjacency.Add(new List<int>());
            _unionFind = new UnionFind(vertices);
        }

        public List<List<int>> Adjacency { get; }

        public int EdgeCount { get; private set; }

        public int Components => _unionFind.Components;

        public bool HasEdge(int u, int v)
        {
            if (u == v)
                return false;
            return Adjacency[u].BinarySearch(v) >= 0;
        }

        public bool AddEdge(int u, int v)
        {
            if (u == v)
                return false;
            int forward = Adjacency[u].BinarySearch(v);
            if (forward >= 0)
                return false;

            Adjacency[u].Insert(~forward, v);
            int backward = Adjacency[v].BinarySearch(u);
            Adjacency[v].Insert(~backward, u);
            EdgeCount++;
            _unionFind.Union(u, v);
            return true;
        }
    }

    private sealed class UnionFind
    {
        private readonly int[] _parent;
        private readonly int[] _rank;

        public UnionFind(int count)
        {
            _parent = new int[count];
            _rank = new int[count];
            for (int vertex = 0; vertex < count; vertex++)
                _parent[vertex] = vertex;
            Components = count;
        }

        public int Components { get; private set; }

        public bool Union(int u, int v)
        {
            int rootU = Find(u);
            int rootV = Find(v);
            if (rootU == rootV)
                return false;
            if (_rank[rootU] < _rank[rootV])
                (rootU, rootV) = (rootV, rootU);
            _parent[rootV] = rootU;
            if (_rank[rootU] == _rank[rootV])
                _rank[rootU]++;
            Components--;
            return true;
        }

        private int Find(int vertex)
        {
            while (_parent[vertex] != vertex)
            {
                _parent[vertex] = _parent[_parent[vertex]];
                vertex = _parent[vertex];
            }
            return vertex;
        }
    }

    // Level-by-level BFS over the sorted model. It has a different shape from
    // the queue loop in Graph, so the two implementations cross-check.
    private static (int[] Order, int[] Distances) ReferenceBfs(List<List<int>> adjacency, int source)
    {
        int[] distances = new int[adjacency.Count];
        Array.Fill(distances, -1);
        distances[source] = 0;

        var order = new List<int>(adjacency.Count);
        var frontier = new List<int> { source };
        while (frontier.Count > 0)
        {
            var next = new List<int>();
            foreach (int vertex in frontier)
            {
                order.Add(vertex);
                foreach (int neighbour in adjacency[vertex])
                {
                    if (distances[neighbour] >= 0)
                        continue;
                    distances[neighbour] = distances[vertex] + 1;
                    next.Add(neighbour);
                }
            }
            frontier = next;
        }
        return (order.ToArray(), distances);
    }

    // The recursive preorder the iterative Dfs has to match. It is only used on
    // the small graphs; the million-vertex path runs the iterative core.
    private static int[] ReferenceDfs(List<List<int>> adjacency, int source)
    {
        var order = new List<int>(adjacency.Count);
        bool[] visited = new bool[adjacency.Count];
        Visit(source);
        return order.ToArray();

        void Visit(int vertex)
        {
            visited[vertex] = true;
            order.Add(vertex);
            foreach (int neighbour in adjacency[vertex])
            {
                if (!visited[neighbour])
                    Visit(neighbour);
            }
        }
    }

    private static List<List<int>> BuildPathAdjacency(int vertices)
    {
        var adjacency = new List<List<int>>(vertices);
        for (int vertex = 0; vertex < vertices; vertex++)
            adjacency.Add(new List<int>(2));
        for (int vertex = 1; vertex < vertices; vertex++)
        {
            adjacency[vertex - 1].Add(vertex);
            adjacency[vertex].Add(vertex - 1);
        }
        return adjacency;
    }

    private static Graph BuildDemoGraph()
    {
        var graph = new Graph(7);
        (int U, int V)[] edges =
        {
            (0, 1), (0, 2), (1, 3), (1, 4), (2, 5),
            (3, 6), (4, 6), (5, 6), (2, 4),
        };
        foreach ((int u, int v) in edges)
            Check(graph.AddEdge(u, v), $"demo: add {u}-{v}");
        return graph;
    }

    private static (Graph Graph, Model Model) BuildPair(int vertices, List<(int U, int V)> edges)
    {
        var graph = new Graph(vertices);
        var model = new Model(vertices);
        foreach ((int u, int v) in edges)
        {
            bool expected = model.AddEdge(u, v);
            bool actual = graph.AddEdge(u, v);
            Check(actual == expected, $"build: add {u}-{v} matches the model");
        }
        Check(graph.VertexCount == vertices, "build: vertex count");
        Check(graph.EdgeCount == model.EdgeCount, "build: edge count matches the model");
        return (graph, model);
    }

    private static void CheckTraversals(Graph graph, Model model, string context)
    {
        List<List<int>> adjacency = model.Adjacency;
        for (int source = 0; source < graph.VertexCount; source++)
        {
            (int[] expectedOrder, int[] expectedDistances) = ReferenceBfs(adjacency, source);
            (int[] order, int[] distances) = graph.Bfs(source);
            Check(order.SequenceEqual(expectedOrder), $"{context}: BFS order from {source}");
            Check(distances.SequenceEqual(expectedDistances), $"{context}: BFS distances from {source}");

            int[] expectedDfs = ReferenceDfs(adjacency, source);
            Check(graph.Dfs(source).SequenceEqual(expectedDfs), $"{context}: DFS preorder from {source}");
            Check(Graph.DfsOrder(adjacency, source).SequenceEqual(expectedDfs), $"{context}: DFS core preorder from {source}");
        }
        Check(graph.Components() == model.Components, $"{context}: components match union-find");
        Check(graph.MatrixOnes() == 2 * model.EdgeCount, $"{context}: matrix ones are 2E");
        Check(graph.ListEntries() == 2 * model.EdgeCount, $"{context}: list entries are 2E");
        Check(graph.EdgeCount == model.EdgeCount, $"{context}: edge count matches the model");
    }

    private static void CheckTraversalFrom(Graph graph, Model model, int source, string context)
    {
        List<List<int>> adjacency = model.Adjacency;
        (int[] expectedOrder, int[] expectedDistances) = ReferenceBfs(adjacency, source);
        (int[] order, int[] distances) = graph.Bfs(source);
        Check(order.SequenceEqual(expectedOrder), $"{context}: BFS order from {source}");
        Check(distances.SequenceEqual(expectedDistances), $"{context}: BFS distances from {source}");
        Check(graph.Dfs(source).SequenceEqual(ReferenceDfs(adjacency, source)), $"{context}: DFS preorder from {source}");
        Check(graph.Components() == model.Components, $"{context}: components match union-find");
        Check(graph.MatrixOnes() == 2 * model.EdgeCount, $"{context}: matrix ones are 2E");
        Check(graph.ListEntries() == 2 * model.EdgeCount, $"{context}: list entries are 2E");
        Check(graph.EdgeCount == model.EdgeCount, $"{context}: edge count matches the model");
    }

    private static void CheckDemoGraph()
    {
        Graph graph = BuildDemoGraph();
        Check(graph.VertexCount == 7 && graph.EdgeCount == 9, "demo: seven vertices and nine edges");
        Check(graph.MatrixOnes() == 18, "demo: the matrix has eighteen ones");
        Check(graph.ListEntries() == 18, "demo: the adjacency lists hold eighteen entries");
        Check(graph.HasEdgeMatrix(1, 3) && graph.HasEdgeList(1, 3), "demo: edge 1-3 is present in both representations");
        Check(!graph.HasEdgeMatrix(0, 3) && !graph.HasEdgeList(0, 3), "demo: edge 0-3 is absent from both representations");

        (int[] order, int[] distances) = graph.Bfs(0);
        Check(order.SequenceEqual([0, 1, 2, 3, 4, 5, 6]), "demo: BFS order");
        Check(distances.SequenceEqual([0, 1, 1, 2, 2, 2, 3]), "demo: BFS distances");
        Check(graph.Dfs(0).SequenceEqual([0, 1, 3, 6, 4, 2, 5]), "demo: DFS preorder");
        Check(graph.Components() == 1, "demo: one connected component");
    }

    private static void CheckDemoPrintsTheContract()
    {
        string expectedPath = Path.Combine(AppContext.BaseDirectory, "ordered.txt");
        byte[] expectedBytes = File.ReadAllBytes(expectedPath);
        Check(Array.IndexOf(expectedBytes, (byte)'\r') < 0, "demo: expected file uses LF only");
        Check(expectedBytes.Length > 0 && expectedBytes[^1] == (byte)'\n', "demo: expected file ends with one newline");
        Check(expectedBytes.All(b => b < 0x80), "demo: expected file is ASCII");
        string expected = System.Text.Encoding.ASCII.GetString(expectedBytes);
        Check(!expected.Contains("\n\n", StringComparison.Ordinal), "demo: expected file has no blank lines");

        TextWriter original = Console.Out;
        var captured = new StringWriter();
        try
        {
            Console.SetOut(captured);
            MyCPlus.Graph.Program.Main();
        }
        finally
        {
            Console.SetOut(original);
        }

        string actual = captured.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        Check(actual == expected, "demo: prints tests/expected/ordered.txt byte for byte");
        Check(actual.EndsWith('\n') && !actual.EndsWith("\n\n", StringComparison.Ordinal)
              && !actual.Contains('\r') && !actual.Contains("\n\n", StringComparison.Ordinal),
              "demo: LF, one final newline and no blank lines");
    }

    private static void CheckEmptyGraph()
    {
        var graph = new Graph(0);
        Check(graph.VertexCount == 0 && graph.EdgeCount == 0, "empty: no vertices and no edges");
        Check(graph.MatrixOnes() == 0 && graph.ListEntries() == 0, "empty: both representations are empty");
        Check(graph.Components() == 0, "empty: zero components");
        CheckThrowsArgumentOutOfRange("empty: BFS", () => graph.Bfs(0));
        CheckThrowsArgumentOutOfRange("empty: DFS", () => graph.Dfs(0));
        CheckThrowsArgumentOutOfRange("empty: add edge", () => graph.AddEdge(0, 0));
    }

    private static void CheckSingleVertex()
    {
        var graph = new Graph(1);
        Check(graph.VertexCount == 1 && graph.EdgeCount == 0 && graph.Components() == 1,
              "single: one isolated vertex is one component");

        (int[] order, int[] distances) = graph.Bfs(0);
        Check(order.SequenceEqual([0]) && distances.SequenceEqual([0]), "single: BFS visits the vertex at distance 0");
        Check(graph.Dfs(0).SequenceEqual([0]), "single: DFS visits the vertex");
        Check(!graph.AddEdge(0, 0), "single: a self-loop is rejected");
        Check(graph.EdgeCount == 0 && graph.MatrixOnes() == 0 && graph.ListEntries() == 0,
              "single: the rejected self-loop changes nothing");
    }

    private static void CheckDisconnectedAndIsolated()
    {
        var graph = new Graph(6);
        foreach ((int u, int v) in new[] { (0, 1), (1, 2), (4, 5) })
            Check(graph.AddEdge(u, v), "disconnected: add");
        Check(graph.Components() == 3, "disconnected: three components");

        (int[] order, int[] distances) = graph.Bfs(0);
        Check(order.SequenceEqual([0, 1, 2]), "disconnected: BFS stays inside the component");
        Check(distances.SequenceEqual([0, 1, 2, -1, -1, -1]), "disconnected: unreachable vertices have distance -1");
        Check(graph.Dfs(4).SequenceEqual([4, 5]), "disconnected: DFS from the second component");
        Check(graph.Bfs(3).Order.SequenceEqual([3]), "disconnected: the isolated vertex is its own BFS order");
        Check(graph.MatrixOnes() == 6 && graph.ListEntries() == 6, "disconnected: 2E cells and entries");

        var isolated = new Graph(10);
        Check(isolated.Components() == 10, "isolated: ten isolated vertices are ten components");
        Check(isolated.Bfs(7).Distances.SequenceEqual([-1, -1, -1, -1, -1, -1, -1, 0, -1, -1]),
              "isolated: only the source is reachable");
    }

    private static void CheckSelfLoopsAndDuplicates()
    {
        var graph = new Graph(5);
        for (int vertex = 0; vertex < 5; vertex++)
            Check(!graph.AddEdge(vertex, vertex), "self-loop: rejected");
        Check(graph.EdgeCount == 0 && graph.MatrixOnes() == 0 && graph.ListEntries() == 0,
              "self-loop: nothing is stored");

        Check(graph.AddEdge(1, 3), "duplicate: the first add succeeds");
        Check(!graph.AddEdge(1, 3), "duplicate: the same orientation is rejected");
        Check(!graph.AddEdge(3, 1), "duplicate: the reverse orientation is rejected");
        Check(graph.EdgeCount == 1 && graph.MatrixOnes() == 2 && graph.ListEntries() == 2,
              "duplicate: one edge is stored as two cells and two entries");
        Check(graph.HasEdgeMatrix(3, 1) && graph.HasEdgeList(3, 1), "duplicate: one add serves both orientations");
    }

    private static void CheckArgumentValidation()
    {
        CheckThrowsArgumentOutOfRange("graph: negative vertex count", () => { _ = new Graph(-1); });

        var graph = new Graph(3);
        graph.AddEdge(0, 1);
        CheckThrowsArgumentOutOfRange("add: negative u", () => graph.AddEdge(-1, 0));
        CheckThrowsArgumentOutOfRange("add: v at the vertex count", () => graph.AddEdge(0, 3));
        CheckThrowsArgumentOutOfRange("matrix: negative u", () => graph.HasEdgeMatrix(-1, 0));
        CheckThrowsArgumentOutOfRange("matrix: v at the vertex count", () => graph.HasEdgeMatrix(0, 3));
        CheckThrowsArgumentOutOfRange("list: negative u", () => graph.HasEdgeList(-1, 0));
        CheckThrowsArgumentOutOfRange("list: v at the vertex count", () => graph.HasEdgeList(0, 3));
        CheckThrowsArgumentOutOfRange("bfs: negative source", () => graph.Bfs(-1));
        CheckThrowsArgumentOutOfRange("bfs: source at the vertex count", () => graph.Bfs(3));
        CheckThrowsArgumentOutOfRange("dfs: negative source", () => graph.Dfs(-1));
        CheckThrowsArgumentOutOfRange("dfs: source at the vertex count", () => graph.Dfs(3));
    }

    private static void CheckOrderedNeighbours()
    {
        var star = new Graph(6);
        for (int leaf = 1; leaf < 6; leaf++)
            Check(star.AddEdge(0, leaf), "neighbours: add the star edge");
        (int[] starOrder, int[] starDistances) = star.Bfs(0);
        Check(starOrder.SequenceEqual([0, 1, 2, 3, 4, 5]), "neighbours: BFS explores a star in ascending order");
        Check(starDistances.SequenceEqual([0, 1, 1, 1, 1, 1]), "neighbours: every leaf is one step away");
        Check(star.Dfs(0).SequenceEqual([0, 1, 2, 3, 4, 5]), "neighbours: DFS explores a star in ascending order");

        var complete = new Graph(5);
        for (int u = 0; u < 5; u++)
        {
            for (int v = u + 1; v < 5; v++)
                Check(complete.AddEdge(u, v), "neighbours: add the complete edge");
        }
        Check(complete.EdgeCount == 10 && complete.MatrixOnes() == 20 && complete.ListEntries() == 20,
              "neighbours: K5 counts");
        Check(complete.Bfs(0).Order.SequenceEqual([0, 1, 2, 3, 4]), "neighbours: BFS on K5");
        Check(complete.Bfs(0).Distances.SequenceEqual([0, 1, 1, 1, 1]), "neighbours: every K5 neighbour is one step away");
        Check(complete.Dfs(0).SequenceEqual([0, 1, 2, 3, 4]), "neighbours: DFS on K5");

        var cycle = new Graph(5);
        for (int vertex = 0; vertex < 5; vertex++)
            Check(cycle.AddEdge(vertex, (vertex + 1) % 5), "neighbours: add the cycle edge");
        Check(cycle.Components() == 1 && cycle.EdgeCount == 5, "neighbours: the cycle has five edges");
        Check(cycle.Bfs(0).Order.SequenceEqual([0, 1, 4, 2, 3]), "neighbours: BFS on the cycle");
        Check(cycle.Dfs(0).SequenceEqual([0, 1, 2, 3, 4]), "neighbours: DFS on the cycle");
    }

    private static void CheckPathGraph()
    {
        const int vertices = 200;
        var graph = new Graph(vertices);
        for (int vertex = 1; vertex < vertices; vertex++)
            Check(graph.AddEdge(vertex - 1, vertex), "path: add a consecutive edge");
        Check(graph.EdgeCount == vertices - 1 && graph.Components() == 1, "path: one component and V - 1 edges");

        (int[] bfsOrder, int[] bfsDistances) = graph.Bfs(0);
        Check(bfsOrder.SequenceEqual(Enumerable.Range(0, vertices)), "path: BFS order follows the path");
        Check(bfsDistances.SequenceEqual(Enumerable.Range(0, vertices)), "path: the distance equals the index");
        Check(graph.Dfs(0).SequenceEqual(Enumerable.Range(0, vertices)), "path: iterative DFS follows the path");
        Check(graph.Dfs(0).SequenceEqual(ReferenceDfs(BuildPathAdjacency(vertices), 0)),
              "path: iterative DFS equals the recursive reference");
        Check(graph.MatrixOnes() == 2 * (vertices - 1) && graph.ListEntries() == 2 * (vertices - 1),
              "path: 2E cells and entries");
    }

    private static void CheckRandomGraphs()
    {
        for (int trial = 0; trial < 200; trial++)
        {
            int vertices = 1 + (int)(NextRand() % 12);
            var edges = new List<(int U, int V)>();
            int edgeCount = (int)(NextRand() % 30);
            for (int edge = 0; edge < edgeCount; edge++)
                edges.Add((NextVertex(vertices), NextVertex(vertices)));

            (Graph graph, Model model) = BuildPair(vertices, edges);
            CheckTraversals(graph, model, $"random graph {trial}");
        }
    }

    private static void CheckAgainstModel()
    {
        const int vertices = 256;
        const int operations = 100_000;
        var graph = new Graph(vertices);
        var model = new Model(vertices);

        for (int op = 0; op < operations; op++)
        {
            ulong r = NextRand();
            int choice = (int)(r % 100);
            int u = (int)(r % vertices);
            int v = NextVertex(vertices);

            if (choice < 60)
            {
                bool expected = model.AddEdge(u, v);
                bool actual = graph.AddEdge(u, v);
                Check(actual == expected, "differential: add matches the model");
                Check(graph.EdgeCount == model.EdgeCount, "differential: edge count after an add");
            }
            else if (choice < 92)
            {
                bool expected = model.HasEdge(u, v);
                Check(graph.HasEdgeMatrix(u, v) == expected, "differential: matrix membership matches the model");
                Check(graph.HasEdgeList(u, v) == expected, "differential: list membership matches the model");
                Check(graph.HasEdgeMatrix(v, u) == expected, "differential: matrix membership is symmetric");
            }
            else
            {
                Check(graph.HasEdgeMatrix(u, v) == graph.HasEdgeList(u, v),
                      "differential: matrix and list membership agree");
                Check(graph.VertexCount == vertices, "differential: vertex count is stable");
            }

            if (op % 2_000 == 1_999)
                CheckTraversalFrom(graph, model, u, "differential");
        }

        Check(graph.EdgeCount == model.EdgeCount, "differential: final edge count matches the model");
        Check(graph.Components() == model.Components, "differential: final components match union-find");
        Check(graph.MatrixOnes() == 2 * model.EdgeCount && graph.ListEntries() == 2 * model.EdgeCount,
              "differential: final 2E counts");
    }

    // The matrix is V * V bytes, so 1,000,000 vertices would need 10^12 bytes of
    // matrix. The large-graph test builds the adjacency list directly and runs
    // the production iterative preorder core, which is the representation
    // trade-off the article measures.
    private static void CheckMillionVertexPath()
    {
        const int vertices = 1_000_000;
        List<List<int>> adjacency = BuildPathAdjacency(vertices);

        int[] fromStart = Graph.DfsOrder(adjacency, 0);
        Check(fromStart.Length == vertices, "million path: iterative DFS visits every vertex from 0");
        bool ascending = true;
        for (int index = 0; index < fromStart.Length; index++)
            ascending &= fromStart[index] == index;
        Check(ascending, "million path: the order from 0 is 0 to 999999");

        int[] fromMiddle = Graph.DfsOrder(adjacency, vertices / 2);
        Check(fromMiddle.Length == vertices, "million path: iterative DFS visits every vertex from the middle");
        Check(fromMiddle[0] == vertices / 2 && fromMiddle[^1] == vertices - 1,
              "million path: preorder starts at the source and ends at the far end");
    }

    public static int Main()
    {
        CheckDemoGraph();
        CheckDemoPrintsTheContract();
        CheckEmptyGraph();
        CheckSingleVertex();
        CheckDisconnectedAndIsolated();
        CheckSelfLoopsAndDuplicates();
        CheckArgumentValidation();
        CheckOrderedNeighbours();
        CheckPathGraph();
        CheckRandomGraphs();
        CheckAgainstModel();
        CheckMillionVertexPath();

        if (s_failures != 0)
        {
            Console.Error.WriteLine($"{s_failures} check(s) failed");
            return 1;
        }
        Console.WriteLine($"graph data structure: all tests passed ({s_checks} checks)");
        return 0;
    }
}
