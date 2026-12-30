using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chatan.Board
{
    [Serializable]
    public class Edge
    {
        public int Id;
        public EdgeCoord Coord;
        public PortType Port;  // starts on None
        public List<int> TileIds = new List<int>();
        public int VertexA;
        public int VertexB;

        public Edge(int id, EdgeCoord coord)
        {
            Id = id;
            Coord = coord;
        }
        // Given one end of the road, returns the other one. We know it connects only 2.
        public int OtherVertex(int vertexId) => vertexId == VertexA ? VertexB : VertexA;
        public override string ToString() => $"Edge #{Id} {Coord}";
    }
}