using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Chatan.Board
{
    // Terrain and number of each tile (by tile id) and the port of each port side (by coordinate:
    // a coordinate means the same side on any board built from the same hexes, an id may not).
    // BoardGraph takes it in its constructor, so the board is never painted afterwards.
    [Serializable]
    public class BoardLayout
    {
        public BoardLayout(IEnumerable<TerrainType> terrains, IEnumerable<int> numbers,
            IDictionary<EdgeCoord, PortType> ports = null)
        {
            Terrains = ReadOnlyCopy.Of(terrains);
            Numbers = ReadOnlyCopy.Of(numbers);

            if (Terrains.Count != Numbers.Count)
            {
                throw new ArgumentException(
                    $"There are {Terrains.Count} terrains but {Numbers.Count} numbers: there must be one of each per tile.",
                    nameof(numbers));
            }

            Ports = new ReadOnlyDictionary<EdgeCoord, PortType>(
                new Dictionary<EdgeCoord, PortType>(ports ?? new Dictionary<EdgeCoord, PortType>()));
        }

        public IReadOnlyList<TerrainType> Terrains { get; }
        public IReadOnlyList<int> Numbers { get; }
        public IReadOnlyDictionary<EdgeCoord, PortType> Ports { get; }
        public int TileCount => Terrains.Count;

        public PortType PortOf(EdgeCoord side) => Ports.TryGetValue(side, out PortType port) ? port : PortType.None;

        // Every tile desert, no numbers, no ports: only the shape matters.
        public static BoardLayout Blank(int tileCount)
        {
            return new BoardLayout(
                Enumerable.Repeat(TerrainType.Desert, tileCount),
                Enumerable.Repeat(Tile.NoNumber, tileCount));
        }
    }
}
