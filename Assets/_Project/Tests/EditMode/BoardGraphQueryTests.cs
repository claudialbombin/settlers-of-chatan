using System.Linq;
using Chatan.Board;
using NUnit.Framework;

namespace Chatan.Tests
{
    public class BoardGraphQueryTests
    {
        private BoardGraph _board;

        [SetUp]
        public void SetUp() => _board = BoardGenerator.Generate(7);

        [Test]
        public void NeighboursOf_MatchesTheVertex()
        {
            foreach (Vertex v in _board.Vertices)
            {
                CollectionAssert.AreEqual(v.NeighbourVertexIds, _board.NeighboursOf(v.Id));
            }
        }

        [Test]
        public void EdgesAt_MatchesTheVertex()
        {
            foreach (Vertex v in _board.Vertices)
            {
                CollectionAssert.AreEqual(v.EdgeIds, _board.EdgesAt(v.Id));
            }
        }

        [Test]
        public void CornersOf_GivesSixCornersPerTile()
        {
            foreach (Tile t in _board.Tiles)
            {
                CollectionAssert.AreEqual(t.VertexIds, _board.CornersOf(t.Id));
                Assert.AreEqual(6, _board.CornersOf(t.Id).Count);
            }
        }

        [Test]
        public void EndsOf_GivesBothCornersOfTheSide()
        {
            foreach (Edge e in _board.Edges)
            {
                int[] ends = _board.EndsOf(e.Id);
                CollectionAssert.AreEquivalent(new[] { e.VertexA, e.VertexB }, ends);
                Assert.That(_board.NeighboursOf(ends[0]), Does.Contain(ends[1]));
            }
        }
    }
}
