using Chatan.Board;
using Chatan.UI;
using UnityEngine;

namespace Chatan.Dev
{
    // Throwaway helper for Escena_B_Teresa: logs board clicks and toggles their highlight.
    public class BoardClickDebug : MonoBehaviour
    {
        [SerializeField] private BoardInput input;

        private void OnEnable() => input.TargetClicked += OnClicked;
        private void OnDisable() => input.TargetClicked -= OnClicked;

        private void OnClicked(BoardClickTarget target)
        {
            Debug.Log($"Clicked {target.kind} {target.id}");
            target.SetHighlighted(!target.IsHighlighted);
        }
    }
}