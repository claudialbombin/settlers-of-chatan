using UnityEngine;
using Chatan.Core;

namespace Chatan.Board
{
    public enum PortType {None, Generic, Wood, Brick, Wool, Grain, Ore}

    public static class PortInfo
    {
        // Cards of ONE kind needed to get one card from the bank.
        public static int Ratio(PortType port) => port switch 
        {
            PortType.None =>4,
            PortType.Generic =>3,
            _ => 2,
        };


        // The resource a 2:1 port is for; then null for None and Generic.
        public static ResourceType? Resource(PortType port)
        {
            switch (port)
            {
                case PortType.Wood:
                    return ResourceType.Wood;
                case PortType.Brick:
                    return ResourceType.Brick;
                case PortType.Wool:
                    return ResourceType.Wool;
                case PortType.Grain:
                    return ResourceType.Grain;
                case PortType.Ore:
                    return ResourceType.Ore;
                default: return null;
            }
        }
    }
}