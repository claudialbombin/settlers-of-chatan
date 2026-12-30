using System;
using System.Collections.Generic;

namespace Chatan.Board
{
    [Serializable]
    public class BoardGraph
    {
        public List<Tile> Tiles = new List<Tile>();
        public List<Vertex> Vertices = new List<Vertex>();
        public List<Edge> Edges = new List<Edge>();

        // From coordinate to id. Private: outside code only talks in ids.
        private readonly Dictionary<VertexCoord, int> _vertexIds = new Dictionary<VertexCoord, int>();
        private readonly Dictionary<EdgeCoord, int> _edgeIds = new Dictionary<EdgeCoord, int>();
        public BoardGraph(IEnumerable<HexCoord> hexes)
        {
            foreach (HexCoord hex in hexes)
            {
                AddTile(hex);
            }
        }

        private void AddTile(HexCoord hex)
        {
            Tile tile = new Tile(Tiles.Count, hex);
            Tiles.Add(tile);

            VertexCoord[] corners = hex.Corners();
            for (int i = 0; i < corners.Length; i++)
            {
                int vertexId = GetOrCreateVertex(corners[i]);

                tile.VertexIds.Add(vertexId);
                Vertices[vertexId].TileIds.Add(tile.Id);
            }

            EdgeCoord[] sides = hex.Sides();
            for (int i = 0; i < sides.Length; i++)
            {
                int a = tile.VertexIds[i];
                int b = tile.VertexIds[(i + 1) % 6];

                int edgeId = GetOrCreateEdge(sides[i], a, b);

                tile.EdgeIds.Add(edgeId);
                Edges[edgeId].TileIds.Add(tile.Id);
            }
        }

        private int GetOrCreateVertex(VertexCoord coord)
        {
            if (_vertexIds.TryGetValue(coord, out int id))
            {
                return id;
            }

            id = Vertices.Count;
            Vertices.Add(new Vertex(id, coord));
            _vertexIds[coord] = id;
            return id;
        }
        private int GetOrCreateEdge(EdgeCoord coord, int a, int b)
        {
            if (_edgeIds.TryGetValue(coord, out int id))                                                     // (3)
            {
                return id;
            }

            id = Edges.Count;
            Edges.Add(new Edge(id, coord) { VertexA = a, VertexB = b }); 
            _edgeIds[coord] = id;

            // link both vertices to it and to each other.
            Vertices[a].EdgeIds.Add(id);
            Vertices[b].EdgeIds.Add(id);
            Vertices[a].NeighbourVertexIds.Add(b);
            Vertices[b].NeighbourVertexIds.Add(a);

            return id;
        }
    }
}