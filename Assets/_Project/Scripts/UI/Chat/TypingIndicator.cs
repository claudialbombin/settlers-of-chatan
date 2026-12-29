using TMPro;
using UnityEngine;

namespace Chatan.UI
{
    /// <summary>"Bot Azul está escribiendo..." with moving dots.</summary>
    public class TypingIndicator : MonoBehaviour
    {
        private const float SecondsPerDot = 0.4f;
        private const int MaxDots = 3;

        [SerializeField] private TMP_Text label;

        private string _name;

        /// <summary>Shows it for that bot.</summary>
        public void Show(string botName)
        {
            _name = botName;
            gameObject.SetActive(true);
            Paint();
        }

        /// <summary>Hides it.</summary>
        public void Hide() => gameObject.SetActive(false);

        private void Update() => Paint();

        private void Paint()
        {
            int dots = 1 + (int)(Time.unscaledTime / SecondsPerDot) % MaxDots;
            label.text = $"{_name} está escribiendo{new string('.', dots)}";
        }
    }
}
