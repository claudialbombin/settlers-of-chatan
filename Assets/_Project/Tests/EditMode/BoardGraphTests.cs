using System.Linq;
using Chatan.Board;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Unit tests for <see cref="BoardGraph"/>.</summary>
    public class BoardGraphTests
    {
        private BoardGraph _board;

        [SetUp]
        public void SetUp()
        {
            // The 19 hexagons of the standard board.
            _board = new BoardGraph(HexCoord.Range(new HexCoord(0, 0), 2));
        }

        private Tile TileAt(int q, int r) => _board.Tiles.Find(t => t.Coord == new HexCoord(q, r));

        [Test]
        public void StandardBoard_Has19TilesAnd54Vertices()
        {
            Assert.AreEqual(19, _board.Tiles.Count);
            Assert.AreEqual(54, _board.Vertices.Count);
        }

        [Test]
        public void Ids_AreTheIndexInTheirList()
        {
            for (int i = 0; i < _board.Tiles.Count; i++)
            {
                Assert.AreEqual(i, _board.Tiles[i].Id);
            }

            for (int i = 0; i < _board.Vertices.Count; i++)
            {
                Assert.AreEqual(i, _board.Vertices[i].Id);
            }
        }

        [Test]
        public void EveryTile_HasSixDistinctVertices()
        {
            foreach (Tile tile in _board.Tiles)
            {
                Assert.AreEqual(6, tile.VertexIds.Count, tile.ToString());
                Assert.AreEqual(6, tile.VertexIds.Distinct().Count(), tile.ToString());
            }
        }

        [Test]
        public void TileVertexRelation_GoesBothWays()
        {
            foreach (Tile tile in _board.Tiles)
            {
                foreach (int vertexId in tile.VertexIds)
                {
                    CollectionAssert.Contains(_board.Vertices[vertexId].TileIds, tile.Id,
                        $"{_board.Vertices[vertexId]} should list {tile}");
                }
            }

            foreach (Vertex vertex in _board.Vertices)
            {
                foreach (int tileId in vertex.TileIds)
                {
                    CollectionAssert.Contains(_board.Tiles[tileId].VertexIds, vertex.Id,
                        $"{_board.Tiles[tileId]} should list {vertex}");
                }
            }
        }

        [Test]
        public void TileVertexIds_FollowTheCornersOrder()
        {
            Tile centre = TileAt(0, 0);
            VertexCoord[] corners = centre.Coord.Corners();

            for (int i = 0; i < corners.Length; i++)
            {
                Assert.AreEqual(corners[i], _board.Vertices[centre.VertexIds[i]].Coord);
            }
        }

        [Test]
        public void SharedCorner_GetsOneIdFromAllThreeTiles()
        {
            // NE corner of (0,0) = NW corner of (1,0) = S corner of (1,-1).
            int fromCentre = TileAt(0, 0).VertexIds[1];
            int fromEast = TileAt(1, 0).VertexIds[5];
            int fromNorthEast = TileAt(1, -1).VertexIds[3];

            Assert.AreEqual(fromCentre, fromEast);
            Assert.AreEqual(fromCentre, fromNorthEast);
            Assert.AreEqual(3, _board.Vertices[fromCentre].TileIds.Count);
        }

        [Test]
        public void Vertices_TouchOneTwoOrThreeTiles_InTheStandardProportions()
        {
            // 18 on the coast touching one tile, 12 on the coast touching two, 24 inland touching three.
            Assert.AreEqual(18, _board.Vertices.Count(v => v.TileIds.Count == 1));
            Assert.AreEqual(12, _board.Vertices.Count(v => v.TileIds.Count == 2));
            Assert.AreEqual(24, _board.Vertices.Count(v => v.TileIds.Count == 3));
        }

        [Test]
        public void StandardBoard_Has72Edges_WithIdsAsTheirIndex()
        {
            Assert.AreEqual(72, _board.Edges.Count);

            for (int i = 0; i < _board.Edges.Count; i++)
            {
                Assert.AreEqual(i, _board.Edges[i].Id);
            }
        }

        [Test]
        public void EveryTile_HasSixDistinctEdges_AndTheRelationGoesBothWays()
        {
            foreach (Tile tile in _board.Tiles)
            {
                Assert.AreEqual(6, tile.EdgeIds.Distinct().Count(), tile.ToString());

                foreach (int edgeId in tile.EdgeIds)
                {
                    CollectionAssert.Contains(_board.Edges[edgeId].TileIds, tile.Id);
                }
            }
        }

        [Test]
        public void Edges_SeparateOneOrTwoTiles_InTheStandardProportions()
        {
            // 30 sides on the coast, 42 between two land tiles.
            Assert.AreEqual(30, _board.Edges.Count(e => e.TileIds.Count == 1));
            Assert.AreEqual(42, _board.Edges.Count(e => e.TileIds.Count == 2));
        }

        [Test]
        public void EveryEdge_JoinsTwoDifferentCornersOfEachTileItTouches()
        {
            foreach (Edge edge in _board.Edges)
            {
                Assert.AreNotEqual(edge.VertexA, edge.VertexB, edge.ToString());

                foreach (int tileId in edge.TileIds)
                {
                    CollectionAssert.Contains(_board.Tiles[tileId].VertexIds, edge.VertexA);
                    CollectionAssert.Contains(_board.Tiles[tileId].VertexIds, edge.VertexB);
                }
            }
        }

        [Test]
        public void EdgeEnds_KnowTheirEdge()
        {
            foreach (Edge edge in _board.Edges)
            {
                CollectionAssert.Contains(_board.Vertices[edge.VertexA].EdgeIds, edge.Id);
                CollectionAssert.Contains(_board.Vertices[edge.VertexB].EdgeIds, edge.Id);
            }
        }

        [Test]
        public void SharedEdges_AreNotListedTwiceByTheirVertices()
        {
            foreach (Vertex vertex in _board.Vertices)
            {
                Assert.AreEqual(vertex.EdgeIds.Count, vertex.EdgeIds.Distinct().Count(), $"{vertex} repeats an edge");
                Assert.AreEqual(vertex.NeighbourVertexIds.Count, vertex.NeighbourVertexIds.Distinct().Count(), $"{vertex} repeats a neighbour");
            }
        }

        [Test]
        public void Vertices_HaveTwoOrThreeRoads_InTheStandardProportions()
        {
            // The 18 coast corners touching one tile have 2 roads; the other 36 have 3.
            Assert.AreEqual(18, _board.Vertices.Count(v => v.EdgeIds.Count == 2));
            Assert.AreEqual(36, _board.Vertices.Count(v => v.EdgeIds.Count == 3));
        }

        [Test]
        public void Neighbours_AreTheOtherEndOfEachRoad_AndAreMutual()
        {
            foreach (Vertex vertex in _board.Vertices)
            {
                var otherEnds = vertex.EdgeIds.Select(e => _board.Edges[e].OtherVertex(vertex.Id)).ToList();

                CollectionAssert.AreEquivalent(otherEnds, vertex.NeighbourVertexIds, vertex.ToString());

                foreach (int neighbourId in vertex.NeighbourVertexIds)
                {
                    CollectionAssert.Contains(_board.Vertices[neighbourId].NeighbourVertexIds, vertex.Id);
                }
            }
        }

        [Test]
        public void OtherVertex_ReturnsTheOppositeEnd()
        {
            Edge edge = _board.Edges[0];

            Assert.AreEqual(edge.VertexB, edge.OtherVertex(edge.VertexA));
            Assert.AreEqual(edge.VertexA, edge.OtherVertex(edge.VertexB));
        }

        [Test]
        public void SeaCorner_OnlyListsTheTilesThatExist()
        {
            // NE corner of (2,-2), the top-right tile: the other two hexes touching it are sea.
            Vertex corner = _board.Vertices[TileAt(2, -2).VertexIds[1]];

            Assert.AreEqual(1, corner.TileIds.Count);
            Assert.AreEqual(TileAt(2, -2).Id, corner.TileIds[0]);
        }
    }
}
