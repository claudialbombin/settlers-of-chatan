using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Chatan.Board;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Unit tests for <see cref="BoardState"/>.</summary>
    public class BoardStateTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 1234, 99999 };

        private BoardGraph _board;
        private BoardState _state;

        [SetUp]
        public void SetUp()
        {
            _board = BoardGenerator.Generate(42);
            _state = new BoardState(_board);
        }

        // Everything a caller can read from the state, so two states can be compared in one go.
        private static string Snapshot(BoardGraph board, BoardState state)
        {
            var vertices = Enumerable.Range(0, board.Vertices.Count)
                .Select(v => $"{state.BuildingAt(v)}:{state.OwnerOfVertex(v)}");
            var roads = Enumerable.Range(0, board.Edges.Count)
                .Select(e => state.OwnerOfRoad(e).ToString());

            return $"robber {state.RobberTileId} | {string.Join(",", vertices)} | {string.Join(",", roads)}";
        }

        [Test]
        public void NewState_PutsTheRobberOnTheDesert()
        {
            foreach (int seed in Seeds)
            {
                BoardGraph board = BoardGenerator.Generate(seed);
                var state = new BoardState(board);

                Assert.AreEqual(board.DesertTileId, state.RobberTileId, $"seed {seed}");
                Assert.AreEqual(TerrainType.Desert, board.Tiles[state.RobberTileId].Terrain, $"seed {seed}");
            }
        }

        [Test]
        public void NewState_HasNoBuildingsAndNoOwners()
        {
            for (int v = 0; v < _board.Vertices.Count; v++)
            {
                Assert.AreEqual(BuildingType.None, _state.BuildingAt(v), $"vertex {v}");
                Assert.AreEqual(BoardState.NoOwner, _state.OwnerOfVertex(v), $"vertex {v}");
            }

            for (int e = 0; e < _board.Edges.Count; e++)
            {
                Assert.AreEqual(BoardState.NoOwner, _state.OwnerOfRoad(e), $"edge {e}");
            }
        }

        [Test]
        public void NoOwner_IsNotAValidPlayerId()
        {
            Assert.AreNotEqual(0, BoardState.NoOwner);
            Assert.Less(BoardState.NoOwner, 0);
        }

        [Test]
        public void AddSettlement_SetsOwnerAndBuilding()
        {
            _state.AddSettlement(2, 5);

            Assert.AreEqual(BuildingType.Settlement, _state.BuildingAt(5));
            Assert.AreEqual(2, _state.OwnerOfVertex(5));
        }

        [Test]
        public void AddSettlement_PlayerZero_IsAValidOwner()
        {
            _state.AddSettlement(0, 5);
            _state.AddRoad(0, 3);

            Assert.AreEqual(BuildingType.Settlement, _state.BuildingAt(5));
            Assert.AreEqual(0, _state.OwnerOfVertex(5));
            Assert.AreEqual(0, _state.OwnerOfRoad(3));
        }

        [Test]
        public void AddSettlement_OnOccupiedVertex_ThrowsAndKeepsTheFirstOwner()
        {
            _state.AddSettlement(1, 5);

            Assert.Throws<InvalidOperationException>(() => _state.AddSettlement(2, 5));
            Assert.AreEqual(1, _state.OwnerOfVertex(5));
            Assert.AreEqual(BuildingType.Settlement, _state.BuildingAt(5));
        }

        [Test]
        public void AddSettlement_OnACity_ThrowsAndKeepsTheCity()
        {
            _state.AddSettlement(1, 5);
            _state.UpgradeToCity(5);

            Assert.Throws<InvalidOperationException>(() => _state.AddSettlement(2, 5));
            Assert.AreEqual(1, _state.OwnerOfVertex(5));
            Assert.AreEqual(BuildingType.City, _state.BuildingAt(5));
        }

        [Test]
        public void AddSettlement_NegativePlayer_ThrowsAndLeavesTheVertexEmpty()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _state.AddSettlement(-1, 5));
            Assert.AreEqual(BuildingType.None, _state.BuildingAt(5));
            Assert.AreEqual(BoardState.NoOwner, _state.OwnerOfVertex(5));
        }

        [Test]
        public void UpgradeToCity_OnSettlement_MakesACityAndKeepsTheOwner()
        {
            _state.AddSettlement(3, 10);

            _state.UpgradeToCity(10);

            Assert.AreEqual(BuildingType.City, _state.BuildingAt(10));
            Assert.AreEqual(3, _state.OwnerOfVertex(10));
        }

        [Test]
        public void UpgradeToCity_OnEmptyVertex_ThrowsAndLeavesItEmpty()
        {
            Assert.Throws<InvalidOperationException>(() => _state.UpgradeToCity(10));
            Assert.AreEqual(BuildingType.None, _state.BuildingAt(10));
            Assert.AreEqual(BoardState.NoOwner, _state.OwnerOfVertex(10));
        }

        [Test]
        public void UpgradeToCity_OnACity_Throws()
        {
            _state.AddSettlement(3, 10);
            _state.UpgradeToCity(10);

            Assert.Throws<InvalidOperationException>(() => _state.UpgradeToCity(10));
            Assert.AreEqual(BuildingType.City, _state.BuildingAt(10));
            Assert.AreEqual(3, _state.OwnerOfVertex(10));
        }

        [Test]
        public void AddRoad_SetsTheOwner()
        {
            _state.AddRoad(1, 7);

            Assert.AreEqual(1, _state.OwnerOfRoad(7));
        }

        [Test]
        public void AddRoad_OnOccupiedEdge_ThrowsAndKeepsTheFirstOwner()
        {
            _state.AddRoad(1, 7);

            Assert.Throws<InvalidOperationException>(() => _state.AddRoad(2, 7));
            Assert.AreEqual(1, _state.OwnerOfRoad(7));
        }

        [Test]
        public void AddRoad_NegativePlayer_ThrowsAndLeavesTheEdgeEmpty()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _state.AddRoad(-1, 7));
            Assert.AreEqual(BoardState.NoOwner, _state.OwnerOfRoad(7));
        }

        [Test]
        public void MoveRobber_ChangesTheRobberTile()
        {
            int target = (_board.DesertTileId + 1) % _board.Tiles.Count;

            _state.MoveRobber(target);

            Assert.AreEqual(target, _state.RobberTileId);
        }

        [Test]
        public void Clone_EqualsTheOriginalWhenTaken()
        {
            _state.AddSettlement(1, 5);
            _state.AddSettlement(2, 20);
            _state.UpgradeToCity(20);
            _state.AddRoad(1, 4);
            _state.MoveRobber((_board.DesertTileId + 1) % _board.Tiles.Count);

            BoardState copy = _state.Clone();

            Assert.AreNotSame(_state, copy);
            Assert.AreEqual(Snapshot(_board, _state), Snapshot(_board, copy));
        }

        [Test]
        public void Clone_ChangingTheCopy_LeavesTheOriginalIntact()
        {
            _state.AddSettlement(1, 5);
            string before = Snapshot(_board, _state);
            BoardState copy = _state.Clone();

            copy.AddSettlement(2, 30);
            copy.UpgradeToCity(5);
            copy.AddRoad(2, 9);
            copy.MoveRobber((_board.DesertTileId + 1) % _board.Tiles.Count);

            Assert.AreEqual(before, Snapshot(_board, _state));
            Assert.AreEqual(BuildingType.Settlement, _state.BuildingAt(5));
            Assert.AreEqual(BuildingType.None, _state.BuildingAt(30));
            Assert.AreEqual(BoardState.NoOwner, _state.OwnerOfRoad(9));
            Assert.AreEqual(_board.DesertTileId, _state.RobberTileId);
        }

        [Test]
        public void Clone_ChangingTheOriginal_LeavesTheCopyIntact()
        {
            _state.AddSettlement(1, 5);
            BoardState copy = _state.Clone();
            string before = Snapshot(_board, copy);

            _state.AddSettlement(2, 30);
            _state.UpgradeToCity(5);
            _state.AddRoad(2, 9);
            _state.MoveRobber((_board.DesertTileId + 1) % _board.Tiles.Count);

            Assert.AreEqual(before, Snapshot(_board, copy));
        }

        [Test]
        public void BoardState_HasNoPublicSettersOrWritableFields()
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

            IEnumerable<string> setters = typeof(BoardState).GetProperties(flags)
                .Where(p => p.SetMethod != null && p.SetMethod.IsPublic)
                .Select(p => p.Name);

            IEnumerable<string> fields = typeof(BoardState).GetFields(flags)
                .Where(f => !f.IsInitOnly && !f.IsLiteral)
                .Select(f => f.Name);

            CollectionAssert.IsEmpty(setters, "BoardState has public setters");
            CollectionAssert.IsEmpty(fields, "BoardState has writable public fields");
        }

        [Test]
        public void BoardState_ExposesNoCollections()
        {
            // A public list or array would let callers add, remove or desynchronise the slots.
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
            Type type = typeof(BoardState);

            IEnumerable<Type> exposed = type.GetFields(flags).Select(f => f.FieldType)
                .Concat(type.GetProperties(flags).Select(p => p.PropertyType))
                .Concat(type.GetMethods(flags).Where(m => m.DeclaringType == type).Select(m => m.ReturnType));

            IEnumerable<string> collections = exposed
                .Where(t => t != typeof(string) && typeof(IEnumerable).IsAssignableFrom(t))
                .Select(t => t.Name);

            CollectionAssert.IsEmpty(collections, "BoardState exposes collections");
        }
    }
}
