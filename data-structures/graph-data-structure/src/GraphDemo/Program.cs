using System;

namespace MyCPlus.Graph;

// src/GraphDemo/Program.cs: the article's graph demo.
// Build: dotnet build Graph.slnx -c Release
public static class Program
{
    public static void Main()
    {
        var graph = new Graph(7);
        (int U, int V)[] edges =
        {
            (0, 1), (0, 2), (1, 3), (1, 4), (2, 5),
            (3, 6), (4, 6), (5, 6), (2, 4),
        };
        foreach ((int u, int v) in edges)
            graph.AddEdge(u, v);

        Console.WriteLine($"undirected graph: {graph.VertexCount} vertices, {graph.EdgeCount} edges");
        Console.WriteLine($"adjacency matrix: {graph.VertexCount} x {graph.VertexCount}, {graph.MatrixOnes()} ones");
        Console.WriteLine($"adjacency list: {graph.VertexCount} lists, {graph.ListEntries()} entries");
        Console.WriteLine($"edge 1-3: matrix {Lower(graph.HasEdgeMatrix(1, 3))}, list {Lower(graph.HasEdgeList(1, 3))}");
        Console.WriteLine($"edge 0-3: matrix {Lower(graph.HasEdgeMatrix(0, 3))}, list {Lower(graph.HasEdgeList(0, 3))}");

        (int[] bfsOrder, int[] bfsDistances) = graph.Bfs(0);
        Console.WriteLine($"BFS from 0: {string.Join(" ", bfsOrder)}");
        Console.WriteLine($"BFS distances from 0: {string.Join(" ", bfsDistances)}");
        Console.WriteLine($"DFS from 0: {string.Join(" ", graph.Dfs(0))}");
        Console.WriteLine($"components: {graph.Components()}");
    }

    // C# prints bools as True and False; the shared contract is lowercase.
    private static string Lower(bool value) => value ? "true" : "false";
}
