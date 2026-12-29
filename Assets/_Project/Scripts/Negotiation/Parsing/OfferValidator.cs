using Chatan.Core;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Last check before an offer read from text reaches the evaluator.
    /// </summary>
    /// <remarks>
    /// It only checks that the offer makes sense, not that the players own the cards: the
    /// <see cref="TradeEvaluator"/> does that, so the bot can answer "no tienes eso".
    /// </remarks>
    public static class OfferValidator
    {
        /// <summary>Most cards allowed on each side of an offer.</summary>
        public const int MaxUnitsPerSide = 7;

        /// <summary>True when the offer makes sense.</summary>
        /// <param name="offer">The offer to check. Null is not sane.</param>
        /// <param name="why">What is wrong, in Spanish, or null when it is fine.</param>
        public static bool IsSane(TradeOffer offer, out string why)
        {
            why = Problem(offer);
            return why == null;
        }

        private static string Problem(TradeOffer offer)
        {
            if (offer == null)
            {
                return "sin oferta";
            }

            // Amount by amount first: with huge numbers from the LLM, Total could overflow.
            foreach (ResourceType type in ResourceBundle.AllTypes)
            {
                int give = offer.Give[type];
                int receive = offer.Receive[type];
                if (give < 0 || receive < 0)
                {
                    return "cantidades negativas";
                }

                if (give > MaxUnitsPerSide || receive > MaxUnitsPerSide)
                {
                    return "cantidades exageradas";
                }

                if (give > 0 && receive > 0)
                {
                    return $"das y pides {ResourceNames.ToSpanish(type)} a la vez";
                }
            }

            if (offer.Give.IsEmpty || offer.Receive.IsEmpty)
            {
                return "falta lo que das o lo que pides";
            }

            if (offer.Give.Total > MaxUnitsPerSide || offer.Receive.Total > MaxUnitsPerSide)
            {
                return "cantidades exageradas";
            }

            return null;
        }
    }
}
