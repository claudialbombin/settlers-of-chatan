using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chatan.Board
{
    [Serializable]                                           
    public class Tile                                       
    {
        public int Id;
        public HexCoord Coord;

        public List<int> EdgeIds = new List<int>();
        public List<int> VertexIds = new List<int>();

        public Tile(int id, HexCoord coord)
        {
            Id = id;
            Coord = coord;
        }

        public override string ToString() => $"Tile #{Id} {Coord}";
    }
}