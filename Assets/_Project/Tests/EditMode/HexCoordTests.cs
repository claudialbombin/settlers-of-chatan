using System.Collections.Generic;
using System.Linq;
using Chatan.Board;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Unit tests for <see cref="HexCoord"/>.</summary>
    public class HexCoordTests
    {
        private static readonly HexCoord Origin = new HexCoord(0, 0);

        [Test]
        public void Neighbours_AreSixDistinctHexesAtDistanceOne()
        {
            HexCoord[] neighbours = Origin.Neighbours();

            Assert.AreEqual(6, neighbours.Distinct().Count());
            Assert.IsTrue(neighbours.All(n => Origin.DistanceTo(n) == 1));
        }

        [TestCase(HexDirection.East, 1, 0)]
        [TestCase(HexDirection.NorthEast, 1, -1)]
        [TestCase(HexDirection.NorthWest, 0, -1)]
        [TestCase(HexDirection.West, -1, 0)]
        [TestCase(HexDirection.SouthWest, -1, 1)]
        [TestCase(HexDirection.SouthEast, 0, 1)]
        public void Neighbour_StepsInTheGivenDirection(HexDirection direction, int q, int r)
        {
            Assert.AreEqual(new HexCoord(q, r), Origin.Neighbour(direction));
        }

        [Test]
        public void Neighbour_IsTheSameStepFromAnyHex()
        {
            // The whole point of axial coordinates: no special case for odd or even rows.
            var somewhere = new HexCoord(3, -2);

            Assert.AreEqual(new HexCoord(4, -3), somewhere.Neighbour(HexDirection.NorthEast));
            Assert.AreEqual(new HexCoord(2, -1), somewhere.Neighbour(HexDirection.SouthWest));
        }

        [TestCase(HexDirection.East, HexDirection.West)]
        [TestCase(HexDirection.NorthEast, HexDirection.SouthWest)]
        [TestCase(HexDirection.NorthWest, HexDirection.SouthEast)]
        public void OppositeDirections_CancelOut(HexDirection there, HexDirection back)
        {
            Assert.AreEqual(Origin, Origin.Neighbour(there).Neighbour(back));
        }

        [TestCase(2, -1, 2)]
        [TestCase(-3, 3, 3)]
        [TestCase(1, 1, 2)]
        [TestCase(1, -1, 1)]
        public void DistanceTo_MatchesKnownValuesBothWays(int q, int r, int expected)
        {
            var other = new HexCoord(q, r);

            Assert.AreEqual(expected, Origin.DistanceTo(other));
            Assert.AreEqual(expected, other.DistanceTo(Origin));
        }

        [Test]
        public void DistanceTo_Self_IsZero()
        {
            var hex = new HexCoord(2, -1);

            Assert.AreEqual(0, hex.DistanceTo(hex));
        }

        [Test]
        public void CubeCoordinates_AlwaysAddUpToZero()
        {
            foreach (HexCoord hex in new[] { Origin, new HexCoord(2, -1), new HexCoord(-3, 3) })
            {
                Assert.AreEqual(0, hex.Q + hex.R + hex.S, hex.ToString());
            }
        }

        [Test]
        public void EqualCoordinates_AreEqualByValue()
        {
            var a = new HexCoord(1, -1);
            var b = new HexCoord(1, -1);

            Assert.IsTrue(a == b);
            Assert.IsFalse(a != b);
            Assert.IsTrue(a.Equals((object)b));
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        }

        [Test]
        public void EqualCoordinates_CollapseInAHashSet()
        {
            var set = new HashSet<HexCoord> { new HexCoord(1, -1), new HexCoord(1, -1) };

            Assert.AreEqual(1, set.Count);
        }

        [Test]
        public void EqualCoordinates_FindEachOtherAsDictionaryKeys()
        {
            var ids = new Dictionary<HexCoord, int> { [new HexCoord(2, -1)] = 7 };

            Assert.IsTrue(ids.ContainsKey(new HexCoord(2, -1)));
            Assert.AreEqual(7, ids[new HexCoord(2, -1)]);
        }

        [Test]
        public void ToString_ShowsBothCoordinates()
        {
            Assert.AreEqual("Hex(1, -1)", new HexCoord(1, -1).ToString());
        }

        [TestCase(0, 1)]
        [TestCase(1, 7)]
        [TestCase(2, 19)]
        [TestCase(3, 37)]
        public void Range_HasOnePlusSixTimesTheRingsCount(int radius, int expected)
        {
            List<HexCoord> hexes = HexCoord.Range(Origin, radius);

            Assert.AreEqual(expected, hexes.Count);
            Assert.AreEqual(expected, hexes.Distinct().Count(), "Range returned a hex twice");
        }

        [Test]
        public void Range_Radius2_KeepsOnlyHexesWithinTheRadius()
        {
            List<HexCoord> board = HexCoord.Range(Origin, 2);

            Assert.IsTrue(board.All(h => Origin.DistanceTo(h) <= 2));
            CollectionAssert.Contains(board, Origin);
            CollectionAssert.Contains(board, new HexCoord(-1, 0));   // west neighbour
            CollectionAssert.Contains(board, new HexCoord(0, -1));   // north-west neighbour
            CollectionAssert.Contains(board, new HexCoord(2, -2));   // a corner of the board
            CollectionAssert.DoesNotContain(board, new HexCoord(2, 2));   // inside the square, distance 4
        }

        [Test]
        public void Range_Radius2_HasTwelveHexesOnTheOuterRing()
        {
            int outerRing = HexCoord.Range(Origin, 2).Count(h => Origin.DistanceTo(h) == 2);

            Assert.AreEqual(12, outerRing);
        }

        [Test]
        public void Corners_OfTheOrigin_MatchTheCanonicalTable()
        {
            VertexCoord[] corners = Origin.Corners();

            Assert.AreEqual(new VertexCoord(new HexCoord(0, 0), VertexCorner.North), corners[0]);
            Assert.AreEqual(new VertexCoord(new HexCoord(1, -1), VertexCorner.South), corners[1]);
            Assert.AreEqual(new VertexCoord(new HexCoord(0, 1), VertexCorner.North), corners[2]);
            Assert.AreEqual(new VertexCoord(new HexCoord(0, 0), VertexCorner.South), corners[3]);
            Assert.AreEqual(new VertexCoord(new HexCoord(-1, 1), VertexCorner.North), corners[4]);
            Assert.AreEqual(new VertexCoord(new HexCoord(0, -1), VertexCorner.South), corners[5]);
        }

        [Test]
        public void Corners_OfAnotherHex_AreRelativeToThatHex()
        {
            var hex = new HexCoord(2, -1);

            VertexCoord[] corners = hex.Corners();

            Assert.AreEqual(6, corners.Distinct().Count());
            Assert.AreEqual(new VertexCoord(hex, VertexCorner.North), corners[0]);
            Assert.AreEqual(new VertexCoord(new HexCoord(3, -2), VertexCorner.South), corners[1], "NE corner of (2,-1)");
            Assert.AreEqual(new VertexCoord(new HexCoord(2, 0), VertexCorner.North), corners[2], "SE corner of (2,-1)");
            Assert.AreEqual(new VertexCoord(new HexCoord(1, 0), VertexCorner.North), corners[4], "SW corner of (2,-1)");
            Assert.AreEqual(new VertexCoord(new HexCoord(2, -2), VertexCorner.South), corners[5], "NW corner of (2,-1)");
        }

        // Corner indexes: 0 N, 1 NE, 2 SE, 3 S, 4 SW, 5 NW.
        // Each row: "my corner X is the neighbour-in-direction's corner Y".
        [TestCase(0, HexDirection.NorthWest, 2)]
        [TestCase(0, HexDirection.NorthEast, 4)]
        [TestCase(1, HexDirection.NorthEast, 3)]
        [TestCase(1, HexDirection.East, 5)]
        [TestCase(2, HexDirection.East, 4)]
        [TestCase(2, HexDirection.SouthEast, 0)]
        [TestCase(3, HexDirection.SouthEast, 5)]
        [TestCase(3, HexDirection.SouthWest, 1)]
        [TestCase(4, HexDirection.SouthWest, 0)]
        [TestCase(4, HexDirection.West, 2)]
        [TestCase(5, HexDirection.West, 1)]
        [TestCase(5, HexDirection.NorthWest, 3)]
        public void SharedCorners_AreTheSameVertexFromEveryHex(int myCorner, HexDirection towards, int theirCorner)
        {
            foreach (HexCoord hex in HexCoord.Range(Origin, 2))
            {
                VertexCoord mine = hex.Corners()[myCorner];
                VertexCoord theirs = hex.Neighbour(towards).Corners()[theirCorner];

                Assert.AreEqual(mine, theirs, $"corner {myCorner} of {hex} vs corner {theirCorner} of its {towards} neighbour");
            }
        }

        [Test]
        public void StandardBoard_Has54DistinctVertices()
        {
            var vertices = new HashSet<VertexCoord>(HexCoord.Range(Origin, 2).SelectMany(h => h.Corners()));

            Assert.AreEqual(54, vertices.Count);
        }

        [Test]
        public void Sides_OfAnotherHex_AreRelativeToThatHex()
        {
            var hex = new HexCoord(2, -1);

            EdgeCoord[] sides = hex.Sides();

            Assert.AreEqual(6, sides.Distinct().Count());
            Assert.AreEqual(new EdgeCoord(hex, EdgeSide.NorthEast), sides[0]);
            Assert.AreEqual(new EdgeCoord(hex, EdgeSide.East), sides[1]);
            Assert.AreEqual(new EdgeCoord(hex, EdgeSide.SouthEast), sides[2]);
            Assert.AreEqual(new EdgeCoord(new HexCoord(1, 0), EdgeSide.NorthEast), sides[3], "SW side of (2,-1)");
            Assert.AreEqual(new EdgeCoord(new HexCoord(1, -1), EdgeSide.East), sides[4], "W side of (2,-1)");
            Assert.AreEqual(new EdgeCoord(new HexCoord(2, -2), EdgeSide.SouthEast), sides[5], "NW side of (2,-1)");
        }

        // Side indexes: 0 NE, 1 E, 2 SE, 3 SW, 4 W, 5 NW.
        // Each row: "my side X is the neighbour-in-that-direction's opposite side Y".
        [TestCase(0, HexDirection.NorthEast, 3)]
        [TestCase(1, HexDirection.East, 4)]
        [TestCase(2, HexDirection.SouthEast, 5)]
        [TestCase(3, HexDirection.SouthWest, 0)]
        [TestCase(4, HexDirection.West, 1)]
        [TestCase(5, HexDirection.NorthWest, 2)]
        public void SharedSides_AreTheSameEdgeFromBothHexes(int mySide, HexDirection towards, int theirSide)
        {
            foreach (HexCoord hex in HexCoord.Range(Origin, 2))
            {
                EdgeCoord mine = hex.Sides()[mySide];
                EdgeCoord theirs = hex.Neighbour(towards).Sides()[theirSide];

                Assert.AreEqual(mine, theirs, $"side {mySide} of {hex} vs side {theirSide} of its {towards} neighbour");
            }
        }

        [Test]
        public void StandardBoard_Has72DistinctEdges()
        {
            var edges = new HashSet<EdgeCoord>(HexCoord.Range(Origin, 2).SelectMany(h => h.Sides()));

            Assert.AreEqual(72, edges.Count);
        }

        [Test]
        public void EqualEdges_CollapseInAHashSet()
        {
            var set = new HashSet<EdgeCoord>
            {
                new EdgeCoord(new HexCoord(0, -1), EdgeSide.SouthEast),
                new EdgeCoord(new HexCoord(0, -1), EdgeSide.SouthEast),
            };

            Assert.AreEqual(1, set.Count);
        }

        [Test]
        public void Range_AroundAnotherCenter_IsTheSameShapeShifted()
        {
            var center = new HexCoord(3, -1);

            List<HexCoord> shifted = HexCoord.Range(center, 1);

            Assert.AreEqual(7, shifted.Count);
            CollectionAssert.Contains(shifted, center);
            foreach (HexCoord neighbour in center.Neighbours())
            {
                CollectionAssert.Contains(shifted, neighbour);
            }
        }
    }
}
