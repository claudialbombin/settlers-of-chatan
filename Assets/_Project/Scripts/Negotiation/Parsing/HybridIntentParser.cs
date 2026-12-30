using System;
using System.Threading;
using System.Threading.Tasks;
using Chatan.Core;
using Chatan.LLM;

namespace Chatan.Negotiation
{
    /// <summary>
    /// The parser the game uses. Every message goes to the LLM, except absurd offers, empty messages
    /// and, if there is a classifier, the ones it is sure about.
    /// </summary>
    /// <remarks>
    /// The rules only spot the absurd offers and stand in for the LLM when it does not answer
    /// (Ollama closed, timeout...), so the game can still be played. The classifier only knows what kind of
    /// message it is, so the amounts of an offer come from the rules; if they cannot read them, the LLM does.
    /// </remarks>
    public class HybridIntentParser : IIntentParser
    {
        /// <summary>Below this probability the classifier is not trusted.</summary>
        public const float MinConfidence = 0.85f;

        private readonly LlmIntentParser _llm;
        private readonly Func<int, TradeOffer> _pendingOfferOf;
        private readonly IIntentClassifier _classifier;

        /// <summary>Creates the parser.</summary>
        /// <param name="model">The language model that reads the messages.</param>
        /// <param name="pendingOfferOf">
        /// Bot id → the deal waiting for the human's answer, or null
        /// (<see cref="NegotiationSession.PendingBotOffer"/>). It can be null if there are never pending deals.
        /// </param>
        /// <param name="classifier">Answers the easy messages without the LLM, or null to always use the LLM.</param>
        public HybridIntentParser(ILanguageModel model, Func<int, TradeOffer> pendingOfferOf, IIntentClassifier classifier = null)
        {
            _llm = new LlmIntentParser(model);
            _pendingOfferOf = pendingOfferOf;
            _classifier = classifier;
        }

        /// <inheritdoc/>
        public async Task<ParsedIntent> ParseAsync(string humanText, int humanId, int botId, GameState state, CancellationToken ct) =>
            (await ParseWithSourceAsync(humanText, humanId, botId, ct)).Intent;

        /// <summary>Like <see cref="ParseAsync"/>, but also says who understood the message.</summary>
        public async Task<(ParsedIntent Intent, ParseSource Source)> ParseWithSourceAsync(string humanText, int humanId, int botId, CancellationToken ct)
        {
            TradeOffer pending = _pendingOfferOf?.Invoke(botId);
            RuleResult rules = RuleBasedIntentParser.Parse(humanText, humanId, botId, pending != null);
            bool absurd = rules.Confident && rules.Intent.Offer != null && !OfferValidator.IsSane(rules.Intent.Offer, out _);
            if (absurd || string.IsNullOrWhiteSpace(humanText))
            {
                // The LLM could only "fix" an absurd offer ("20 trigo por 1 mineral") into
                // something the human did not say.
                return (new ParsedIntent { Type = IntentType.Unknown }, ParseSource.Rules);
            }

            ParsedIntent easy = Classify(humanText, rules);
            if (easy != null)
            {
                return (WithoutPending(easy, pending), ParseSource.Classifier);
            }

            ParsedIntent intent = await _llm.ParseAsync(humanText, humanId, botId, PromptBuilder.DescribeOffer(pending), ct);
            if (intent == null)
            {
                // Cancelled: nobody is waiting for this answer, so do not act on it.
                return (ct.IsCancellationRequested ? new ParsedIntent { Type = IntentType.Unknown } : rules.Intent, ParseSource.Rules);
            }

            return (WithoutPending(intent, pending), ParseSource.Llm);
        }

        // Null when the LLM has to read the message.
        private ParsedIntent Classify(string humanText, RuleResult rules)
        {
            if (_classifier == null)
            {
                return null;
            }

            (IntentType type, float confidence) = _classifier.Classify(humanText);
            if (confidence < MinConfidence || type == IntentType.Unknown)
            {
                // "Unknown" also covers requests and doubts ("necesito trigo"), which the LLM may understand.
                return null;
            }

            bool isOffer = type == IntentType.Propose || type == IntentType.Counter;
            if (isOffer || (rules.Confident && rules.Intent.Offer != null))
            {
                // Only when both agree that it is an offer: the network cannot tell what is given.
                return isOffer && rules.Confident && rules.Intent.Offer != null ? rules.Intent : null;
            }

            // Accepting closes a deal, so "acepto, pero dame 2 trigos" must never count as a plain yes.
            return type == IntentType.Accept && !RuleBasedIntentParser.IsPlainAnswer(humanText)
                ? null
                : new ParsedIntent { Type = type };
        }

        // With nothing waiting there is nothing to accept, reject or counter.
        private static ParsedIntent WithoutPending(ParsedIntent intent, TradeOffer pending)
        {
            if (pending == null)
            {
                if (intent.Type == IntentType.Accept || intent.Type == IntentType.Reject)
                {
                    intent.Type = IntentType.SmallTalk;
                }
                else if (intent.Type == IntentType.Counter)
                {
                    intent.Type = IntentType.Propose;
                }
            }

            return intent;
        }
    }
}
