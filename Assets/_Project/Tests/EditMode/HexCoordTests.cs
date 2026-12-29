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
