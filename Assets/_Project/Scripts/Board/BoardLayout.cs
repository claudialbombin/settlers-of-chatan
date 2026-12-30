using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Chatan.Board
{
    /// <summary>
    /// What goes on each piece of a board: the terrain and number of every tile and the
    /// port of every port side, indexed by id.
    /// </summary>
    /// <remarks>
    /// <see cref="BoardGenerator"/> decides it and <see cref="BoardGraph"/> receives it in its
    /// constructor, so the board is born complete and is never painted afterwards.
    /// </remarks>
    public sealed class BoardLayout
    {
        /// <summary>Creates the layout. Collections are copied.</summary>
        /// <param name="terrains">Terrain of each tile, by tile id.</param>
        /// <param name="numbers">Number token of each tile, by tile id (<see cref="Tile.NoNumber"/> for none).</param>
        /// <param name="ports">Port of each port side, by edge id. Sides not listed have no port.</param>
        public BoardLayout(IEnumerable<TerrainType> terrains, IEnumerable<int> numbers,
            IDictionary<int, PortType> ports = null)
        {
            Terrains = ReadOnlyCopy.Of(terrains);
            Numbers = ReadOnlyCopy.Of(numbers);

            if (Terrains.Count != Numbers.Count)
            {
                throw new ArgumentException(
                    $"There are {Terrains.Count} terrains but {Numbers.Count} numbers: there must be one of each per tile.",
                    nameof(numbers));
            }

            Ports = new ReadOnlyDictionary<int, PortType>(
                new Dictionary<int, PortType>(ports ?? new Dictionary<int, PortType>()));
        }

        /// <summary>Terrain of each tile, by tile id.</summary>
        public IReadOnlyList<TerrainType> Terrains { get; }

        /// <summary>Number token of each tile, by tile id.</summary>
        public IReadOnlyList<int> Numbers { get; }

        /// <summary>Port of each port side, by edge id.</summary>
        public IReadOnlyDictionary<int, PortType> Ports { get; }

        /// <summary>Number of tiles this layout is for.</summary>
        public int TileCount => Terrains.Count;

        /// <summary>Port of the edge with that id, or None.</summary>
        public PortType PortOf(int edgeId) => Ports.TryGetValue(edgeId, out PortType port) ? port : PortType.None;

        /// <summary>
        /// A layout with nothing on it: every tile desert, no numbers, no ports. Used when only
        /// the shape of the board matters.
        /// </summary>
        public static BoardLayout Blank(int tileCount)
        {
            return new BoardLayout(
                Enumerable.Repeat(TerrainType.Desert, tileCount),
                Enumerable.Repeat(Tile.NoNumber, tileCount));
        }
    }
}
