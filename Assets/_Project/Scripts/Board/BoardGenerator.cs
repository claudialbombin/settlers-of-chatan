using System;
using System.Collections.Generic;
using System.Linq;

namespace Chatan.Board
{
    public static class BoardGenerator
    {
        public const int StandardRadius = 2;

        public static BoardGraph Generate(int seed)
        {
            var rng = new Random(seed);
            var board = new BoardGraph(HexCoord.Range(new HexCoord(0, 0), StandardRadius));

            AssignTerrains(board, rng);
            AssignNumbers(board, rng);
            AssignPorts(board, rng);
            return board;
        }

        private static void AssignTerrains(BoardGraph board, Random rng)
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

            for (int i = 0; i < board.Tiles.Count; i++)
            {
                board.Tiles[i].Terrain = terrains[i];

                if (terrains[i] == TerrainType.Desert)
                {
                    board.RobberTileId = i;
                }
            }
        }
        private static readonly int[] StandardNumbers =
        {
            2, 3, 3, 4, 4, 5, 5, 6, 6, 8, 8, 9, 9, 10, 10, 11, 11, 12
        };

        private static void AssignNumbers(BoardGraph board, Random rng)
        {
            var numbers = new List<int>(StandardNumbers);  // copy so shuffle does not affect all instances
            Shuffle(numbers, rng);

            int next = 0;
            foreach (Tile tile in board.Tiles)
            {
                if (tile.Terrain==TerrainType.Desert)
                {
                    continue;
                }

                tile.Number = numbers[next];
                next++;
            }
        }
        // Coast sides left free between two ports, going around the island.
        private static readonly int[] PortGaps = { 3, 2, 2, 3, 2, 2, 3, 2, 2 };

        private static bool IsCoast(Edge edge) => edge.TileIds.Count == 1; 

        private static List<int> CoastInOrder(BoardGraph board)
        {
            var coast = new List<int>();

            Edge current = board.Edges.First(IsCoast);
            int startVertex = current.VertexA;
            int at = current.VertexB;
            coast.Add(current.Id);

            while (at != startVertex)
            {
                // The only other coast side at this corner: coast corners have exactly two.
                int cameFrom = current.Id;
                int nextId = board.Vertices[at].EdgeIds.First(id => id != cameFrom && IsCoast(board.Edges[id]));

                current = board.Edges[nextId];
                at = current.OtherVertex(at);   // walk to the far end of the new side
                coast.Add(current.Id);
            }

            return coast;
        }

        private static void AssignPorts(BoardGraph board, Random rng)
        {
            var ports = new List<PortType>();
            AddCopies(ports, PortType.Generic, 4);
            ports.Add(PortType.Wood);
            ports.Add(PortType.Brick);
            ports.Add(PortType.Wool);
            ports.Add(PortType.Grain);
            ports.Add(PortType.Ore);
            Shuffle(ports, rng);

            List<int> coast = CoastInOrder(board);
            int position = rng.Next(coast.Count);   // random start, so ports are not always in the same place

            for (int k = 0; k < ports.Count; k++)
            {
                Edge edge = board.Edges[coast[position % coast.Count]];   // % wraps around the ring

                // The edge is the source of truth; both ends get a copy for the trade rule.
                edge.Port = ports[k];
                board.Vertices[edge.VertexA].Port = ports[k];
                board.Vertices[edge.VertexB].Port = ports[k];

                position += 1 + PortGaps[k];   // the port side plus the free sides after it
            }
        }
        private static void AddCopies<T>(List<T> list, T item, int count)
        {
            for (int i=0; i < count; i++)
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