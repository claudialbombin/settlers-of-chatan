using System.Collections.Generic;
using Chatan.Board;
using NUnit.Framework;
using UnityEngine;

namespace Chatan.Tests
{
    /// <summary>Unit tests for <see cref="HexMesh"/>: the flat hexagon used by every tile.</summary>
    public class HexMeshTests
    {
        private const float Size = 1f;
        private const float Tolerance = 0.0001f;

        private static void AssertSamePoint(Vector3 expected, Vector3 actual, string message = "")
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance, $"x {message}");
            Assert.AreEqual(expected.y, actual.y, Tolerance, $"y {message}");
            Assert.AreEqual(expected.z, actual.z, Tolerance, $"z {message}");
        }

        [Test]
        public void Create_HasSevenPointsAndSixTriangles()
        {
            Mesh mesh = HexMesh.Create(Size);

            Assert.AreEqual(7, mesh.vertices.Length);
            Assert.AreEqual(6 * 3, mesh.triangles.Length);
        }

        [Test]
        public void FirstPoint_IsTheCentre()
        {
            AssertSamePoint(Vector3.zero, HexMesh.Create(Size).vertices[0]);
        }

        [Test]
        public void EveryCorner_IsOneSizeFromTheCentre()
        {
            Vector3[] points = HexMesh.Create(Size).vertices;

            for (int k = 1; k <= 6; k++)
            {
                Assert.AreEqual(Size, Vector3.Distance(Vector3.zero, points[k]), Tolerance, $"corner {k}");
                Assert.AreEqual(0f, points[k].z, Tolerance, $"corner {k} is flat");
            }
        }

        [Test]
        public void Corners_MatchHexLayout()
        {
            // The mesh corners must land on the vertex pieces that HexLayout places.
            var hex = new HexCoord(0, 0);
            Vector3[] points = HexMesh.Create(Size).vertices;
            VertexCoord[] corners = hex.Corners();
            Vector3 centre = HexLayout.HexToWorld(hex, Size);

            for (int k = 0; k < 6; k++)
            {
                AssertSamePoint(HexLayout.CornerToWorld(corners[k], Size) - centre, points[k + 1], $"corner {k}");
            }
        }

        [Test]
        public void EveryTriangle_StartsAtTheCentreAndJoinsTwoNeighbouringCorners()
        {
            int[] triangles = HexMesh.Create(Size).triangles;
            var sides = new HashSet<(int, int)>();

            for (int t = 0; t < 6; t++)
            {
                int a = triangles[3 * t];
                int b = triangles[3 * t + 1];
                int c = triangles[3 * t + 2];

                Assert.AreEqual(0, a, $"triangle {t}");
                Assert.That(b, Is.InRange(1, 6), $"triangle {t}");
                Assert.That(c, Is.InRange(1, 6), $"triangle {t}");
                Assert.AreEqual(b % 6 + 1, c, $"triangle {t} must go to the next corner");
                sides.Add((b, c));
            }

            Assert.AreEqual(6, sides.Count, "each side of the hexagon gets exactly one triangle");
        }

        [Test]
        public void EveryTriangle_FacesTheCamera()
        {
            // The camera looks along +Z. Unity draws a triangle only from the side where its corners
            // go clockwise; for a flat triangle in XY that means (b - a) x (c - a) has a negative Z.
            Mesh mesh = HexMesh.Create(Size);
            Vector3[] p = mesh.vertices;
            int[] tri = mesh.triangles;

            for (int t = 0; t < 6; t++)
            {
                Vector3 ab = p[tri[3 * t + 1]] - p[tri[3 * t]];
                Vector3 ac = p[tri[3 * t + 2]] - p[tri[3 * t]];
                float crossZ = ab.x * ac.y - ab.y * ac.x;

                Assert.That(crossZ, Is.LessThan(0f), $"triangle {t} faces away from the camera");
            }
        }

        [Test]
        public void Create_ScalesWithSize()
        {
            Vector3[] small = HexMesh.Create(1f).vertices;
            Vector3[] big = HexMesh.Create(2.5f).vertices;

            for (int k = 0; k < 7; k++)
            {
                AssertSamePoint(small[k] * 2.5f, big[k], $"point {k}");
            }
        }
    }
}
