using System.Collections.Generic;
using System.Linq;
using Chatan.Board;
using NUnit.Framework;
using UnityEngine;

namespace Chatan.Tests
{
    /// <summary>Unit tests for <see cref="HexLayout"/>: hex, corner and side positions in the scene.</summary>
    public class HexLayoutTests
    {
        private const float Size = 1f;
        private const float Tolerance = 0.0001f;
        private static readonly float Sqrt3 = Mathf.Sqrt(3f);

        private BoardGraph _board;

        [SetUp]
        public void BuildStandardBoard()
        {
            _board = new BoardGraph(HexCoord.Range(new HexCoord(0, 0), 2));
        }

        private static void AssertSamePoint(Vector3 expected, Vector3 actual, string message = "")
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance, $"x {message}");
            Assert.AreEqual(expected.y, actual.y, Tolerance, $"y {message}");
            Assert.AreEqual(expected.z, actual.z, Tolerance, $"z {message}");
        }

        private Vector3 VertexPosition(int vertexId) =>
            HexLayout.CornerToWorld(_board.Vertices[vertexId].Coord, Size);

        [Test]
        public void Origin_IsAtTheSceneOrigin()
        {
            AssertSamePoint(Vector3.zero, HexLayout.HexToWorld(new HexCoord(0, 0), Size));
        }

        [Test]
        public void EastNeighbour_IsToTheRight()
        {
            AssertSamePoint(new Vector3(Sqrt3, 0f, 0f), HexLayout.HexToWorld(new HexCoord(1, 0), Size));
        }

        [Test]
        public void SouthEastNeighbour_IsBelowAndHalfAHexToTheRight()
        {
            // R grows towards the south, but Unity's Y grows upwards.
            AssertSamePoint(new Vector3(Sqrt3 / 2f, -1.5f, 0f), HexLayout.HexToWorld(new HexCoord(0, 1), Size));
        }

        [Test]
        public void NorthWestNeighbour_IsAboveAndHalfAHexToTheLeft()
        {
            AssertSamePoint(new Vector3(-Sqrt3 / 2f, 1.5f, 0f), HexLayout.HexToWorld(new HexCoord(0, -1), Size));
        }

        [Test]
        public void AllSixNeighbours_AreAtTheSameDistance()
        {
            var centre = new HexCoord(1, -1);
            Vector3 c = HexLayout.HexToWorld(centre, Size);

            foreach (HexCoord neighbour in centre.Neighbours())
            {
                float distance = Vector3.Distance(c, HexLayout.HexToWorld(neighbour, Size));
                Assert.AreEqual(Sqrt3 * Size, distance, Tolerance, $"{neighbour}");
            }
        }

        [Test]
        public void Positions_ScaleWithSize()
        {
            var hex = new HexCoord(2, -1);
            Vector3 small = HexLayout.HexToWorld(hex, 1f);
            Vector3 big = HexLayout.HexToWorld(hex, 3f);

            AssertSamePoint(small * 3f, big);
        }

        [Test]
        public void EveryCorner_IsOneSizeAwayFromTheCentreOfEveryTileItTouches()
        {
            // The sign check: a shared corner seen from its two or three hexes must land on the same point.
            foreach (Vertex vertex in _board.Vertices)
            {
                Vector3 corner = VertexPosition(vertex.Id);
                foreach (int tileId in vertex.TileIds)
                {
                    Vector3 centre = HexLayout.HexToWorld(_board.Tiles[tileId].Coord, Size);
                    Assert.AreEqual(Size, Vector3.Distance(corner, centre), Tolerance, $"{vertex} and {_board.Tiles[tileId]}");
                }
            }
        }

        [Test]
        public void ConsecutiveCornersOfATile_AreOneSizeApart()
        {
            // In a regular hexagon the side is as long as the radius.
            foreach (Tile tile in _board.Tiles)
            {
                for (int i = 0; i < tile.VertexIds.Count; i++)
                {
                    Vector3 a = VertexPosition(tile.VertexIds[i]);
                    Vector3 b = VertexPosition(tile.VertexIds[(i + 1) % tile.VertexIds.Count]);
                    Assert.AreEqual(Size, Vector3.Distance(a, b), Tolerance, $"{tile} corner {i}");
                }
            }
        }

        [Test]
        public void EveryVertex_HasItsOwnPosition()
        {
            var seen = new List<Vector3>();
            foreach (Vertex vertex in _board.Vertices)
            {
                Vector3 position = VertexPosition(vertex.Id);
                Assert.IsFalse(seen.Any(p => Vector3.Distance(p, position) < Tolerance), $"{vertex} overlaps another vertex");
                seen.Add(position);
            }
        }

        [Test]
        public void SideToWorld_IsHalfwayBetweenTheCorners()
        {
            var a = new Vector3(1f, 2f, 0f);
            var b = new Vector3(3f, -2f, 0f);

            AssertSamePoint(new Vector3(2f, 0f, 0f), HexLayout.SideToWorld(a, b));
        }

        [Test]
        public void EveryRoad_IsOnTheBorderOfItsTiles()
        {
            // The middle of a hexagon side is (√3/2)·size from the centre.
            foreach (Edge edge in _board.Edges)
            {
                Vector3 road = HexLayout.SideToWorld(VertexPosition(edge.VertexA), VertexPosition(edge.VertexB));
                foreach (int tileId in edge.TileIds)
                {
                    Vector3 centre = HexLayout.HexToWorld(_board.Tiles[tileId].Coord, Size);
                    Assert.AreEqual(Sqrt3 / 2f * Size, Vector3.Distance(road, centre), Tolerance, $"{edge}");
                }
            }
        }

        [Test]
        public void TheWholeBoard_FitsInTheSandboxCamera()
        {
            // Camera at (0, 1, -10), 60° vertical field of view: about ±5.7 high at Z = 0.
            foreach (Vertex vertex in _board.Vertices)
            {
                Vector3 p = VertexPosition(vertex.Id);
                Assert.That(Mathf.Abs(p.y), Is.LessThan(5f), $"{vertex}");
                Assert.That(Mathf.Abs(p.x), Is.LessThan(5f), $"{vertex}");
            }
        }
    }
}
