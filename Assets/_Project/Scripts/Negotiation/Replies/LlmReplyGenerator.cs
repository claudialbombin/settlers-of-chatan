using System;
using System.Threading;
using System.Threading.Tasks;
using Chatan.LLM;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Asks the language model for the bot's answer. It does not check it: the game uses it
    /// through <see cref="SafeReplyGenerator"/>.
    /// </summary>
    public class LlmReplyGenerator : IReplyGenerator
    {
        private static readonly char[] Wrapping = { ' ', '\n', '\r', '\t', '"', '“', '”', '«', '»', '*' };

        private readonly ILanguageModel _model;

        /// <summary>Creates the generator.</summary>
        public LlmReplyGenerator(ILanguageModel model) => _model = model ?? throw new ArgumentNullException(nameof(model));

        /// <summary>Writes the answer.</summary>
        /// <returns>The sentence, or null when the model did not answer.</returns>
        public async Task<string> GenerateAsync(ReplyContext context, CancellationToken ct)
        {
            LlmResponse response = await _model.CompleteAsync(PromptBuilder.BuildReplyRequest(context), ct);
            return response.Success ? Clean(response.Text, context.Personality != null ? context.Personality.displayName : null) : null;
        }

        /// <summary>
        /// Removes what models add around the sentence: quotes, asterisks and the bot's own
        /// name ("La Conquistadora: ..."). Other colons are part of the sentence.
        /// </summary>
        public static string Clean(string text, string botName)
        {
            text = (text ?? string.Empty).Trim(Wrapping);
            int colon = text.IndexOf(':');
            if (colon > 0 && !string.IsNullOrEmpty(botName)
                && ResourceLexicon.Normalize(text.Substring(0, colon)) == ResourceLexicon.Normalize(botName))
            {
                text = text.Substring(colon + 1).Trim(Wrapping);
            }

            return text;
        }
    }
}
