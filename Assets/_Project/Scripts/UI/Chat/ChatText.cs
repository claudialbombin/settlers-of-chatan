using System.Globalization;
using System.Text;
using UnityEngine;

namespace Chatan.UI
{
    /// <summary>Small text rules of the chat, apart from the views so they can be tested.</summary>
    public static class ChatText
    {
        private const float LightBackground = 0.6f;

        /// <summary>
        /// Removes emojis and other symbols the game font does not have: they would be drawn as
        /// empty squares. The language model sometimes adds them.
        /// </summary>
        public static string Printable(string text)
        {
            var result = new StringBuilder();
            foreach (char c in text ?? string.Empty)
            {
                UnicodeCategory category = char.GetUnicodeCategory(c);
                bool isEmoji = category == UnicodeCategory.Surrogate
                               || category == UnicodeCategory.OtherSymbol
                               || category == UnicodeCategory.NonSpacingMark
                               || category == UnicodeCategory.Format;
                if (!isEmoji)
                {
                    result.Append(c);
                }
            }

            return result.ToString().Trim();
        }

        /// <summary>Black or white, whichever reads better on <paramref name="background"/>.</summary>
        public static Color ReadableOn(Color background)
        {
            float brightness = 0.299f * background.r + 0.587f * background.g + 0.114f * background.b;
            return brightness > LightBackground ? Color.black : Color.white;
        }
    }
}
