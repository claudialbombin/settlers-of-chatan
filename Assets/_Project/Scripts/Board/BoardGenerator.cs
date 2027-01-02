using System;
using System.Collections.Generic;

namespace Chatan.Board
{
    // Builds a random standard board from a seed: the same seed always gives the same board.
    public static class BoardGenerator
    {
        public const int StandardRadius = 2;

        private static readonly int[] StandardNumbers =
        {
            2, 3, 3, 4, 4, 5, 5, 6, 6, 8, 8, 9, 9, 10, 10, 11, 11, 12
        };

        // Coast sides left free between two ports, going around the island.
        private static readonly int[] PortGaps = { 3, 2, 2, 3, 2, 2, 3, 2, 2 };

        public static BoardGraph Generate(int seed)
        {
            var rng = new Random(seed);
            List<HexCoord> hexes = HexCoord.Range(new HexCoord(0, 0), StandardRadius);

            var shape = new BoardGraph(hexes);

            List<TerrainType> terrains = ShuffledTerrains(rng);
            List<int> numbers = NumbersFor(terrains, rng);
            Dictionary<EdgeCoord, PortType> ports = PortsAlongTheCoast(shape, rng);

            return new BoardGraph(hexes, new BoardLayout(terrains, numbers, ports));
        }

        private static List<TerrainType> ShuffledTerrains(Random rng)
        {
            var terrains = new List<TerrainType>();
            AddCopies(terrains, TerrainType.Forest, 4);
            AddCopies(terrains, TerrainType.Hills, 3);
            AddCopies(terrains, TerrainType.Pasture, 4);
            AddCopies(terrains, TerrainType.Fields, 4);
            AddCopies(terrains, TerrainType.Mountains, 3);
            AddCopies(terrains, TerrainType.Desert, 1);
            // Total: 19 tiles

            Shuffle(terrains, rng);
            return terrains;
        }

        private static List<int> NumbersFor(List<TerrainType> terrains, Random rng)
        {
            var tokens = new List<int>(StandardNumbers);   // copy: the shuffle must not change the static array
            Shuffle(tokens, rng);

            var numbers = new List<int>();
            int next = 0;
            foreach (TerrainType terrain in terrains)
            {
                if (terrain == TerrainType.Desert)
                {
                    numbers.Add(Tile.NoNumber);
                    continue;
                }

                numbers.Add(tokens[next]);
                next++;
            }

            return numbers;
        }

        private static Dictionary<EdgeCoord, PortType> PortsAlongTheCoast(BoardGraph shape, Random rng)
        {
            var ports = new List<PortType>();
            AddCopies(ports, PortType.Generic, 4);
            ports.Add(PortType.Wood);
            ports.Add(PortType.Brick);
            ports.Add(PortType.Wool);
            ports.Add(PortType.Grain);
            ports.Add(PortType.Ore);
            Shuffle(ports, rng);

            IReadOnlyList<Edge> coast = shape.CoastInOrder;
            int position = rng.Next(coast.Count);   // random start, so ports are not always in the same place

            var result = new Dictionary<EdgeCoord, PortType>();
            for (int k = 0; k < ports.Count; k++)
            {
                result[coast[position % coast.Count].Coord] = ports[k];
                position += 1 + PortGaps[k];   // the port side plus the free sides after it
            }

            return result;
        }

        private static void AddCopies<T>(List<T> list, T item, int count)
        {
            for (int i = 0; i < count; i++)
            {
                list.Add(item);
            }
        }

        private static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
