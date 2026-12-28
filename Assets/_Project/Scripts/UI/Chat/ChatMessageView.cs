using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chatan.UI
{
    /// <summary>One bubble of the chat. There is a prefab for the human, one for the bots and one for the game.</summary>
    public class ChatMessageView : MonoBehaviour
    {
        [SerializeField] private Image bubble;
        [SerializeField] private TMP_Text text;

        [Tooltip("Limits the width of the text, so long messages wrap.")]
        [SerializeField] private LayoutElement textLayout;

        [Tooltip("Only the bots' bubble has it.")]
        [SerializeField] private TMP_Text author;

        [SerializeField] private float maxTextWidth = 430f;

        /// <summary>Fills the bubble. The text is shown as written, without rich text tags.</summary>
        /// <param name="authorName">Ignored by bubbles without an author.</param>
        /// <param name="message">What was said.</param>
        /// <param name="color">Colour of the bubble. The text picks black or white to be readable.</param>
        public void Show(string authorName, string message, Color color)
        {
            string printable = ChatText.Printable(message);
            Color textColor = ChatText.ReadableOn(color);
            bubble.color = color;
            text.richText = false;
            text.text = printable;
            text.color = textColor;
            textLayout.preferredWidth = Mathf.Min(maxTextWidth, Mathf.Ceil(text.GetPreferredValues(printable, Mathf.Infinity, Mathf.Infinity).x));

            if (author != null)
            {
                author.text = authorName;
                author.color = textColor;
            }
        }
    }
}
