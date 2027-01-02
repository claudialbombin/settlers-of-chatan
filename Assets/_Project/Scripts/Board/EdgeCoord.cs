using System;

namespace Chatan.Board
{
    public enum EdgeSide { NorthEast, East, SouthEast } 

    [Serializable]
    public struct EdgeCoord : IEquatable<EdgeCoord>
    {
        public HexCoord Hex;
        public EdgeSide Side;

        public EdgeCoord(HexCoord hex, EdgeSide side)
        {
            Hex = hex;
            Side = side;
        }

        // IEquatable
        public static bool operator ==(EdgeCoord a, EdgeCoord b) => a.Equals(b);
        public static bool operator !=(EdgeCoord a, EdgeCoord b) => !a.Equals(b);
        public bool Equals(EdgeCoord other) => Hex == other.Hex && Side == other.Side;
        public override bool Equals(object obj) => obj is EdgeCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Hex, Side);

        public override string ToString() => $"Edge ({Hex.Q}, {Hex.R}, {Side})";
    }
}