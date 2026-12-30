using System;
using System.Collections.Generic;
using System.Linq;

namespace Chatan.Board
{
    /// <summary>
    /// The board as a graph: tiles, vertices and edges, each with an <c>int</c> id equal to its
    /// index, and the links between them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Immutable: it is built complete in the constructor and nothing can change it afterwards.
    /// That is what lets every copy of the game (<c>GameState.Clone</c>) share one board
    /// instead of copying it. What changes during a match (robber, buildings) lives elsewhere.
    /// </para>
    /// <para>
    /// Built with the Builder pattern: a private <see cref="Builder"/> links the pieces using
    /// temporary, changeable lists; only when everything is linked are the final read-only
    /// <see cref="Tile"/>, <see cref="Vertex"/> and <see cref="Edge"/> objects created.
    /// </para>
    /// </remarks>
    public sealed class BoardGraph
    {
        /// <summary>
        /// Builds the board for <paramref name="hexes"/>. Ids follow the order of the hexes.
        /// </summary>
        /// <param name="hexes">Land hexagons of the board.</param>
        /// <param name="layout">Terrains, numbers and ports. Null gives a blank board (only the shape).</param>
        public BoardGraph(IEnumerable<HexCoord> hexes, BoardLayout layout = null)
        {
            var builder = new Builder();
            foreach (HexCoord hex in hexes)
            {
                builder.AddTile(hex);
            }

            int tileCount = builder.TileCoords.Count;
            layout = layout ?? BoardLayout.Blank(tileCount);

            if (layout.TileCount != tileCount)
            {
                throw new ArgumentException(
                    $"The layout is for {layout.TileCount} tiles but the board has {tileCount}.", nameof(layout));
            }

            if (layout.Ports.Keys.Any(id => id < 0 || id >= builder.EdgeCoords.Count))
            {
                throw new ArgumentException("The layout has a port on an edge id the board does not have.", nameof(layout));
            }

            // Edges first: vertices copy their port from them.
            var edges = new Edge[builder.EdgeCoords.Count];
            for (int e = 0; e < edges.Length; e++)
            {
                edges[e] = new Edge(e, builder.EdgeCoords[e], builder.EdgeEndA[e], builder.EdgeEndB[e],
                    builder.EdgeTiles[e], layout.PortOf(e));
            }

            var vertices = new Vertex[builder.VertexCoords.Count];
            for (int v = 0; v < vertices.Length; v++)
            {
                PortType port = builder.VertexEdges[v]
                    .Select(e => edges[e].Port)
                    .FirstOrDefault(p => p != PortType.None);   // None (the default) if no side has a port

                vertices[v] = new Vertex(v, builder.VertexCoords[v], builder.VertexTiles[v],
                    builder.VertexEdges[v], builder.VertexNeighbours[v], port);
            }

            var tiles = new Tile[tileCount];
            for (int t = 0; t < tiles.Length; t++)
            {
                tiles[t] = new Tile(t, builder.TileCoords[t], layout.Terrains[t], layout.Numbers[t],
                    builder.TileVertices[t], builder.TileEdges[t]);
            }

            Tiles = Array.AsReadOnly(tiles);
            Vertices = Array.AsReadOnly(vertices);
            Edges = Array.AsReadOnly(edges);
        }

        /// <summary>Every tile; the index is the tile id.</summary>
        public IReadOnlyList<Tile> Tiles { get; }

        /// <summary>Every vertex; the index is the vertex id.</summary>
        public IReadOnlyList<Vertex> Vertices { get; }

        /// <summary>Every edge; the index is the edge id.</summary>
        public IReadOnlyList<Edge> Edges { get; }

        /// <summary>
        /// Links the pieces with changeable lists while the board is being built. Lives only
        /// inside the constructor.
        /// </summary>
        private sealed class Builder
        {
            public readonly List<HexCoord> TileCoords = new List<HexCoord>();
            public readonly List<List<int>> TileVertices = new List<List<int>>();
            public readonly List<List<int>> TileEdges = new List<List<int>>();

            public readonly List<VertexCoord> VertexCoords = new List<VertexCoord>();
            public readonly List<List<int>> VertexTiles = new List<List<int>>();
            public readonly List<List<int>> VertexEdges = new List<List<int>>();
            public readonly List<List<int>> VertexNeighbours = new List<List<int>>();

            public readonly List<EdgeCoord> EdgeCoords = new List<EdgeCoord>();
            public readonly List<int> EdgeEndA = new List<int>();
            public readonly List<int> EdgeEndB = new List<int>();
            public readonly List<List<int>> EdgeTiles = new List<List<int>>();

            // From coordinate to id: this is where shared corners and sides get a single id.
            private readonly Dictionary<VertexCoord, int> _vertexIds = new Dictionary<VertexCoord, int>();
            private readonly Dictionary<EdgeCoord, int> _edgeIds = new Dictionary<EdgeCoord, int>();

            public void AddTile(HexCoord hex)
            {
                int tileId = TileCoords.Count;
                TileCoords.Add(hex);
                var tileVertices = new List<int>();
                var tileEdges = new List<int>();
                TileVertices.Add(tileVertices);
                TileEdges.Add(tileEdges);

                VertexCoord[] corners = hex.Corners();
                for (int i = 0; i < corners.Length; i++)
                {
                    int vertexId = GetOrCreateVertex(corners[i]);
                    tileVertices.Add(vertexId);
                    VertexTiles[vertexId].Add(tileId);
                }

                EdgeCoord[] sides = hex.Sides();
                for (int i = 0; i < sides.Length; i++)
                {
                    // Side i joins corners i and i+1 (the last side closes the ring).
                    int a = tileVertices[i];
                    int b = tileVertices[(i + 1) % corners.Length];

                    int edgeId = GetOrCreateEdge(sides[i], a, b);
                    tileEdges.Add(edgeId);
                    EdgeTiles[edgeId].Add(tileId);
                }
            }

            private int GetOrCreateVertex(VertexCoord coord)
            {
                if (_vertexIds.TryGetValue(coord, out int id))
                {
                    return id;
                }

                id = VertexCoords.Count;
                VertexCoords.Add(coord);
                VertexTiles.Add(new List<int>());
                VertexEdges.Add(new List<int>());
                VertexNeighbours.Add(new List<int>());
                _vertexIds[coord] = id;
                return id;
            }

            private int GetOrCreateEdge(EdgeCoord coord, int a, int b)
            {
                if (_edgeIds.TryGetValue(coord, out int id))
                {
                    return id;
                }

                id = EdgeCoords.Count;
                EdgeCoords.Add(coord);
                EdgeEndA.Add(a);
                EdgeEndB.Add(b);
                EdgeTiles.Add(new List<int>());
                _edgeIds[coord] = id;

                // Only for a new edge, so shared sides are not linked twice.
                VertexEdges[a].Add(id);
                VertexEdges[b].Add(id);
                VertexNeighbours[a].Add(b);
                VertexNeighbours[b].Add(a);

                return id;
            }
        }
    }
}
