using System.Collections.Generic;

namespace Chatan.Board
{
    /// <summary>
    /// A corner of the board, where settlements and cities go.
    /// </summary>
    /// <remarks>
    /// Immutable, like <see cref="Tile"/>. Who has built here is not stored on the vertex:
    /// it changes every turn, so it lives in the match state.
    /// </remarks>
    public sealed class Vertex
    {
        /// <summary>Creates the vertex. Lists are copied, so later changes to them do not affect it.</summary>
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

        /// <summary>Index of this vertex in <see cref="BoardGraph.Vertices"/>.</summary>
        public int Id { get; }

        /// <summary>Canonical position of the corner.</summary>
        public VertexCoord Coord { get; }

        /// <summary>Land tiles that meet here (one to three; sea hexes are not listed).</summary>
        public IReadOnlyList<int> TileIds { get; }

        /// <summary>Sides that start here: where roads from this corner can go.</summary>
        public IReadOnlyList<int> EdgeIds { get; }

        /// <summary>Corners one road away (used by the distance rule).</summary>
        public IReadOnlyList<int> NeighbourVertexIds { get; }

        /// <summary>Port a building here can use, copied from its port side; None if there is none.</summary>
        public PortType Port { get; }

        /// <inheritdoc/>
        public override string ToString() => $"Vertex #{Id} {Coord}";
    }
}
