using System;
using System.Collections.Generic;
using System.Linq;
using Chatan.Core;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Finds out whether a bot's sentence swaps the two sides of a deal: "te doy 3 trigos" when
    /// it should get them.
    /// </summary>
    /// <remarks>
    /// It looks at verbs followed by a resource, and at what comes after "por" or "a cambio de".
    /// Bare amounts ("3 trigos por 1 mineral") say nothing about who gives what.
    /// </remarks>
    internal static class DealDirection
    {
        // All without accents: they are compared with normalized text.
        private static readonly string[][] BotGives = Phrases(
            "te doy", "te dare", "te daria", "te ofrezco", "te entrego", "te regalo", "te concedo", "te cambio", "te paso",
            "te vendo", "doy", "ofrezco", "toma", "yo pongo");

        private static readonly string[][] BotGets = Phrases(
            "dame", "me das", "me des", "me daras", "me dieras", "me darias", "me ofreces", "me entregas", "me pasas",
            "me dejas", "te pido", "recibo", "tu pones");

        // "Necesito mineral" can be a reason to refuse, so these need the other half of the deal to count.
        private static readonly string[][] BotWants = Phrases("quiero", "necesito", "busco", "pido");

        // Refusing, "me quedo con mi mineral" is right. Accepting, it is the wrong side.
        private static readonly string[][] BotKeeps = Phrases("me quedo con", "me quedo", "me llevo", "tomo", "tomare");

        private static readonly string[][] Swaps = Phrases("a cambio de", "por", "contra");

        private static readonly HashSet<string> Negations = new HashSet<string> { "no", "ni", "nunca", "jamas", "tampoco", "sin" };

        // Words that may stand between the verb and the resource: "te doy ese único mineral".
        private static readonly HashSet<string> Fillers = new HashSet<string>
        {
            "un", "una", "uno", "el", "la", "los", "las", "ese", "esa", "esos", "esas", "este", "esta", "estos", "estas",
            "mi", "mis", "tu", "tus", "solo", "unico", "unica", "al", "menos", "ahora", "mismo", "a", "ti", "mas"
        };

        /// <summary>True when the sentence clearly says the deal the wrong way round.</summary>
        /// <param name="sentence">One sentence of the bot.</param>
        /// <param name="deal">The real deal, from the human's side.</param>
        /// <param name="accepting">Whether the bot is accepting the deal.</param>
        public static bool IsBackwards(string sentence, TradeOffer deal, bool accepting)
        {
            string[] words = ResourceLexicon.Normalize(sentence).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                if (IsNegated(words, i))
                {
                    continue;
                }

                if (Reads(words, i, BotGives, deal.Receive, deal.Give, false)
                    || Reads(words, i, BotGets, deal.Give, deal.Receive, false)
                    || Reads(words, i, BotWants, deal.Give, deal.Receive, true)
                    || (accepting && Reads(words, i, BotKeeps, deal.Give, deal.Receive, false)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a verb starts at <paramref name="start"/> and what follows is on the wrong side.</summary>
        private static bool Reads(
            string[] words, int start, string[][] verbs, ResourceBundle right, ResourceBundle wrong, bool needsBoth)
        {
            int length = MatchAt(words, start, verbs);
            if (length == 0)
            {
                return false;
            }

            int next = start + length;
            bool firstIsWrong = false;
            if (TryReadNext(words, ref next, out ResourceBundle first))
            {
                firstIsWrong = IsOnlyIn(first, wrong, right);
                if (firstIsWrong && !needsBoth)
                {
                    return true;
                }
            }
            else if (next < words.Length && (int.TryParse(words[next], out _) || ResourceLexicon.Numbers.ContainsKey(words[next])))
            {
                next++;   // "ofrezco tres a cambio de un mineral"
            }

            int swap = MatchAt(words, next, Swaps);
            if (swap == 0)
            {
                return false;
            }

            next += swap;
            bool secondIsWrong = TryReadNext(words, ref next, out ResourceBundle second) && IsOnlyIn(second, right, wrong);
            return secondIsWrong && (firstIsWrong || !needsBoth);
        }

        private static bool TryReadNext(string[] words, ref int next, out ResourceBundle amount)
        {
            for (int i = next; i < words.Length; i++)
            {
                if (RuleBasedIntentParser.TryReadAmount(words, i, out amount, out int used))
                {
                    next = i + used;
                    return true;
                }

                if (!Fillers.Contains(words[i]))
                {
                    break;
                }
            }

            amount = ResourceBundle.Empty;
            return false;
        }

        private static bool IsOnlyIn(ResourceBundle amount, ResourceBundle side, ResourceBundle other) =>
            ResourceBundle.AllTypes.Any(type => amount[type] > 0 && side[type] > 0 && other[type] == 0);

        private static bool IsNegated(string[] words, int verb) =>
            words.Skip(Math.Max(0, verb - 2)).Take(Math.Min(2, verb)).Any(Negations.Contains);

        private static int MatchAt(string[] words, int start, string[][] phrases) =>
            phrases.Where(phrase => phrase.SequenceEqual(words.Skip(start).Take(phrase.Length)))
                .Select(phrase => phrase.Length)
                .DefaultIfEmpty(0)
                .Max();

        private static string[][] Phrases(params string[] phrases) => phrases.Select(phrase => phrase.Split(' ')).ToArray();
    }
}
