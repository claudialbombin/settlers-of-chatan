using System.Linq;
using Chatan.Core;
using Chatan.Negotiation;

namespace Chatan.Dev
{
    /// <summary>
    /// Swaps the cards of an accepted trade on the fake state, until the rules have their own executor.
    /// </summary>
    public class FakeTradeExecutor : ITradeExecutor
    {
        /// <inheritdoc />
        public bool CanExecute(TradeOffer offer, GameState state)
        {
            if (offer == null || state == null || !offer.IsValidShape || state.Phase != GamePhase.Main)
            {
                return false;
            }

            PlayerState from = Find(state, offer.FromPlayerId);
            PlayerState to = Find(state, offer.ToPlayerId);
            return from != null && to != null && from.Resources.Contains(offer.Give) && to.Resources.Contains(offer.Receive);
        }

        /// <inheritdoc />
        public void Execute(TradeOffer offer, GameState state)
        {
            if (!CanExecute(offer, state))
            {
                return;
            }

            PlayerState from = Find(state, offer.FromPlayerId);
            PlayerState to = Find(state, offer.ToPlayerId);
            from.Resources = from.Resources - offer.Give + offer.Receive;
            to.Resources = to.Resources - offer.Receive + offer.Give;
            GameEvents.RaiseStateChanged(state);
        }

        private static PlayerState Find(GameState state, int id) => state.Players.FirstOrDefault(p => p.Id == id);
    }
}
