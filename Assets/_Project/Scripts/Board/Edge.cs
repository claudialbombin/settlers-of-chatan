using System;
using System.Collections.Generic;

namespace Chatan.Board
{
    // A side, where roads go. Always joins two corners. Immutable. 
    [Serializable]
    public class Edge
    {
        public Edge(int id, EdgeCoord coord, int vertexA, int vertexB, IEnumerable<int> tileIds = null,
            PortType port = PortType.None)
        {
            Id = id;
            Coord = coord;
            VertexA = vertexA;
            VertexB = vertexB;
            TileIds = ReadOnlyCopy.Of(tileIds);
            Port = port;
        }

        public int Id { get; }
        public EdgeCoord Coord { get; }
        public int VertexA { get; }
        public int VertexB { get; }
        public IReadOnlyList<int> TileIds { get; }

        // Source of truth for ports; its two corners copy it.
        public PortType Port { get; }

        public bool IsCoast => TileIds.Count == 1;

        public int OtherVertex(int vertexId) => vertexId == VertexA ? VertexB : VertexA;

        public override string ToString() => $"Edge #{Id} {Coord}";
    }
}
