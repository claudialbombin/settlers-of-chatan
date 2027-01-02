using System;

namespace Chatan.Board
{
    // What changes on the board during a match: the robber and the buildings, by id.
    // Only changed through its methods, so an owner and its building can never get out of step.
    // It guards the data, not the game rules (distance rule, connected roads...): those are RuleValidator's.
    [Serializable]
    public class BoardState
    {
        public const int NoOwner = -1;

        // Arrays, not lists: one slot per id, and nobody can add or remove slots.
        private int[] _vertexOwners;
        private BuildingType[] _buildings;
        private int[] _roadOwners;

        public BoardState(BoardGraph board)
        {
            _vertexOwners = Filled(board.Vertices.Count, NoOwner);
            _buildings = new BuildingType[board.Vertices.Count];   // all None
            _roadOwners = Filled(board.Edges.Count, NoOwner);
            RobberTileId = board.DesertTileId;
        }

        public int RobberTileId { get; private set; }

        public BuildingType BuildingAt(int vertexId) => _buildings[vertexId];
        public int OwnerOfVertex(int vertexId) => _vertexOwners[vertexId];
        public int OwnerOfRoad(int edgeId) => _roadOwners[edgeId];

        public void AddSettlement(int playerId, int vertexId)
        {
            RequirePlayer(playerId);
            if (_buildings[vertexId] != BuildingType.None)
            {
                throw new InvalidOperationException($"Vertex {vertexId} already has a {_buildings[vertexId]}.");
            }

            _vertexOwners[vertexId] = playerId;
            _buildings[vertexId] = BuildingType.Settlement;
        }

        public void UpgradeToCity(int vertexId)
        {
            if (_buildings[vertexId] != BuildingType.Settlement)
            {
                throw new InvalidOperationException($"Vertex {vertexId} has no settlement to upgrade.");
            }

            _buildings[vertexId] = BuildingType.City;
        }

        public void AddRoad(int playerId, int edgeId)
        {
            RequirePlayer(playerId);
            if (_roadOwners[edgeId] != NoOwner)
            {
                throw new InvalidOperationException($"Edge {edgeId} already has a road.");
            }

            _roadOwners[edgeId] = playerId;
        }

        public void MoveRobber(int tileId) => RobberTileId = tileId;

        public BoardState Clone()
        {
            var copy = (BoardState)MemberwiseClone();
            copy._vertexOwners = (int[])_vertexOwners.Clone();
            copy._buildings = (BuildingType[])_buildings.Clone();
            copy._roadOwners = (int[])_roadOwners.Clone();
            return copy;
        }

        private static void RequirePlayer(int playerId)
        {
            if (playerId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId), "Buildings need a real player.");
            }
        }

        private static int[] Filled(int length, int value)
        {
            var array = new int[length];
            for (int i = 0; i < length; i++)
            {
                array[i] = value;
            }

            return array;
        }
    }
}
