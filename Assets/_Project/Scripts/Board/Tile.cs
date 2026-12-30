using System.Collections.Generic;
using Chatan.Core;

namespace Chatan.Board
{
    /// <summary>
    /// One hexagon of the board: its terrain, its number token and the corners and sides
    /// around it.
    /// </summary>
    /// <remarks>
    /// Immutable: everything is set when <see cref="BoardGraph"/> builds it and never changes
    /// during a match, so every copy of the game can share the same board safely. What does
    /// change (robber, buildings) lives outside the board.
    /// </remarks>
    public sealed class Tile
    {
        /// <summary>Value of <see cref="Number"/> for the desert: no dice roll ever matches it.</summary>
        public const int NoNumber = 0;

        /// <summary>Creates the tile. Lists are copied, so later changes to them do not affect it.</summary>
        public Tile(int id, HexCoord coord, TerrainType terrain = TerrainType.Desert, int number = NoNumber,
            IEnumerable<int> vertexIds = null, IEnumerable<int> edgeIds = null)
        {
            Id = id;
            Coord = coord;
            Terrain = terrain;
            Number = number;
            VertexIds = ReadOnlyCopy.Of(vertexIds);
            EdgeIds = ReadOnlyCopy.Of(edgeIds);
        }

        /// <summary>Index of this tile in <see cref="BoardGraph.Tiles"/>.</summary>
        public int Id { get; }

        /// <summary>Position on the hex grid.</summary>
        public HexCoord Coord { get; }

        /// <summary>What the tile is: forest, hills... or desert.</summary>
        public TerrainType Terrain { get; }

        /// <summary>Dice number that makes it produce, or <see cref="NoNumber"/>.</summary>
        public int Number { get; }

        /// <summary>Its six corners, in <see cref="HexCoord.Corners"/> order (N, NE, SE, S, SW, NW).</summary>
        public IReadOnlyList<int> VertexIds { get; }

        /// <summary>Its six sides, in <see cref="HexCoord.Sides"/> order (NE, E, SE, SW, W, NW).</summary>
        public IReadOnlyList<int> EdgeIds { get; }

        /// <summary>
        /// Resource the tile produces, or null for the desert. Calculated from
        /// <see cref="Terrain"/>, so the two can never disagree.
        /// </summary>
        public ResourceType? Resource
        {
            get
            {
                switch (Terrain)
                {
                    case TerrainType.Forest:
                        return ResourceType.Wood;
                    case TerrainType.Hills:
                        return ResourceType.Brick;
                    case TerrainType.Pasture:
                        return ResourceType.Wool;
                    case TerrainType.Fields:
                        return ResourceType.Grain;
                    case TerrainType.Mountains:
                        return ResourceType.Ore;
                    default:
                        return null;   // the desert produces nothing
                }
            }
        }

        /// <inheritdoc/>
        public override string ToString() => $"Tile #{Id} {Coord}";
    }
}
