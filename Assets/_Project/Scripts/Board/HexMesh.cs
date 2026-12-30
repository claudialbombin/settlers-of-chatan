using UnityEngine;

namespace Chatan.Board
{
    // A flat pointy-top hexagon centred on (0, 0, 0), facing the camera (-Z).
    public static class HexMesh
    {
        public static Mesh Create(float size)
        {
            var points = new Vector3[7];
            points[0] = new Vector3(0,0,0);                                   // the centre
            for (int k = 0; k < 6; k++)
            {
                float angle = (90f - 60f * k) * Mathf.Deg2Rad;     // N, NE, SE, S, SW, NW
                points[k + 1] = new Vector3(size* Mathf.Cos(angle), size* Mathf.Sin(angle), 0f);
            }

            var triangles = new int[6 * 3];
            for (int k = 0; k < 6; k++)
            {
                triangles[3 * k] = 0;                              // every triangle starts at the centre
                triangles[3 * k + 1] = k+1;
                triangles[3 * k + 2] = (k+1)%6 +1;
            }

            var mesh = new Mesh { name = "Hex" };
            mesh.vertices = points;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}