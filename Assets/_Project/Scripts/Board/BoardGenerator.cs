using System;
using System.Collections.Generic;
using System.Linq;

namespace Chatan.Board
{
    /// <summary>
    /// Builds a random standard board (19 tiles, 18 number tokens, 9 ports) from a seed.
    /// </summary>
    /// <remarks>
    /// Reproducible, like <c>PersonalityAssigner</c>: the same seed always gives the same board,
    /// so a match that shows a bug can be replayed. One <see cref="Random"/> is shared by every
    /// step.
    /// </remarks>
    public static class BoardGenerator
    {
        /// <summary>Radius of the standard board around its centre hexagon.</summary>
        public const int StandardRadius = 2;

        private static readonly int[] StandardNumbers =
        {
            2, 3, 3, 4, 4, 5, 5, 6, 6, 8, 8, 9, 9, 10, 10, 11, 11, 12
        };

        // Coast sides left free between two ports, going around the island.
        private static readonly int[] PortGaps = { 3, 2, 2, 3, 2, 2, 3, 2, 2 };

        /// <summary>Generates the board for <paramref name="seed"/>.</summary>
        public static BoardGraph Generate(int seed)
        {
            var rng = new Random(seed);
            List<HexCoord> hexes = HexCoord.Range(new HexCoord(0, 0), StandardRadius);

            // First the bare shape: it says how many tiles there are and where the coast is.
            var shape = new BoardGraph(hexes);

            List<TerrainType> terrains = ShuffledTerrains(rng);
            List<int> numbers = NumbersFor(terrains, rng);
            Dictionary<int, PortType> ports = PortsAlongTheCoast(shape, rng);

            // Then the real board, born complete: nothing can change it afterwards.
            // Same hexes in the same order, so its ids are the same as the shape's.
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

        // One number per tile, in tile order: the desert gets none.
        private static List<int> NumbersFor(List<TerrainType> terrains, Random rng)
        {
            var tokens = new List<int>(StandardNumbers);   // copy so the shuffle does not change the static array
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

        // Edge id -> port, for 9 coast sides spread around the island.
        private static Dictionary<int, PortType> PortsAlongTheCoast(BoardGraph shape, Random rng)
        {
            var ports = new List<PortType>();
            AddCopies(ports, PortType.Generic, 4);
            ports.Add(PortType.Wood);
            ports.Add(PortType.Brick);
            ports.Add(PortType.Wool);
            ports.Add(PortType.Grain);
            ports.Add(PortType.Ore);
            Shuffle(ports, rng);

            List<int> coast = CoastInOrder(shape);
            int position = rng.Next(coast.Count);   // random start, so ports are not always in the same place

            var result = new Dictionary<int, PortType>();
            for (int k = 0; k < ports.Count; k++)
            {
                result[coast[position % coast.Count]] = ports[k];   // % wraps around the ring
                position += 1 + PortGaps[k];                        // the port side plus the free sides after it
            }

            return result;
        }

        // The 30 coast sides, one after another, as if walking along the beach.
        private static List<int> CoastInOrder(BoardGraph board)
        {
            var coast = new List<int>();

            Edge current = board.Edges.First(e => e.IsCoast);
            int startVertex = current.VertexA;
            int at = current.VertexB;
            coast.Add(current.Id);

            while (at != startVertex)
            {
                // The only other coast side at this corner: coast corners have exactly two.
                int cameFrom = current.Id;
                int nextId = board.Vertices[at].EdgeIds.First(id => id != cameFrom && board.Edges[id].IsCoast);

                current = board.Edges[nextId];
                at = current.OtherVertex(at);   // walk to the far end of the new side
                coast.Add(current.Id);
            }

            return coast;
        }

        private static void AddCopies<T>(List<T> list, T item, int count)
        {
            for (int i = 0; i < count; i++)
            {
                list.Add(item);
            }
        }

        // Fisher-Yates, as in PersonalityAssigner.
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
