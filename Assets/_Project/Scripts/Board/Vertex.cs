using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chatan.Board
{
    [Serializable]                                           
    public class Vertex                                       
    {
        public int Id;
        public VertexCoord Coord;
        public PortType Port;  // starts on None
        public List<int> TileIds = new List<int>();
        public List<int> EdgeIds = new List<int>();
        public List<int> NeighbourVertexIds = new List<int>();

        public Vertex(int id, VertexCoord coord)
        {
            Id = id;
            Coord = coord;
        }

        public override string ToString() => $"Vertex #{Id} {Coord}";
    }
}