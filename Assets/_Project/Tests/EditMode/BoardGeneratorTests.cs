using System.Linq;
using Chatan.Board;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Unit tests for <see cref="BoardGenerator"/>.</summary>
    public class BoardGeneratorTests
    {
        // A few fixed seeds, so every run checks the same boards.
        private static readonly int[] Seeds = { 1, 7, 42, 1234, 99999 };

        [Test]
        public void Generate_BuildsTheStandardShape()
        {
            BoardGraph board = BoardGenerator.Generate(42);

            Assert.AreEqual(19, board.Tiles.Count);
            Assert.AreEqual(54, board.Vertices.Count);
            Assert.AreEqual(72, board.Edges.Count);
        }

        [TestCase(TerrainType.Forest, 4)]
        [TestCase(TerrainType.Hills, 3)]
        [TestCase(TerrainType.Pasture, 4)]
        [TestCase(TerrainType.Fields, 4)]
        [TestCase(TerrainType.Mountains, 3)]
        [TestCase(TerrainType.Desert, 1)]
        public void Generate_UsesTheStandardTerrainCounts(TerrainType terrain, int expected)
        {
            foreach (int seed in Seeds)
            {
                BoardGraph board = BoardGenerator.Generate(seed);

                Assert.AreEqual(expected, board.Tiles.Count(t => t.Terrain == terrain), $"seed {seed}");
            }
        }

        [Test]
        public void Generate_PutsTheRobberOnTheDesert()
        {
            foreach (int seed in Seeds)
            {
                BoardGraph board = BoardGenerator.Generate(seed);
                Tile robberTile = board.Tiles[board.RobberTileId];

                Assert.AreEqual(TerrainType.Desert, robberTile.Terrain,
                    $"seed {seed}: robber on {robberTile} ({robberTile.Terrain})");
            }
        }

        [Test]
        public void Generate_SameSeed_GivesTheSameBoard()
        {
            BoardGraph first = BoardGenerator.Generate(42);
            BoardGraph second = BoardGenerator.Generate(42);

            CollectionAssert.AreEqual(
                first.Tiles.Select(t => t.Terrain).ToList(),
                second.Tiles.Select(t => t.Terrain).ToList());
            Assert.AreEqual(first.RobberTileId, second.RobberTileId);
        }

        [Test]
        public void Generate_DifferentSeeds_GiveDifferentBoards()
        {
            var layouts = Seeds
                .Select(seed => string.Join(",", BoardGenerator.Generate(seed).Tiles.Select(t => t.Terrain)))
                .Distinct()
                .Count();

            Assert.Greater(layouts, 1, "every seed produced the same terrain layout: the shuffle does nothing");
        }
    }
}
