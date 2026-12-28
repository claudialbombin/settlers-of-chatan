using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Chatan.AI;
using Chatan.Core;
using Chatan.Dev;
using Chatan.Negotiation;
using NUnit.Framework;
using UnityEngine;

namespace Chatan.Tests
{
    /// <summary>
    /// Tests for <see cref="NegotiationChat"/> with the real session and evaluator. The parser is
    /// the rules one and the replies can be held back, to act while the bot is thinking.
    /// </summary>
    public class NegotiationChatTests
    {
        private const int Human = FakeGameStateFactory.HumanId;
        private const int Bot = 1;
        private const string GoodOffer = "te doy 2 trigo por 1 mineral";
        private const string BadOffer = "te doy 1 trigo por 3 mineral";

        private sealed class RulesParser : IIntentParser
        {
            public Func<int, TradeOffer> Pending;

            public Task<ParsedIntent> ParseAsync(string text, int humanId, int botId, GameState s, CancellationToken ct) =>
                Task.FromResult(RuleBasedIntentParser.Parse(text, humanId, botId, Pending(botId) != null).Intent);
        }

        private sealed class HeldReplies : IReplyGenerator
        {
            public TaskCompletionSource<string> Held;

            public Task<string> GenerateAsync(ReplyContext context, CancellationToken ct) =>
                Held != null ? Held.Task : Task.FromResult("respuesta");
        }

        private GameState _state;
        private PersonalityProfile _personality;
        private RelationshipBook _book;
        private HeldReplies _replies;
        private NegotiationChat _chat;
        private List<Exception> _errors;

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
            _state = FakeGameStateFactory.Create();
            _state.Phase = GamePhase.Main;
            _personality = ScriptableObject.CreateInstance<PersonalityProfile>();
            _personality.randomness = 0f;
            _personality.greed = 0f;
            _personality.cooperation = 1f;
            _personality.maxNegotiationRounds = 2;

            var registry = new BotPersonalityRegistry(
                new Dictionary<int, PersonalityProfile> { [1] = _personality, [2] = _personality }, 1);
            _book = new RelationshipBook(registry);
            _replies = new HeldReplies();
            _errors = new List<Exception>();

            var evaluator = new TradeEvaluator(new SimpleResourceValuator(), 1);
            var counter = new CounterOfferGenerator(evaluator);
            var parser = new RulesParser();
            var manager = new NegotiationManager(id => new NegotiationSession(
                Human, id, _personality, _book.For(id), parser, evaluator, counter, _replies));
            parser.Pending = id => manager.Peek(id)?.PendingBotOffer;
            _chat = new NegotiationChat(Human, manager, new FakeTradeExecutor(), _book, _errors.Add);
            _chat.Subscribe();
            GameEvents.RaiseStateChanged(_state);
        }

        [TearDown]
        public void TearDown()
        {
            _chat.Unsubscribe();
            GameEvents.ClearAll();
            UnityEngine.Object.DestroyImmediate(_personality);
        }

        private void Send(string text, int bot = Bot) => _chat.SendAsync(bot, text).GetAwaiter().GetResult();

        private string LastText(int bot = Bot) => _chat.MessagesWith(bot).Last().Text;

        private void EndTurn()
        {
            _state.CurrentPlayerIndex = 1;
            GameEvents.RaiseStateChanged(_state);
        }

        [Test]
        public void AcceptedOffer_WaitsForTheHumanBeforeMovingCards()
        {
            Send(GoodOffer);

            Assert.AreEqual(new ResourceBundle(grain: 2), _chat.OfferFrom(Bot).Give);
            Assert.IsFalse(_chat.IsCounterOffer(Bot));
            Assert.AreEqual(2, _state.Players[Human].Resources.Grain);
        }

        [Test]
        public void ButtonAndText_BothCloseTheDeal([Values] bool withButton)
        {
            Send(GoodOffer);
            if (withButton)
            {
                _chat.AcceptOffer(Bot);
            }
            else
            {
                Send("acepto");
            }

            Assert.AreEqual("Trato cerrado: das 2 trigos y recibes 1 mineral.", LastText());
            Assert.AreEqual(0, _state.Players[Human].Resources.Grain);
            Assert.AreEqual(1, _state.Players[Human].Resources.Ore);
            Assert.IsNull(_chat.OfferFrom(Bot));
            Assert.Greater(_book.For(Bot).Get(Human), 0f);
        }

        [Test]
        public void RejectButton_DropsTheOfferAndTheBotRemembers()
        {
            Send(GoodOffer);
            _chat.RejectOffer(Bot);

            Assert.IsNull(_chat.OfferFrom(Bot));
            Assert.AreEqual(NegotiationChat.OfferRejected, LastText());
            Assert.Less(_book.For(Bot).Get(Human), 0f);
        }

        [Test]
        public void CardsSpentMeanwhile_TheDealIsNotDone()
        {
            Send(GoodOffer);
            _state.Players[Human].Resources = ResourceBundle.Empty;

            Assert.IsFalse(_chat.HumanCanPay(_chat.OfferFrom(Bot)));
            _chat.AcceptOffer(Bot);

            Assert.AreEqual(_chat.BluffText(Bot), LastText());
            Assert.AreEqual(3, _state.Players[Bot].Resources.Ore);
        }

