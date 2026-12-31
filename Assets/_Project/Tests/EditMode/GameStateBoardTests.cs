using Chatan.Board;
using Chatan.Core;
using NUnit.Framework;
using UnityEngine;

namespace Chatan.Tests
{
    /// <summary>Unit tests for the board inside <see cref="GameState"/> and its <see cref="GameState.Clone"/>.</summary>
    public class GameStateBoardTests
    {
        private static GameState StateWithBoard()
        {
            BoardGraph board = BoardGenerator.Generate(42);
            var state = new GameState { Board = board, BoardState = new BoardState(board) };
            state.Players.Add(new PlayerState { Id = 0, Name = "Human", IsHuman = true });
            state.Players.Add(new PlayerState { Id = 1, Name = "Bot" });
            return state;
        }

        [Test]
        public void Clone_SharesTheSameBoard()
        {
            GameState original = StateWithBoard();

            GameState clone = original.Clone();

            Assert.AreSame(original.Board, clone.Board);
        }

        [Test]
        public void Clone_GetsItsOwnBoardState()
        {
            GameState original = StateWithBoard();

            GameState clone = original.Clone();

            Assert.AreNotSame(original.BoardState, clone.BoardState);
        }

        [Test]
        public void Clone_KeepsWhatWasBuiltBeforeCloning()
        {
            GameState original = StateWithBoard();
            original.BoardState.AddSettlement(1, 10);
            original.BoardState.AddRoad(1, 20);

            GameState clone = original.Clone();

            Assert.AreEqual(BuildingType.Settlement, clone.BoardState.BuildingAt(10));
            Assert.AreEqual(1, clone.BoardState.OwnerOfVertex(10));
            Assert.AreEqual(1, clone.BoardState.OwnerOfRoad(20));
            Assert.AreEqual(original.BoardState.RobberTileId, clone.BoardState.RobberTileId);
        }

        [Test]
        public void Clone_BuildingOnTheCopy_LeavesTheRealMatchIntact()
        {
            // The bots' case: they try moves on a copy while the real match goes on.
            GameState original = StateWithBoard();
            int desert = original.BoardState.RobberTileId;

            GameState simulation = original.Clone();
            simulation.BoardState.AddSettlement(1, 10);
            simulation.BoardState.UpgradeToCity(10);
            simulation.BoardState.AddRoad(1, 20);
            simulation.BoardState.MoveRobber(desert == 0 ? 1 : 0);

            Assert.AreEqual(BuildingType.None, original.BoardState.BuildingAt(10));
            Assert.AreEqual(BoardState.NoOwner, original.BoardState.OwnerOfVertex(10));
            Assert.AreEqual(BoardState.NoOwner, original.BoardState.OwnerOfRoad(20));
            Assert.AreEqual(desert, original.BoardState.RobberTileId);
        }

        [Test]
        public void Clone_BuildingOnTheRealMatch_LeavesTheCopyIntact()
        {
            GameState original = StateWithBoard();
            GameState snapshot = original.Clone();

            original.BoardState.AddSettlement(0, 5);

            Assert.AreEqual(BuildingType.None, snapshot.BoardState.BuildingAt(5));
        }

        [Test]
        public void Clone_WithoutABoard_DoesNotFail()
        {
            // Claudia's tests and fakes build matches with no board.
            var state = new GameState();
            state.Players.Add(new PlayerState { Id = 0, Name = "Human" });

            GameState clone = null;
            Assert.DoesNotThrow(() => clone = state.Clone());

            Assert.IsNull(clone.Board);
            Assert.IsNull(clone.BoardState);
        }

        [Test]
        public void ColorOf_ReturnsThatPlayersColour()
        {
            var state = new GameState();
            state.Players.Add(new PlayerState { Id = 0, Color = Color.red });
            state.Players.Add(new PlayerState { Id = 1, Color = Color.blue });

            Assert.AreEqual(Color.blue, state.ColorOf(1));
        }

        [Test]
        public void NewGameState_HasNoBoard()
        {
            var state = new GameState();

            Assert.IsNull(state.Board);
            Assert.IsNull(state.BoardState);
        }
    }
}
