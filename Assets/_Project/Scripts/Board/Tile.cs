using System;
using System.Collections.Generic;
using UnityEngine;
using Chatan.Core;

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

        public const int NoNumber = 0;  

        public TerrainType Terrain;
        public int Number = NoNumber;

        public ResourceType? Resource
        {
            get
            {
                switch (Terrain)
                {
                    case TerrainType.Forest: 
                        return ResourceType.Wood;
                    case TerrainType.Hills:
                        return ResourceType.Brick;
                    case TerrainType.Pasture:
                        return ResourceType.Wool;
                    case TerrainType.Fields:
                        return ResourceType.Grain;
                    case TerrainType.Mountains:
                        return ResourceType.Ore;
                    default: return null;        // Desert returns NO resource  
                }
            }
        }
    }
}