using System;
using System.Collections.Generic;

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

            // AssignPorts(board, rng);     -> parte 3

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