        [Test]
        public void OfferingMoreThanYouHave_AngersTheBotAtTheEnd([Values] bool withButton)
        {
            Send("te doy 3 trigo por 1 mineral");   // the human holds 2

            Assert.IsNotNull(_chat.OfferFrom(Bot));
            Assert.IsFalse(_chat.HumanCanPay(_chat.OfferFrom(Bot)));

            Assert.AreEqual(0f, _book.For(Bot).Get(Human), "it does not know yet");

            if (withButton)
            {
                _chat.AcceptOffer(Bot);
            }
            else
            {
                Send("acepto");
            }

            Assert.AreEqual(_chat.BluffText(Bot), LastText());
            Assert.AreEqual(2, _state.Players[Human].Resources.Grain);
            Assert.AreEqual(
                RelationshipMemory.ScaledDelta(RelationshipEventType.BluffedInTrade, _personality.grudge),
                _book.For(Bot).Get(Human), 0.0001f);
            Assert.AreEqual(0f, _book.For(2).Get(Human), "only the bot that was fooled minds");
        }

        [Test]
        public void CounterOfferYouCannotPay_IsNotABluff()
        {
            SendUntilCounter();
            _state.Players[Human].Resources = ResourceBundle.Empty;
            _chat.AcceptOffer(Bot);

            Assert.AreEqual(NegotiationChat.CannotPay, LastText());
            Assert.AreEqual(0f, _book.For(Bot).Get(Human));
        }

        [Test]
        public void RejectingTheCounterOffer_DoesNotBotherTheBot()
        {
            SendUntilCounter();
            _chat.RejectOffer(Bot);

            Assert.IsNull(_chat.OfferFrom(Bot));
            Assert.AreEqual(0f, _book.For(Bot).Get(Human));
        }

        private void SendUntilCounter()
        {
            Send("te doy 1 lana por 2 mineral");
            Assert.IsTrue(_chat.IsCounterOffer(Bot));
            Assert.IsNotNull(_chat.OfferFrom(Bot));
        }

        [Test]
        public void TheBotLosingItsCards_AlsoStopsTheDeal()
        {
            Send(GoodOffer);
            _state.Players[Bot].Resources = ResourceBundle.Empty;
            _chat.AcceptOffer(Bot);

            Assert.AreEqual(NegotiationChat.CannotExecute, LastText());
        }

        [Test]
        public void NoRoundsLeft_TheBotStaysClosedUntilTheTurnEnds()
        {
            Send(BadOffer);
            Send(BadOffer);
            int messages = _chat.MessagesWith(Bot).Count;

            StringAssert.Contains("Bot Azul no quiere seguir", _chat.LockReason(Bot));
            Send(GoodOffer);
            Assert.AreEqual(messages, _chat.MessagesWith(Bot).Count);
            Assert.IsNull(_chat.LockReason(2));

            EndTurn();
            _state.CurrentPlayerIndex = 0;
            GameEvents.RaiseStateChanged(_state);
            Assert.IsNull(_chat.LockReason(Bot));
            Assert.IsEmpty(_chat.MessagesWith(Bot));
        }

        [Test]
        public void OnlyInTheHumansMainPhase()
        {
            _state.Phase = GamePhase.Roll;
            Assert.AreEqual(NegotiationChat.NotMainPhase, _chat.LockReason(Bot));
            EndTurn();
            Assert.AreEqual(NegotiationChat.NotYourTurn, _chat.LockReason(Bot));

            Send(GoodOffer);
            Assert.IsEmpty(_chat.MessagesWith(Bot));
        }

        [Test]
        public void WhileABotThinks_NobodyElseCanBeAsked()
        {
            _replies.Held = new TaskCompletionSource<string>();
            Task sending = _chat.SendAsync(Bot, GoodOffer);

            Assert.AreEqual(Bot, _chat.ThinkingBot);
            Assert.IsNull(_chat.OfferFrom(Bot));
            Assert.AreEqual("Espera a que conteste Bot Azul.", _chat.LockReason(2));

            _replies.Held.SetResult("listo");
            sending.GetAwaiter().GetResult();
            Assert.IsNull(_chat.ThinkingBot);
            Assert.AreEqual("listo", LastText());
            Assert.IsEmpty(_chat.MessagesWith(2));
        }

        [Test]
        public void TurnEndsWhileThinking_TheAnswerIsThrownAway()
        {
            _replies.Held = new TaskCompletionSource<string>();
            Task sending = _chat.SendAsync(Bot, GoodOffer);
            EndTurn();
            _replies.Held.SetResult("tarde");
            sending.GetAwaiter().GetResult();

            Assert.IsEmpty(_chat.MessagesWith(Bot));
            Assert.IsNull(_chat.ThinkingBot);
        }

        [Test]
        public void Failure_IsReportedAndTheChatGoesOn()
        {
            _replies.Held = new TaskCompletionSource<string>();
            _replies.Held.SetException(new InvalidOperationException("roto"));
            Send(GoodOffer);

            Assert.AreEqual(NegotiationChat.Failed, LastText());
            Assert.AreEqual(1, _errors.Count);
            Assert.IsNull(_chat.LockReason(Bot));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void EmptyText_IsIgnored(string text)
        {
            Send(text);

            Assert.IsEmpty(_chat.MessagesWith(Bot));
        }
    }
}
