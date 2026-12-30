using System;
using System.Collections.Generic;
using System.Linq;
using Chatan.Board;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Unit tests for port placement and coast queries in <see cref="BoardGraph"/> and <see cref="BoardLayout"/>.</summary>
    public class BoardPortAndCoastTests
    {
        private static readonly List<HexCoord> StandardHexes = HexCoord.Range(new HexCoord(0, 0), 2);

        private static readonly int[] Seeds = { 1, 7, 42, 1234, 99999 };

        // All deserts, no numbers, and the given ports.
        private static BoardLayout LayoutWithPorts(int tileCount, IDictionary<EdgeCoord, PortType> ports)
        {
            return new BoardLayout(
                Enumerable.Repeat(TerrainType.Desert, tileCount),
                Enumerable.Repeat(Tile.NoNumber, tileCount),
                ports);
        }

        private static IReadOnlyList<Edge> StandardCoast() => new BoardGraph(StandardHexes).CoastInOrder;

        private static int SharedVertexCount(Edge a, Edge b)
        {
            return new[] { a.VertexA, a.VertexB }.Intersect(new[] { b.VertexA, b.VertexB }).Count();
        }

        [Test]
        public void CoastInOrder_StandardBoard_Has30DistinctCoastEdges()
        {
            IReadOnlyList<Edge> coast = StandardCoast();

            Assert.AreEqual(30, coast.Count);
            Assert.That(coast.All(e => e.IsCoast));
            Assert.AreEqual(30, coast.Select(e => e.Id).Distinct().Count());
        }

        [Test]
        public void CoastInOrder_StandardBoard_IsAClosedWalk()
        {
            IReadOnlyList<Edge> coast = StandardCoast();

            for (int i = 0; i < coast.Count; i++)
            {
                Edge current = coast[i];
                Edge next = coast[(i + 1) % coast.Count];

                Assert.AreEqual(1, SharedVertexCount(current, next), $"{current} and {next}");
            }
        }

        [Test]
        public void CoastInOrder_SingleHex_HasSixEdges()
        {
            var board = new BoardGraph(HexCoord.Range(new HexCoord(0, 0), 0));

            Assert.AreEqual(6, board.CoastInOrder.Count);
        }

        [Test]
        public void DesertTileId_GeneratedBoard_PointsToTheDesert()
        {
            foreach (int seed in Seeds)
            {
                BoardGraph board = BoardGenerator.Generate(seed);

                Assert.AreEqual(TerrainType.Desert, board.Tiles[board.DesertTileId].Terrain, $"seed {seed}");
            }
        }

        [Test]
        public void DesertTileId_BlankBoard_IsTheFirstTile()
        {
            var board = new BoardGraph(StandardHexes);

            Assert.AreEqual(0, board.DesertTileId);
        }

        [Test]
        public void DesertTileId_NoDesert_IsNoTile()
        {
            var layout = new BoardLayout(
                Enumerable.Repeat(TerrainType.Forest, StandardHexes.Count),
                Enumerable.Repeat(5, StandardHexes.Count));

            var board = new BoardGraph(StandardHexes, layout);

            Assert.AreEqual(BoardGraph.NoTile, board.DesertTileId);
        }

        [Test]
        public void Constructor_PortOffTheBoard_Throws()
        {
            var ports = new Dictionary<EdgeCoord, PortType>
            {
                [new EdgeCoord(new HexCoord(10, 10), EdgeSide.East)] = PortType.Generic
            };

            Assert.Throws<ArgumentException>(
                () => new BoardGraph(StandardHexes, LayoutWithPorts(StandardHexes.Count, ports)));
        }

        // On a single hex every side is coast, so an off-board port cannot be caught by the coast check instead.
        [Test]
        public void Constructor_PortOffASingleHexBoard_Throws()
        {
            List<HexCoord> singleHex = HexCoord.Range(new HexCoord(0, 0), 0);
            var ports = new Dictionary<EdgeCoord, PortType>
            {
                [new EdgeCoord(new HexCoord(10, 10), EdgeSide.East)] = PortType.Generic
            };

            Assert.Throws<ArgumentException>(
                () => new BoardGraph(singleHex, LayoutWithPorts(singleHex.Count, ports)));
        }

        [Test]
        public void Constructor_PortOnInlandSide_Throws()
        {
            var inland = new EdgeCoord(new HexCoord(0, 0), EdgeSide.East);
            Assert.AreEqual(2, new BoardGraph(StandardHexes).Edges.Single(e => e.Coord == inland).TileIds.Count);

            var ports = new Dictionary<EdgeCoord, PortType> { [inland] = PortType.Generic };

            Assert.Throws<ArgumentException>(
                () => new BoardGraph(StandardHexes, LayoutWithPorts(StandardHexes.Count, ports)));
        }

        [Test]
        public void Constructor_PortsOnAdjacentCoastSides_Throws()
        {
            IReadOnlyList<Edge> coast = StandardCoast();
            var ports = new Dictionary<EdgeCoord, PortType>
            {
                [coast[0].Coord] = PortType.Generic,
                [coast[1].Coord] = PortType.Wood
            };

            Assert.Throws<ArgumentException>(
                () => new BoardGraph(StandardHexes, LayoutWithPorts(StandardHexes.Count, ports)));
        }

        [Test]
        public void Constructor_PortsWithOneFreeSideBetween_AreAccepted()
        {
            IReadOnlyList<Edge> coast = StandardCoast();
            var ports = new Dictionary<EdgeCoord, PortType>
            {
                [coast[0].Coord] = PortType.Generic,
                [coast[2].Coord] = PortType.Wood
            };

            var board = new BoardGraph(StandardHexes, LayoutWithPorts(StandardHexes.Count, ports));

            Assert.AreEqual(2, board.Edges.Count(e => e.Port != PortType.None));
            Assert.AreEqual(4, board.Vertices.Count(v => v.Port != PortType.None));
        }

        [Test]
        public void Constructor_PortByCoord_LandsOnTheSameSideWhateverTheTileOrder()
        {
            EdgeCoord side = StandardCoast()[0].Coord;
            var ports = new Dictionary<EdgeCoord, PortType> { [side] = PortType.Ore };
            var reversed = Enumerable.Reverse(StandardHexes).ToList();

            foreach (List<HexCoord> hexes in new[] { StandardHexes, reversed })
            {
                var board = new BoardGraph(hexes, LayoutWithPorts(hexes.Count, ports));
                Edge edge = board.Edges.Single(e => e.Coord == side);

                Assert.AreEqual(PortType.Ore, edge.Port);
                Assert.AreEqual(PortType.Ore, board.Vertices[edge.VertexA].Port);
                Assert.AreEqual(PortType.Ore, board.Vertices[edge.VertexB].Port);
                Assert.AreEqual(1, board.Edges.Count(e => e.Port != PortType.None));
            }
        }

        [Test]
        public void PortOf_SideWithoutPort_ReturnsNone()
        {
            IReadOnlyList<Edge> coast = StandardCoast();
            var layout = LayoutWithPorts(StandardHexes.Count,
                new Dictionary<EdgeCoord, PortType> { [coast[0].Coord] = PortType.Grain });

            Assert.AreEqual(PortType.Grain, layout.PortOf(coast[0].Coord));
            Assert.AreEqual(PortType.None, layout.PortOf(coast[5].Coord));
        }

        [Test]
        public void Generate_NinePortEdges_AllInCoastInOrder()
        {
            foreach (int seed in Seeds)
            {
                BoardGraph board = BoardGenerator.Generate(seed);
                var coastIds = new HashSet<int>(board.CoastInOrder.Select(e => e.Id));
                var portEdges = board.Edges.Where(e => e.Port != PortType.None).ToList();

                Assert.AreEqual(9, portEdges.Count, $"seed {seed}");
                Assert.That(portEdges.All(e => coastIds.Contains(e.Id)), $"seed {seed}");
            }
        }
    }
}
