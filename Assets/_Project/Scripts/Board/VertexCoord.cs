using System;

namespace Chatan.Board
{
    public enum VertexCorner { North, South }

    [Serializable]
    public struct VertexCoord : IEquatable<VertexCoord>
    {
        public HexCoord Hex;
        public VertexCorner Corner;

        public VertexCoord(HexCoord hex, VertexCorner corner)
        {
            Hex = hex;
            Corner = corner;
        }

        // IEquatable
        public static bool operator ==(VertexCoord a, VertexCoord b) => a.Equals(b);
        public static bool operator !=(VertexCoord a, VertexCoord b) => !a.Equals(b);
        public bool Equals(VertexCoord other) => Hex == other.Hex && Corner == other.Corner;
        public override bool Equals(object obj) => obj is VertexCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Hex, Corner);

        public override string ToString() => $"Vertex({Hex.Q}, {Hex.R}, {Corner})";
    }
}