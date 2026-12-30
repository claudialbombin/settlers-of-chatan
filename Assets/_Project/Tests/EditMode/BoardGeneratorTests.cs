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
            CollectionAssert.AreEqual(
                first.Tiles.Select(t => t.Number).ToList(),
                second.Tiles.Select(t => t.Number).ToList());
            Assert.AreEqual(first.RobberTileId, second.RobberTileId);
        }

        [Test]
        public void Generate_DesertHasNoNumber()
        {
            foreach (int seed in Seeds)
            {
                BoardGraph board = BoardGenerator.Generate(seed);
                Tile desert = board.Tiles.Single(t => t.Terrain == TerrainType.Desert);

                Assert.AreEqual(Tile.NoNumber, desert.Number, $"seed {seed}");
            }
        }

        [Test]
        public void Generate_EveryOtherTileHasADiceNumberButSeven()
        {
            foreach (int seed in Seeds)
            {
                BoardGraph board = BoardGenerator.Generate(seed);

                foreach (Tile tile in board.Tiles.Where(t => t.Terrain != TerrainType.Desert))
                {
                    Assert.That(tile.Number, Is.InRange(2, 12), $"seed {seed}: {tile} has number {tile.Number}");
                    Assert.AreNotEqual(7, tile.Number, $"seed {seed}: {tile}");
                }
            }
        }

        [Test]
        public void Generate_UsesExactlyTheStandardTokens()
        {
            int[] expected = { 2, 3, 3, 4, 4, 5, 5, 6, 6, 8, 8, 9, 9, 10, 10, 11, 11, 12 };

            foreach (int seed in Seeds)
            {
                BoardGraph board = BoardGenerator.Generate(seed);
                var used = board.Tiles.Where(t => t.Terrain != TerrainType.Desert).Select(t => t.Number).ToList();

                CollectionAssert.AreEquivalent(expected, used, $"seed {seed}");
            }
        }

        [Test]
        public void Generate_DifferentSeeds_PlaceTheNumbersDifferently()
        {
            var layouts = Seeds
                .Select(seed => string.Join(",", BoardGenerator.Generate(seed).Tiles.Select(t => t.Number)))
                .Distinct()
                .Count();

            Assert.Greater(layouts, 1, "every seed produced the same numbers: they are not shuffled");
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
