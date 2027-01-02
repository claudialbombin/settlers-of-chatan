using System;
using System.Collections.Generic;
using System.Linq;

namespace Chatan.Board
{
    /// Tiles, vertices and edges (id = index) and their links. Immutable, so every
    /// GameState clone can share it; what changes lives in "BoardState".
    /// Built with the Builder pattern.
    [Serializable]
    public class BoardGraph
    {
        /// Ids follow the order of "hexes". A null layout gives only the shape.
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

            var edgePorts = new PortType[builder.EdgeCoords.Count];
            var vertexPorts = new PortType[builder.VertexCoords.Count];
            foreach (KeyValuePair<EdgeCoord, PortType> port in layout.Ports)
            {
                PlacePort(builder, port.Key, port.Value, edgePorts, vertexPorts);
            }

            var edges = new Edge[builder.EdgeCoords.Count];
            for (int e = 0; e < edges.Length; e++)
            {
                edges[e] = new Edge(e, builder.EdgeCoords[e], builder.EdgeEndA[e], builder.EdgeEndB[e],
                    builder.EdgeTiles[e], edgePorts[e]);
            }

            var vertices = new Vertex[builder.VertexCoords.Count];
            for (int v = 0; v < vertices.Length; v++)
            {
                vertices[v] = new Vertex(v, builder.VertexCoords[v], builder.VertexTiles[v],
                    builder.VertexEdges[v], builder.VertexNeighbours[v], vertexPorts[v]);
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

            DesertTileId = Array.FindIndex(tiles, t => t.Terrain == TerrainType.Desert);   // NoTile if there is none
            CoastInOrder = WalkTheCoast();
        }

        public const int NoTile = -1;

        public IReadOnlyList<Tile> Tiles { get; }
        public IReadOnlyList<Vertex> Vertices { get; }
        public IReadOnlyList<Edge> Edges { get; }

        // Where the robber starts.
        public int DesertTileId { get; }

        // The coast sides one after another, as if walking along the beach.
        public IReadOnlyList<Edge> CoastInOrder { get; }

        // Queries for the rules, so they ask the board instead of digging through it.
        public IReadOnlyList<int> NeighboursOf(int vertexId) => Vertices[vertexId].NeighbourVertexIds;
        public IReadOnlyList<int> EdgesAt(int vertexId) => Vertices[vertexId].EdgeIds;
        public IReadOnlyList<int> CornersOf(int tileId) => Tiles[tileId].VertexIds;
        public int[] EndsOf(int edgeId) => new[] { Edges[edgeId].VertexA, Edges[edgeId].VertexB };

        // A port goes on a coast side, and a corner can only be on one port.
        private static void PlacePort(Builder builder, EdgeCoord side, PortType port,
            PortType[] edgePorts, PortType[] vertexPorts)
        {
            if (!builder.TryGetEdgeId(side, out int edgeId))
            {
                throw new ArgumentException($"The layout has a port on {side}, which is not on this board.");
            }

            if (builder.EdgeTiles[edgeId].Count != 1)
            {
                throw new ArgumentException($"The layout has a port on {side}, which is not on the coast.");
            }

            foreach (int vertexId in new[] { builder.EdgeEndA[edgeId], builder.EdgeEndB[edgeId] })
            {
                if (vertexPorts[vertexId] != PortType.None)
                {
                    throw new ArgumentException($"Two ports share a corner of {side}: ports must have a gap between them.");
                }

                vertexPorts[vertexId] = port;
            }

            edgePorts[edgeId] = port;
        }

        private IReadOnlyList<Edge> WalkTheCoast()
        {
            var coast = new List<Edge>();
            Edge current = Edges.FirstOrDefault(e => e.IsCoast);
            if (current == null)
            {
                return coast.AsReadOnly();
            }

            int start = current.VertexA;
            int at = current.VertexB;
            coast.Add(current);

            while (at != start)
            {
                // The only other coast side at this corner: coast corners have exactly two.
                Edge cameFrom = current;
                current = Vertices[at].EdgeIds.Select(id => Edges[id]).First(e => e != cameFrom && e.IsCoast);
                at = current.OtherVertex(at);
                coast.Add(current);
            }

            return coast.AsReadOnly();
        }

        // Changeable lists used only while linking; the constructor turns them into the final pieces.
        private class Builder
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

            public bool TryGetEdgeId(EdgeCoord coord, out int id) => _edgeIds.TryGetValue(coord, out id);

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
