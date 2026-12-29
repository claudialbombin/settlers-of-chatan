namespace Chatan.Negotiation
{
    /// <summary>One line of a chat as the player sees it.</summary>
    public class ChatMessage
    {
        /// <summary>Creates a message.</summary>
        public ChatMessage(Speaker speaker, string text)
        {
            Speaker = speaker;
            Text = text;
        }

        /// <summary>Who wrote it.</summary>
        public Speaker Speaker { get; }

        /// <summary>What it says.</summary>
        public string Text { get; }
    }
}
