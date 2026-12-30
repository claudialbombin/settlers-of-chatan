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
            // AssignNumbers(board, rng);   -> parte 2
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