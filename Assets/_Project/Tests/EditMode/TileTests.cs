using System;
using System.Linq;
using Chatan.Board;
using Chatan.Core;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Unit tests for <see cref="Tile"/> and <see cref="TerrainType"/>.</summary>
    public class TileTests
    {
        [TestCase(TerrainType.Forest, ResourceType.Wood)]
        [TestCase(TerrainType.Hills, ResourceType.Brick)]
        [TestCase(TerrainType.Pasture, ResourceType.Wool)]
        [TestCase(TerrainType.Fields, ResourceType.Grain)]
        [TestCase(TerrainType.Mountains, ResourceType.Ore)]
        public void ProducingTerrains_GiveTheirResource(TerrainType terrain, ResourceType expected)
        {
            var tile = new Tile(0, new HexCoord(0, 0), terrain);

            Assert.AreEqual(expected, tile.Resource);
        }

        [Test]
        public void Desert_ProducesNothing()
        {
            var tile = new Tile(0, new HexCoord(0, 0), TerrainType.Desert);

            Assert.IsNull(tile.Resource);
        }

        [Test]
        public void EveryResource_IsProducedByExactlyOneTerrain()
        {
            var produced = Enum.GetValues(typeof(TerrainType))
                .Cast<TerrainType>()
                .Select(t => new Tile(0, new HexCoord(0, 0), t).Resource)
                .Where(r => r.HasValue)
                .Select(r => r.Value)
                .ToList();

            CollectionAssert.AreEquivalent(ResourceBundle.AllTypes, produced);
        }

        [Test]
        public void TileWithoutANumber_HasNoNumber()
        {
            var tile = new Tile(3, new HexCoord(1, -1), TerrainType.Forest);

            Assert.AreEqual(Tile.NoNumber, tile.Number);
        }

        [Test]
        public void NoNumber_IsNeverADiceRoll()
        {
            // Two dice add up to 2..12, so a tile without a number never produces.
            Assert.That(Tile.NoNumber, Is.LessThan(2).Or.GreaterThan(12));
        }

        [Test]
        public void Desert_IsTheLastTerrain()
        {
            // Unity serializes enums by number: new terrains must go before it, never in between.
            TerrainType last = Enum.GetValues(typeof(TerrainType)).Cast<TerrainType>().Max();

            Assert.AreEqual(TerrainType.Desert, last);
        }
    }
}
