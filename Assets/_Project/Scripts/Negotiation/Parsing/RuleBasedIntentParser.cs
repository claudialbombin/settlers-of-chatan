using System;
using System.Collections.Generic;
using System.Linq;
using Chatan.Core;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Understands the usual trade sentences without the LLM. <see cref="HybridIntentParser"/> uses
    /// it to spot absurd offers and as a replacement when the LLM does not answer.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Offers are read word by word. Some phrases say who gives what comes next: "te doy" or
    /// "mi" (the human gives), "dame", "necesito" or "tu" (the human asks). "por" and "a cambio
    /// de" switch to the other side. Without any verb, "X por Y" means the human gives X.
    /// </para>
    /// <para>
    /// A wrong offer is worse than none, so anything doubtful is reported as not confident:
    /// negations, alternatives ("trigo o lana"), vague amounts ("algo de", "más") and
    /// numbers that do not belong to a resource.
    /// </para>
    /// </remarks>
    public static class RuleBasedIntentParser
    {
        private enum Side { None, Give, Ask }

        private const int MaxSmallTalkWords = 4;
        private const int MaxAcceptWords = 5;

        private static readonly string[][] GivePhrases = Phrases(
            "te doy", "te ofrezco", "te cambio", "te paso", "te vendo", "te daria", "doy", "ofrezco", "cambio",
            "vendo", "darte", "ofrecerte", "cambiar", "cambiarte", "yo", "mi", "mis");

        private static readonly string[][] AskPhrases = Phrases(
            "dame", "necesito", "quiero", "querria", "quisiera", "busco", "pido", "te pido", "compro", "te compro",
            "me das", "me des", "me darias", "me dieras", "me cambias", "me vendes", "me pasas", "me dejas",
            "me ofreces", "me hace falta", "me hacen falta", "me falta", "me faltan", "me interesa", "tu", "tus");

        private static readonly string[][] SwapPhrases = Phrases("a cambio de", "a cambio", "por");

        private static readonly string[][] NeedsPhrases = Phrases(
            "que necesitas", "que quieres", "que te falta", "que te hace falta", "que buscas", "que te interesa");

        private static readonly string[][] AcceptPhrases = Phrases(
            "acepto", "vale", "trato hecho", "hecho", "de acuerdo", "ok", "si claro", "perfecto");

        // Too ambiguous inside a longer sentence, clear on their own.
        private static readonly HashSet<string> AcceptWholeMessage = new HashSet<string> { "si", "trato", "venga", "dale" };

        private static readonly string[][] RejectPhrases = Phrases(
            "no gracias", "paso", "ni de broma", "ni hablar", "ni loco", "ni loca", "no me interesa", "rechazo", "mejor no");

        // "no sé" is a doubt, not an answer.
        private static readonly string[][] DoubtPhrases = Phrases("no se", "no lo se", "no entiendo", "no te entiendo", "por que no");

        // "vale, pero..." or "acepto si..." are not a yes.
        private static readonly HashSet<string> Conditions = new HashSet<string> { "pero", "si", "aunque", "cuando" };

        private static readonly HashSet<string> DoubtfulInAnswers = new HashSet<string>
        {
            "no", "ni", "nada", "nunca", "tampoco", "mas", "menos", "otro", "otra", "mejor", "solo"
        };

        private static readonly HashSet<string> DoubtfulInOffers = new HashSet<string>
        {
            "no", "ni", "sin", "nada", "nunca", "tampoco",                  // negations
            "o", "u",                                                       // alternatives
            "algo", "poco", "mas", "menos", "otro", "otra", "otros", "otras", "todo", "toda", "todos", "todas", "doble", "mitad",
            "para", "acepto", "rechazo", "cambiame"                         // the direction is not clear
        };

        private static readonly HashSet<string> Articles = new HashSet<string> { "un", "una", "uno" };

        /// <summary>Parses one message.</summary>
        /// <param name="raw">What the human wrote.</param>
        /// <param name="humanId">The human's player id.</param>
        /// <param name="botId">The bot's player id.</param>
        /// <param name="hasPendingBotOffer">
        /// Whether a deal is waiting for the human's answer. Without one there is nothing to
        /// accept or reject, and an offer is a Propose instead of a Counter.
        /// </param>
        public static RuleResult Parse(string raw, int humanId, int botId, bool hasPendingBotOffer)
        {
            string[] words = Split(ResourceLexicon.Normalize(raw));
            if (words.Length == 0)
            {
                return NotSure();
            }

            if (!words.Any(ResourceLexicon.Words.ContainsKey))
            {
                return ParseWithoutResources(words, raw.Contains("?"), hasPendingBotOffer);
            }

            if (!TryReadOffer(words, out ResourceBundle give, out ResourceBundle receive))
            {
                return NotSure();
            }

            return new RuleResult
            {
                Confident = true,
                Intent = new ParsedIntent
                {
                    Type = hasPendingBotOffer ? IntentType.Counter : IntentType.Propose,
                    Offer = new TradeOffer { FromPlayerId = humanId, ToPlayerId = botId, Give = give, Receive = receive }
                }
            };
        }

        /// <summary>
        /// Whether a yes or a no comes with nothing else: no resources, amounts, negations or conditions.
        /// </summary>
        internal static bool IsPlainAnswer(string raw)
        {
            string[] words = Split(ResourceLexicon.Normalize(raw));
            return !raw.Contains("?")
                   && !words.Any(w => ResourceLexicon.Words.ContainsKey(w) || IsNumber(w) || DoubtfulInAnswers.Contains(w))
                   && !words.Skip(1).Any(Conditions.Contains);
        }

        private static RuleResult ParseWithoutResources(string[] words, bool isQuestion, bool hasPending)
        {
            if (ContainsAny(words, NeedsPhrases))
            {
                return Sure(IntentType.AskNeeds);
            }

            if (hasPending)
            {
                if (ContainsAny(words, DoubtPhrases))
                {
                    return NotSure();
                }

                // Reject goes first: "no acepto" also contains "acepto".
                bool accepts = ContainsAny(words, AcceptPhrases) || (words.Length == 1 && AcceptWholeMessage.Contains(words[0]));
                if (words[0] == "no" || ContainsAny(words, RejectPhrases) || (accepts && words.Contains("no")))
                {
                    return Sure(IntentType.Reject);
                }

                if (accepts)
                {
                    bool clear = !isQuestion && words.Length <= MaxAcceptWords && !words.Skip(1).Any(Conditions.Contains);
                    return clear ? Sure(IntentType.Accept) : NotSure();
                }
            }

            // "te doy dos ovejitas" is short but it is not small talk.
            bool looksLikeTrade = words.Any(IsNumber) || ContainsAny(words, GivePhrases) || ContainsAny(words, AskPhrases);
            return words.Length <= MaxSmallTalkWords && !looksLikeTrade ? Sure(IntentType.SmallTalk) : NotSure();
        }

        private static bool TryReadOffer(string[] words, out ResourceBundle give, out ResourceBundle receive)
        {
            give = ResourceBundle.Empty;
            receive = ResourceBundle.Empty;
            if (words.Any(DoubtfulInOffers.Contains))
            {
                return false;
            }

            var side = Side.None;
            bool startsWithSwap = false;                    // "por 1 mineral te doy 2 trigo"
            ResourceBundle unplaced = ResourceBundle.Empty; // resources read before knowing the side

            int i = 0;
            while (i < words.Length)
            {
                if (words[i] == "por" && i + 1 < words.Length && words[i + 1] == "favor")
                {
                    i += 2;
                    continue;
                }

                int length = MatchAt(words, i, SwapPhrases);
                if (length > 0)
                {
                    if (side != Side.None)
                    {
                        side = Opposite(side);
                    }
                    else if (unplaced.IsEmpty)
                    {
                        startsWithSwap = true;
                    }
                    else if (startsWithSwap)
                    {
                        return false;
                    }
                    else
                    {
                        give += unplaced;
                        unplaced = ResourceBundle.Empty;
                        side = Side.Ask;
                    }

                    i += length;
                    continue;
                }

                int giveLength = MatchAt(words, i, GivePhrases);
                int askLength = MatchAt(words, i, AskPhrases);
                if (giveLength > 0 || askLength > 0)
                {
                    side = giveLength > askLength ? Side.Give : Side.Ask;
                    if (!unplaced.IsEmpty)
                    {
                        if (!startsWithSwap)
                        {
                            return false;   // "tengo trigo, dame mineral": is the grain offered or not?
                        }

                        Add(Opposite(side), unplaced, ref give, ref receive);
                        unplaced = ResourceBundle.Empty;
                    }

                    i += Math.Max(giveLength, askLength);
                    continue;
                }

                if (TryReadAmount(words, i, out ResourceBundle amount, out int used))
                {
                    if (side == Side.None)
                    {
                        unplaced += amount;
                    }
                    else
                    {
                        Add(side, amount, ref give, ref receive);
                    }

                    i += used;
                    continue;
                }

                if (IsNumber(words[i]) && !Articles.Contains(words[i]))
                {
                    return false;   // a number of something we did not understand
                }

                i++;
            }

            return unplaced.IsEmpty && !give.IsEmpty && !receive.IsEmpty;
        }

        /// <summary>Reads "trigo", "2 trigo", "dos de trigo" or "un par de ovejas" starting at <paramref name="i"/>.</summary>
        internal static bool TryReadAmount(string[] words, int i, out ResourceBundle amount, out int used)
        {
            int next = i;
            int quantity = 1;

            if (words[next] == "un" && next + 1 < words.Length && words[next + 1] == "par")
            {
                next++;
            }

            if (int.TryParse(words[next], out int digits))
            {
                quantity = digits;
                next++;
            }
            else if (ResourceLexicon.Numbers.TryGetValue(words[next], out int number))
            {
                quantity = number;
                next++;
            }

            if (next > i && next < words.Length && words[next] == "de")
            {
                next++;
            }

            if (next < words.Length && ResourceLexicon.Words.TryGetValue(words[next], out ResourceType type))
            {
                amount = ResourceBundle.Of(type, quantity);
                used = next - i + 1;
                return true;
            }

            amount = ResourceBundle.Empty;
            used = 0;
            return false;
        }

        private static void Add(Side side, ResourceBundle amount, ref ResourceBundle give, ref ResourceBundle receive)
        {
            if (side == Side.Give)
            {
                give += amount;
            }
            else
            {
                receive += amount;
            }
        }

        private static Side Opposite(Side side) => side == Side.Give ? Side.Ask : Side.Give;

        // "2x" counts too: it starts with a digit even if it does not parse.
        private static bool IsNumber(string word) => char.IsDigit(word[0]) || ResourceLexicon.Numbers.ContainsKey(word);

        private static bool ContainsAny(string[] words, string[][] phrases)
        {
            for (int i = 0; i < words.Length; i++)
            {
                if (MatchAt(words, i, phrases) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Words of the longest phrase that starts at <paramref name="start"/>, or 0.</summary>
        private static int MatchAt(string[] words, int start, string[][] phrases)
        {
            int best = 0;
            foreach (string[] phrase in phrases)
            {
                if (phrase.Length > best && start + phrase.Length <= words.Length
                    && phrase.SequenceEqual(words.Skip(start).Take(phrase.Length)))
                {
                    best = phrase.Length;
                }
            }

            return best;
        }

        private static string[][] Phrases(params string[] phrases) => phrases.Select(Split).ToArray();

        private static string[] Split(string text) => text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        private static RuleResult Sure(IntentType type) =>
            new RuleResult { Confident = true, Intent = new ParsedIntent { Type = type } };

        private static RuleResult NotSure() =>
            new RuleResult { Confident = false, Intent = new ParsedIntent { Type = IntentType.Unknown } };
    }
}
