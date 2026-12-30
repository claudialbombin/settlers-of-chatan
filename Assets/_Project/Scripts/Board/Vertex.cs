using System;
using System.Collections.Generic;

namespace Chatan.Board
{
    // A corner, where settlements and cities go. Immutable.
    [Serializable]
    public class Vertex
    {
        public Vertex(int id, VertexCoord coord, IEnumerable<int> tileIds = null, IEnumerable<int> edgeIds = null,
            IEnumerable<int> neighbourVertexIds = null, PortType port = PortType.None)
        {
            Id = id;
            Coord = coord;
            TileIds = ReadOnlyCopy.Of(tileIds);
            EdgeIds = ReadOnlyCopy.Of(edgeIds);
            NeighbourVertexIds = ReadOnlyCopy.Of(neighbourVertexIds);
            Port = port;
        }

        public int Id { get; }
        public VertexCoord Coord { get; }
        public IReadOnlyList<int> TileIds { get; }
        public IReadOnlyList<int> EdgeIds { get; }

        // Corners one road away, for the distance rule.
        public IReadOnlyList<int> NeighbourVertexIds { get; }

        // Copied from its port side, so the trade rule only has to look here.
        public PortType Port { get; }

        public override string ToString() => $"Vertex #{Id} {Coord}";
    }
}
