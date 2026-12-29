using System;
using System.Collections.Generic;

namespace Chatan.Board
{
    // The six neighbours of a pointy-top hexagon, counter-clockwise from east.
    public enum HexDirection {East, NorthEast, NorthWest, West, SouthWest, SouthEast}


    [Serializable]                        
    public struct HexCoord: IEquatable<HexCoord>         
    {
        public int Q;          // east coord
        public int R;          // southeast coord

        private static readonly HexCoord[] Offsets =                          
        {
            new HexCoord(1,0),   // East
            new HexCoord(1,-1),   // NorthEast
            new HexCoord(0,-1),   // NorthWest
            new HexCoord(-1,0),   // West
            new HexCoord(-1,1),   // SouthWest
            new HexCoord(0,1),   // SouthEast
        };

        public HexCoord(int q, int r)   
        {
            Q = q;
            R = r;
        }

        public static bool operator ==(HexCoord a, HexCoord b) => a.Equals(b);     // sobrecarga
        public static bool operator !=(HexCoord a, HexCoord b) => ! a.Equals(b);     // sobrecarga
        public static HexCoord operator +(HexCoord a, HexCoord b) => new HexCoord( a.Q+b.Q, a.R+b.R);
        
        public bool Equals(HexCoord other) => Q == other.Q && R == other.R;                        

        public override bool Equals(object obj) => obj is HexCoord other && Equals(other);   

        public override int GetHashCode() => HashCode.Combine(Q,R);                           // Hash code

        public override string ToString() => $"Hex({Q}, {R})";
        public HexCoord Neighbour(HexDirection direction) => this + Offsets[(int)direction];
        public HexCoord[] Neighbours()                                        
        {
            var result = new HexCoord[Offsets.Length];
            for (int i = 0; i < Offsets.Length; i++)
            {
                result[i] = this + Offsets[i];
            }
            return result;
        }
        public VertexCoord[] Corners() => new[]
        {
            new VertexCoord(this, VertexCorner.North),                              // N
            new VertexCoord(new HexCoord(Q+1,R-1), VertexCorner.South),             // NE
            new VertexCoord(new HexCoord(Q, R+1), VertexCorner.North),              // SE
            new VertexCoord(this, VertexCorner.South),                              // S
            new VertexCoord(new HexCoord(Q-1,R+1), VertexCorner.North),             // SW
            new VertexCoord(new HexCoord(Q,R-1), VertexCorner.South),               // NW
        };

        public EdgeCoord[] Sides() => new[]
{
            new EdgeCoord(this, EdgeSide.NorthEast),                                 // NE
            new EdgeCoord(this, EdgeSide.East),                                      // E
            new EdgeCoord(this, EdgeSide.SouthEast),                                 // SE
            new EdgeCoord(new HexCoord(Q-1,R+1), EdgeSide.NorthEast),               // SO
            new EdgeCoord(new HexCoord(Q-1, R), EdgeSide.East),                    // O
            new EdgeCoord(new HexCoord(Q, R-1), EdgeSide.SouthEast),               // NO
        };
        // q grows to the east and r to the south-east; the third cube coordinate
        public int S => -Q-R;

        public int DistanceTo(HexCoord other)                  
        {
            //Number of steps between two hexagons
            // The distance is half the sum of the differences
            return (Math.Abs(Q-other.Q) + Math.Abs(R-other.R)+ Math.Abs(S-other.S))/2;
        }
        public static List<HexCoord> Range(HexCoord center, int radius)
        {
            var result = new List<HexCoord>();

            for (int dq = -radius; dq <= radius; dq++)
            {
                for (int dr = -radius; dr <= radius; dr++)
                {
                    var hex = new HexCoord(center.Q +dq,center.R+dr);

                    if (center.DistanceTo(hex)<= radius)
                    {
                        result.Add(hex);
                    }
                }
            }

            return result;
        }
    }
}