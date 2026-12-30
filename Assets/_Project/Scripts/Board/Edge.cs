using System.Collections.Generic;

namespace Chatan.Board
{
    /// <summary>
    /// A side of the board, where roads go. It always joins exactly two corners.
    /// </summary>
    /// <remarks>
    /// Immutable, like <see cref="Tile"/>. Who has a road here lives in the match state.
    /// </remarks>
    public sealed class Edge
    {
        /// <summary>Creates the edge. The tile list is copied, so later changes to it do not affect it.</summary>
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

        /// <summary>Index of this edge in <see cref="BoardGraph.Edges"/>.</summary>
        public int Id { get; }

        /// <summary>Canonical position of the side.</summary>
        public EdgeCoord Coord { get; }

        /// <summary>One end of the side.</summary>
        public int VertexA { get; }

        /// <summary>The other end of the side.</summary>
        public int VertexB { get; }

        /// <summary>Land tiles on either side: two inland, one on the coast.</summary>
        public IReadOnlyList<int> TileIds { get; }

        /// <summary>Port on this side, or None. This is the source of truth; its two corners copy it.</summary>
        public PortType Port { get; }

        /// <summary>True for the 30 sides between land and sea.</summary>
        public bool IsCoast => TileIds.Count == 1;

        /// <summary>Given one end of the road, returns the other one.</summary>
        public int OtherVertex(int vertexId) => vertexId == VertexA ? VertexB : VertexA;

        /// <inheritdoc/>
        public override string ToString() => $"Edge #{Id} {Coord}";
    }
}
