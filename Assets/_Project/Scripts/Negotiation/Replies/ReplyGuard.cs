using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Chatan.Core;
using Chatan.LLM;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Checks what the language model wrote before the player sees it. A sentence that
    /// contradicts the decision is thrown away; the decision never changes.
    /// </summary>
    /// <remarks>
    /// It looks for clear mistakes, not for every possible one: a deal said the wrong way round
    /// is only noticed with the usual verbs (see <see cref="DealDirection"/>). The offer in the popup is always the real one.
    /// </remarks>
    public static class ReplyGuard
    {
        /// <summary>Longest answer allowed in the chat.</summary>
        public const int MaxChars = 220;

        // All without accents: they are compared with normalized text.
        private static readonly string[] AcceptPhrases =
            { "acepto", "aceptado", "trato hecho", "trato cerrado", "hay trato", "de acuerdo" };

        private static readonly string[] RejectPhrases =
        {
            "rechazo", "rechazado", "ni hablar", "ni de broma", "ni loco", "ni loca", "ni lo suenes",
            "no hay trato", "no puedo aceptar", "no vale", "no me vale", "paso de"
        };

        // Accepting, it can be about something else: "acepto, la madera no me interesa".
        private const string NotInterested = "no me interesa";

        // Too common inside other sentences ("eso no vale nada", "paso a paso"): only on their own.
        private static readonly HashSet<string> AcceptAlone = new HashSet<string> { "vale", "hecho" };
        private static readonly HashSet<string> RejectAlone = new HashSet<string> { "paso", "yo paso" };

        private static readonly HashSet<string> Negations = new HashSet<string> { "no", "ni", "nunca", "jamas", "tampoco", "sin", "ningun", "ninguna" };

        private static readonly string[] OutOfCharacter =
            { "como ia", "una ia", "modelo de lenguaje", "inteligencia artificial", "json", "decision accept", "decision reject", "decision counter" };

        // A figure right after one of these is a price even without a resource: "quiero al menos tres".
        // Other figures are just talk: "sin pensarlo dos veces", "si sale un 7".
        private static readonly Regex Demand = new Regex(
            @"\b(?:menos|minimo|dame|darme|das|quiero|necesito|busco|pido|exijo|ofrece|ofreceme|paga|pagame)(?: los| las| otros| otras)? (\w+)");

        // A clause and the punctuation that ends it.
        private static readonly Regex Clause = new Regex(@"([^.,;:!?¡¿…\n]+)([.,;:!?…\n]?)");

        private static readonly Regex Sentence = new Regex(@"[^.;:!?¡¿…\n]+");

        /// <summary>True when the answer can be shown.</summary>
        /// <param name="reply">What the model wrote.</param>
        /// <param name="context">What it was asked to express.</param>
        /// <param name="why">Why it cannot be shown, in Spanish, or null.</param>
        public static bool IsAcceptable(string reply, ReplyContext context, out string why)
        {
            why = Problem(reply, context);
            return why == null;
        }

        private static string Problem(string reply, ReplyContext context)
        {
            if (string.IsNullOrWhiteSpace(reply))
            {
                return "vacía";
            }

            if (reply.Length > MaxChars)
            {
                return "demasiado larga";
            }

            string text = ResourceLexicon.Normalize(reply);
            string leaked = OutOfCharacter.FirstOrDefault(p => HasPhrase(text, p));
            if (leaked != null || reply.Contains("{"))
            {
                return $"se sale del personaje ({leaked ?? "{"})";
            }

            return WrongDecision(reply, text, context) ?? WrongAmount(text, context) ?? WrongDirection(reply, context);
        }

        private static string WrongDecision(string reply, string text, ReplyContext context)
        {
            ReadStance(reply, out bool accepts, out bool rejects);

            switch (TemplateReplyGenerator.SituationOf(context))
            {
                case ReplySituation.Accept:
                case ReplySituation.Confirmed:
                    return rejects ? "dice que rechaza, pero hay trato" : null;

                case ReplySituation.Counter:
                    // "acepto si me das 3" is a fine counter-offer; "¡trato hecho!" is not.
                    bool conditional = HasPhrase(text, "si") || HasPhrase(text, "pero");
                    return accepts && !conditional ? "dice que acepta, pero es una contraoferta" : null;

                default:
                    return accepts && !rejects ? "dice que acepta, pero no hay trato" : null;
            }
        }

        private static void ReadStance(string reply, out bool accepts, out bool rejects)
        {
            accepts = false;
            rejects = false;
            foreach (Match match in Clause.Matches(reply))
            {
                string clause = ResourceLexicon.Normalize(match.Groups[1].Value);
                if (match.Groups[2].Value == "?")
                {
                    continue;   // "¿trato hecho?" decides nothing
                }

                rejects |= RejectAlone.Contains(clause) || RejectPhrases.Any(p => HasPhrase(clause, p));
                accepts |= AcceptAlone.Contains(clause);
                foreach (string phrase in AcceptPhrases.Where(p => HasPhrase(clause, p)))
                {
                    string before = (" " + clause).Substring(0, (" " + clause + " ").IndexOf(" " + phrase + " ", StringComparison.Ordinal));
                    if (before.Split(' ').Any(Negations.Contains))
                    {
                        rejects = true;
                    }
                    else
                    {
                        accepts = true;
                    }
                }
            }

            rejects |= !accepts && HasPhrase(ResourceLexicon.Normalize(reply), NotInterested);
        }

        private static string WrongAmount(string text, ReplyContext context)
        {
            // Bluffers may lie about what they have, but a counter-offer has to be the real one.
            bool mayBluff = context.Personality != null && context.Personality.bluffing > PromptBuilder.BluffThreshold;
            if (mayBluff && context.CounterOffer == null)
            {
                return null;
            }

            string[] words = text.Split(' ');
            int i = 0;
            while (i < words.Length)
            {
                if (!RuleBasedIntentParser.TryReadAmount(words, i, out ResourceBundle amount, out int used))
                {
                    i++;
                    continue;
                }

                // "el trigo" or "una oveja" are often just talk; "3 trigos" is a figure.
                bool isFigure = used > 1 && (!IsArticle(words[i]) || words[i + 1] == "par");
                if (isFigure && !IsInTheDeal(amount, context))
                {
                    return $"menciona {PromptBuilder.Spanish(amount)}, que no está en la oferta";
                }

                i += used;
            }

            foreach (Match demand in Demand.Matches(text))
            {
                string word = demand.Groups[1].Value;
                bool isNumber = int.TryParse(word, out int figure) || ResourceLexicon.Numbers.TryGetValue(word, out figure);
                if (isNumber && !IsArticle(word) && !ResourceBundle.AllTypes.Any(t => IsInTheDeal(ResourceBundle.Of(t, figure), context)))
                {
                    return $"pide {word}, que no está en la oferta";
                }
            }

            return null;
        }

        private static string WrongDirection(string reply, ReplyContext context)
        {
            TradeOffer deal = context.CounterOffer ?? context.OfferOnTable;
            if (deal == null)
            {
                return null;
            }

            ReplySituation situation = TemplateReplyGenerator.SituationOf(context);
            bool accepting = situation == ReplySituation.Accept || situation == ReplySituation.Confirmed;
            return Sentence.Matches(reply).Cast<Match>().Any(m => DealDirection.IsBackwards(m.Value, deal, accepting))
                ? "dice el trato al revés"
                : null;
        }

        private static bool IsInTheDeal(ResourceBundle amount, ReplyContext context)
        {
            TradeOffer offer = context.OfferOnTable;
            TradeOffer counter = context.CounterOffer;
            foreach (ResourceType type in ResourceBundle.AllTypes)
            {
                int said = amount[type];
                if (said == 0)
                {
                    continue;
                }

                bool inOffer = offer != null && (offer.Give[type] == said || offer.Receive[type] == said);
                bool inCounter = counter != null && (counter.Give[type] == said || counter.Receive[type] == said);

                // "dame 2 trigos más": the difference between both offers.
                bool isDifference = offer != null && counter != null && counter.Give[type] - offer.Give[type] == said;
                return inOffer || inCounter || isDifference;
            }

            return false;   // "0 trigos"
        }

        private static bool IsArticle(string word) => word == "un" || word == "una" || word == "uno";

        private static bool HasPhrase(string text, string phrase) =>
            (" " + text + " ").IndexOf(" " + phrase + " ", StringComparison.Ordinal) >= 0;
    }
}
