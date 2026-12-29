using Chatan.Core;
using Chatan.Dev;
using Chatan.Negotiation;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Tests for <see cref="FakeTradeExecutor"/>. The human has 2 grain and Bot Azul 3 ore.</summary>
    public class FakeTradeExecutorTests
    {
        private readonly FakeTradeExecutor _executor = new FakeTradeExecutor();
        private GameState _state;

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
            _state = FakeGameStateFactory.Create();
            _state.Phase = GamePhase.Main;
        }

        [TearDown]
        public void TearDown() => GameEvents.ClearAll();

        private static TradeOffer Offer(int grain, int ore) => new TradeOffer
        {
            FromPlayerId = 0, ToPlayerId = 1, Give = new ResourceBundle(grain: grain), Receive = new ResourceBundle(ore: ore)
        };

        [Test]
        public void Execute_SwapsTheCardsAndAnnouncesIt()
        {
            int announced = 0;
            GameEvents.StateChanged += _ => announced++;

            _executor.Execute(Offer(2, 1), _state);

            Assert.AreEqual(new ResourceBundle(2, 1, 3, 0, 1), _state.Players[0].Resources);
            Assert.AreEqual(new ResourceBundle(1, 2, 0, 3, 2), _state.Players[1].Resources);
            Assert.AreEqual(1, announced);
        }

        [TestCase(3, 1)]
        [TestCase(1, 4)]
        public void WithoutTheCards_NothingMoves(int grain, int ore)
        {
            ResourceBundle before = _state.Players[0].Resources;

            _executor.Execute(Offer(grain, ore), _state);

            Assert.IsFalse(_executor.CanExecute(Offer(grain, ore), _state));
            Assert.AreEqual(before, _state.Players[0].Resources);
        }

        [Test]
        public void OutsideTheMainPhase_CannotTrade()
        {
            _state.Phase = GamePhase.Roll;

            Assert.IsFalse(_executor.CanExecute(Offer(2, 1), _state));
        }
    }
}
