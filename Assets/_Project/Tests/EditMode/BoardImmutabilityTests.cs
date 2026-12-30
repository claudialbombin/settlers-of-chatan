using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Chatan.Board;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>
    /// Checks that the board cannot be changed once built, and that <see cref="BoardLayout"/>
    /// reaches the right pieces.
    /// </summary>
    public class BoardImmutabilityTests
    {
        private static readonly List<HexCoord> StandardHexes = HexCoord.Range(new HexCoord(0, 0), 2);

        [TestCase(typeof(BoardGraph))]
        [TestCase(typeof(Tile))]
        [TestCase(typeof(Vertex))]
        [TestCase(typeof(Edge))]
        [TestCase(typeof(BoardLayout))]
        public void BoardTypes_HaveNoPublicSettersOrWritableFields(Type type)
        {
            IEnumerable<string> setters = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.SetMethod != null && p.SetMethod.IsPublic)
                .Select(p => p.Name);

            IEnumerable<string> fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => !f.IsInitOnly)
                .Select(f => f.Name);

            CollectionAssert.IsEmpty(setters, $"{type.Name} has public setters");
            CollectionAssert.IsEmpty(fields, $"{type.Name} has writable public fields");
        }

        [Test]
        public void BoardLists_CannotBeChangedByCastingThem()
        {
            var board = new BoardGraph(StandardHexes);

            Assert.IsNotInstanceOf<List<Tile>>(board.Tiles);
            Assert.IsNotInstanceOf<Tile[]>(board.Tiles);
            Assert.IsNotInstanceOf<List<int>>(board.Vertices[0].EdgeIds);
            Assert.IsNotInstanceOf<int[]>(board.Vertices[0].EdgeIds);
        }

        [Test]
        public void ChangingTheListPassedToAPiece_DoesNotChangeThePiece()
        {
            var vertexIds = new List<int> { 0, 1, 2, 3, 4, 5 };
            var tile = new Tile(0, new HexCoord(0, 0), TerrainType.Forest, 6, vertexIds);

            vertexIds.Clear();

            Assert.AreEqual(6, tile.VertexIds.Count);
        }

        [Test]
        public void Layout_ReachesTilesByIdAndPortsReachBothCorners()
        {
            var terrains = Enumerable.Repeat(TerrainType.Fields, StandardHexes.Count).ToList();
            var numbers = Enumerable.Repeat(9, StandardHexes.Count).ToList();
            terrains[4] = TerrainType.Desert;
            numbers[4] = Tile.NoNumber;

            EdgeCoord coastSide = new BoardGraph(StandardHexes).Edges.First(e => e.IsCoast).Coord;
            var ports = new Dictionary<EdgeCoord, PortType> { [coastSide] = PortType.Ore };

            var board = new BoardGraph(StandardHexes, new BoardLayout(terrains, numbers, ports));
            Edge portEdge = board.Edges.Single(e => e.Coord == coastSide);

            Assert.AreEqual(TerrainType.Desert, board.Tiles[4].Terrain);
            Assert.AreEqual(Tile.NoNumber, board.Tiles[4].Number);
            Assert.AreEqual(TerrainType.Fields, board.Tiles[0].Terrain);
            Assert.AreEqual(9, board.Tiles[0].Number);
            Assert.AreEqual(PortType.Ore, portEdge.Port);
            Assert.AreEqual(PortType.Ore, board.Vertices[portEdge.VertexA].Port);
            Assert.AreEqual(PortType.Ore, board.Vertices[portEdge.VertexB].Port);
            Assert.AreEqual(2, board.Vertices.Count(v => v.Port != PortType.None));
        }

        [Test]
        public void NoLayout_GivesABlankBoard()
        {
            var board = new BoardGraph(StandardHexes);

            Assert.IsTrue(board.Tiles.All(t => t.Terrain == TerrainType.Desert && t.Number == Tile.NoNumber));
            Assert.IsTrue(board.Edges.All(e => e.Port == PortType.None));
        }

        [Test]
        public void Layout_ForTheWrongNumberOfTiles_IsRejected()
        {
            BoardLayout tooSmall = BoardLayout.Blank(StandardHexes.Count - 1);

            Assert.Throws<ArgumentException>(() => new BoardGraph(StandardHexes, tooSmall));
        }

        [Test]
        public void Layout_WithDifferentTerrainAndNumberCounts_IsRejected()
        {
            Assert.Throws<ArgumentException>(() =>
                new BoardLayout(new[] { TerrainType.Forest, TerrainType.Hills }, new[] { 6 }));
        }

        [Test]
        public void Layout_WithAPortOnAMissingEdge_IsRejected()
        {
            BoardLayout blank = BoardLayout.Blank(StandardHexes.Count);
            var layout = new BoardLayout(blank.Terrains, blank.Numbers, new Dictionary<EdgeCoord, PortType> { [new EdgeCoord(new HexCoord(10, 10), EdgeSide.East)] = PortType.Generic });

            Assert.Throws<ArgumentException>(() => new BoardGraph(StandardHexes, layout));
        }

        [Test]
        public void IsCoast_IsTrueForTheThirtyOuterSides()
        {
            var board = new BoardGraph(StandardHexes);

            Assert.AreEqual(30, board.Edges.Count(e => e.IsCoast));
        }
    }
}
