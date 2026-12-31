using System;
using Chatan.Board;
using Chatan.Core;
using Chatan.UI;
using UnityEngine;

namespace Chatan.Dev
{
    // Throwaway helper for Escena_B_Teresa: every click builds something, so BoardView.Refresh can be
    // tried without the rules. Vertex: settlement, then city. Edge: road. Tile: robber.
    // The four fake players take turns, one click each.
    public class BoardClickDebug : MonoBehaviour
    {
        [SerializeField] private BoardInput input;
        [SerializeField] private int seed = 42;

        private GameState _state;
        private int _player;

        private void OnEnable() => input.TargetClicked += OnClicked;
        private void OnDisable() => input.TargetClicked -= OnClicked;

        // Like the real match will: the state owns the board, and BoardView draws whatever it is given.
        private void Start()
        {
            BoardGraph board = BoardGenerator.Generate(seed);
            _state = FakeGameStateFactory.Create();
            _state.Board = board;
            _state.BoardState = new BoardState(board);
            GameEvents.RaiseStateChanged(_state);
        }

        private void OnClicked(BoardClickTarget target)
        {
            BoardState board = _state.BoardState;
            Debug.Log($"{_state.Players[_player].Name} clicked {target.kind} {target.id}");

            try
            {
                switch (target.kind)
                {
                    case BoardTargetKind.Vertex:
                        if (board.BuildingAt(target.id) == BuildingType.None)
                        {
                            board.AddSettlement(_player, target.id);
                        }
                        else
                        {
                            board.UpgradeToCity(target.id);
                        }
                        break;
                    case BoardTargetKind.Edge:
                        board.AddRoad(_player, target.id);
                        break;
                    case BoardTargetKind.Tile:
                        board.MoveRobber(target.id);
                        break;
                }
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning(e.Message);   // e.g. a road that is already there
                return;
            }

            _player = (_player + 1) % _state.Players.Count;
            GameEvents.RaiseStateChanged(_state);
        }
    }
}
