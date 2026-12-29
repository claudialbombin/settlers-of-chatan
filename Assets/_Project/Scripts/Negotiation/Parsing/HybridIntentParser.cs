using System;
using System.Threading;
using System.Threading.Tasks;
using Chatan.Core;
using Chatan.LLM;

namespace Chatan.Negotiation
{
    /// <summary>
    /// The parser the game uses. Every message goes to the LLM, except absurd offers and
    /// empty messages.
    /// </summary>
    /// <remarks>
    /// The rules only spot the absurd offers and stand in for the LLM when it does not answer
    /// (Ollama closed, timeout...), so the game can still be played.
    /// </remarks>
    public class HybridIntentParser : IIntentParser
    {
        private readonly LlmIntentParser _llm;
        private readonly Func<int, TradeOffer> _pendingOfferOf;

        /// <summary>Creates the parser.</summary>
        /// <param name="model">The language model that reads the messages.</param>
        /// <param name="pendingOfferOf">
        /// Bot id → the deal waiting for the human's answer, or null
        /// (<see cref="NegotiationSession.PendingBotOffer"/>). It can be null if there are never pending deals.
        /// </param>
        public HybridIntentParser(ILanguageModel model, Func<int, TradeOffer> pendingOfferOf)
        {
            _llm = new LlmIntentParser(model);
            _pendingOfferOf = pendingOfferOf;
        }

        /// <inheritdoc/>
        public async Task<ParsedIntent> ParseAsync(string humanText, int humanId, int botId, GameState state, CancellationToken ct) =>
            (await ParseWithSourceAsync(humanText, humanId, botId, ct)).Intent;

        /// <summary>Like <see cref="ParseAsync"/>, but also says whether the rules or the LLM answered.</summary>
        public async Task<(ParsedIntent Intent, bool UsedLlm)> ParseWithSourceAsync(string humanText, int humanId, int botId, CancellationToken ct)
        {
            TradeOffer pending = _pendingOfferOf?.Invoke(botId);
            RuleResult rules = RuleBasedIntentParser.Parse(humanText, humanId, botId, pending != null);
            bool absurd = rules.Confident && rules.Intent.Offer != null && !OfferValidator.IsSane(rules.Intent.Offer, out _);
            if (absurd || string.IsNullOrWhiteSpace(humanText))
            {
                // The LLM could only "fix" an absurd offer ("20 trigo por 1 mineral") into
                // something the human did not say.
                return (new ParsedIntent { Type = IntentType.Unknown }, false);
            }

            ParsedIntent intent = await _llm.ParseAsync(humanText, humanId, botId, PromptBuilder.DescribeOffer(pending), ct);
            if (intent == null)
            {
                // Cancelled: nobody is waiting for this answer, so do not act on it.
                return (ct.IsCancellationRequested ? new ParsedIntent { Type = IntentType.Unknown } : rules.Intent, false);
            }

            if (pending == null)
            {
                // With nothing waiting there is nothing to accept, reject or counter.
                if (intent.Type == IntentType.Accept || intent.Type == IntentType.Reject)
                {
                    intent.Type = IntentType.SmallTalk;
                }
                else if (intent.Type == IntentType.Counter)
                {
                    intent.Type = IntentType.Propose;
                }
            }

            return (intent, true);
        }
    }
}
