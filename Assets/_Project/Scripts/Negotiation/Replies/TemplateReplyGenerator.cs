using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Chatan.AI;
using Chatan.LLM;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Answers with the canned lines of <see cref="ReplyTemplates"/>. It never fails, so the
    /// whole game can be played without a language model.
    /// </summary>
    public class TemplateReplyGenerator : IReplyGenerator
    {
        /// <summary>Said when there is no line at all for the situation.</summary>
        public const string LastResort = "Mmm.";

        private readonly ReplyTemplates _templates;
        private readonly Random _random;
        private string _lastLine;

        /// <summary>Creates the generator.</summary>
        /// <param name="templates">The canned lines.</param>
        /// <param name="seed">Seed for choosing lines, so runs are reproducible.</param>
        public TemplateReplyGenerator(ReplyTemplates templates, int seed = 0)
        {
            _templates = templates;
            _random = new Random(seed);
        }

        /// <inheritdoc/>
        public Task<string> GenerateAsync(ReplyContext context, CancellationToken ct) => Task.FromResult(Generate(context));

        /// <summary>Picks a line for the context and fills it in. It avoids saying the same line twice in a row.</summary>
        public string Generate(ReplyContext context)
        {
            PersonalityId? id = context.Personality != null ? context.Personality.id : (PersonalityId?)null;
            IReadOnlyList<string> lines = _templates != null
                ? _templates.LinesFor(id, SituationOf(context))
                : Array.Empty<string>();
            if (lines.Count == 0)
            {
                return LastResort;
            }

            List<string> fresh = lines.Where(l => l != _lastLine).ToList();
            _lastLine = fresh.Count > 0 ? fresh[_random.Next(fresh.Count)] : lines[0];
            return Fill(_lastLine, context);
        }

        /// <summary>What the bot has to express in this context.</summary>
        public static ReplySituation SituationOf(ReplyContext context)
        {
            if (context.SessionClosing)
            {
                return ReplySituation.Closing;
            }

            if (context.Decision != null)
            {
                return context.Decision.Type switch
                {
                    TradeDecisionType.Accept => ReplySituation.Accept,
                    TradeDecisionType.Counter => ReplySituation.Counter,
                    _ => context.Decision.Reason switch
                    {
                        TradeReason.DontHaveIt => ReplySituation.BotLacksIt,
                        TradeReason.YouDontHaveIt => ReplySituation.HumanLacksIt,
                        _ => ReplySituation.Reject
                    }
                };
            }

            return context.HumanIntent switch
            {
                IntentType.Accept when context.OfferOnTable != null => ReplySituation.Confirmed,
                IntentType.Accept => ReplySituation.SmallTalk,
                IntentType.Reject => ReplySituation.HumanRejected,
                IntentType.AskNeeds => ReplySituation.AskNeeds,
                IntentType.SmallTalk => ReplySituation.SmallTalk,
                _ => ReplySituation.NotUnderstood
            };
        }

        /// <summary>Replaces the placeholders and starts with a capital letter.</summary>
        public static string Fill(string line, ReplyContext context)
        {
            TradeOffer offer = context.OfferOnTable;
            TradeOffer counter = context.CounterOffer;
            string text = line
                .Replace("{give}", offer != null ? PromptBuilder.Spanish(offer.Give) : "eso")
                .Replace("{receive}", offer != null ? PromptBuilder.Spanish(offer.Receive) : "eso")
                .Replace("{counterGive}", counter != null ? PromptBuilder.Spanish(counter.Give) : "algo más")
                .Replace("{counterReceive}", counter != null ? PromptBuilder.Spanish(counter.Receive) : "lo mío")
                .Replace("{name}", context.Personality != null ? context.Personality.displayName : "yo");
            return text.Length > 0 ? char.ToUpperInvariant(text[0]) + text.Substring(1) : text;
        }
    }
}
