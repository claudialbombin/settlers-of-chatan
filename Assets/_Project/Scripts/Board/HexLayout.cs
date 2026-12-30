using UnityEngine;

namespace Chatan.Board
{
    // Turns board coordinates into scene positions: XY plane (Z = 0), pointy-top hexagons.
    public static class HexLayout
    {
        private static readonly float Sqrt3 = Mathf.Sqrt(3f);

        public static Vector3 HexToWorld(HexCoord hex, float size)
        {
            float x = size * Sqrt3 * (hex.Q + hex.R / 2f);  // Q = east, R= SE
            float y = -1.5f * size * hex.R;
            return new Vector3(x, y, 0f);
        }   

        public static Vector3 CornerToWorld(VertexCoord vertex, float size)
        {
            Vector3 centre = HexToWorld(vertex.Hex,size);
            float up = vertex.Corner == VertexCorner.North ? size : -size;
            return centre + new Vector3(0f, up, 0f);
        }

        // A road goes halfway between its two corners.
        public static Vector3 SideToWorld(Vector3 cornerA, Vector3 cornerB) => (cornerA+cornerB)/2;
    }
}