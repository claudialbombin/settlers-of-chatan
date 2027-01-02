using System;
using System.Collections.Generic;
using Chatan.Core;

namespace Chatan.Board
{
    // One hexagon of the board. Immutable: what changes in a match lives in "BoardState".
    [Serializable]
    public class Tile
    {
        // Number of the desert: no dice roll ever matches it.
        public const int NoNumber = 0;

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

        public int Id { get; }
        public HexCoord Coord { get; }
        public TerrainType Terrain { get; }
        public int Number { get; }

        // In "HexCoord.Corners" order.
        public IReadOnlyList<int> VertexIds { get; }

        // In "HexCoord.Sides" order.
        public IReadOnlyList<int> EdgeIds { get; }

        // Null for the desert. Calculated, so it can never disagree with the terrain.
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
                        return null;
                }
            }
        }

        public override string ToString() => $"Tile #{Id} {Coord}";
    }
}
