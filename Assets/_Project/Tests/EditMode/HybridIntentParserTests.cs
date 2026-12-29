using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Chatan.Core;
using Chatan.LLM;
using Chatan.Negotiation;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Tests for when <see cref="HybridIntentParser"/> uses the LLM and when the rules.</summary>
    public class HybridIntentParserTests
    {
        private const string OddMessage = "oye, ¿considerarías algo de madera si yo pongo cereal?";

        private sealed class FakeModel : ILanguageModel
        {
            public LlmResponse Answer = LlmResponse.Fail("sin red");
            public LlmRequest LastRequest;
            public int Calls;

            public string DisplayName => "Fake";

            public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
            {
                Calls++;
                LastRequest = request;
                return Task.FromResult(Answer);
            }
        }

        private sealed class FakeClassifier : IIntentClassifier
        {
            public IntentType Type;
            public float Confidence = 0.95f;

            public (IntentType Type, float Confidence) Classify(string text) => (Type, Confidence);
        }

        private FakeModel _model;
        private TradeOffer _pending;

        [SetUp]
        public void SetUp()
        {
            _model = new FakeModel();
            _pending = null;
        }

        private ParsedIntent Parse(string text) =>
            new HybridIntentParser(_model, _ => _pending).ParseAsync(text, 0, 1, null, CancellationToken.None).GetAwaiter().GetResult();

        private void ModelSays(string intent, string give = "{}", string receive = "{}") =>
            _model.Answer = LlmResponse.Ok($"{{\"intent\":\"{intent}\",\"give\":{give},\"receive\":{receive}}}", 0f);

        private static TradeOffer Deal() => new TradeOffer
        {
            FromPlayerId = 0,
            ToPlayerId = 1,
            Give = ResourceBundle.Of(ResourceType.Grain, 3),
            Receive = ResourceBundle.Of(ResourceType.Ore, 1)
        };

        [Test]
        public void UsualSentence_IsAnsweredByTheModel()
        {
            ModelSays("propose", "{\"grain\":3}", "{\"wood\":1}");

            // The model's answer wins over what the rules would have read.
            Assert.AreEqual(ResourceBundle.Of(ResourceType.Grain, 3), Parse("te doy 2 trigo por 1 mineral").Offer.Give);
            Assert.AreEqual(1, _model.Calls);
        }

        [Test]
        public void WithTheMock_TheOfferIsTheOneWritten()
        {
            (ParsedIntent intent, ParseSource source) = new HybridIntentParser(new MockLanguageModel(), null)
                .ParseWithSourceAsync("te doy 2 madera por 1 lana", 0, 1, CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreEqual(ParseSource.Llm, source);
            Assert.AreEqual(IntentType.Propose, intent.Type);
            Assert.AreEqual(ResourceBundle.Of(ResourceType.Wood, 2), intent.Offer.Give);
            Assert.AreEqual(ResourceBundle.Of(ResourceType.Wool, 1), intent.Offer.Receive);
        }

        [Test]
        public void ModelFailure_FallsBackToTheRules()
        {
            ParsedIntent intent = Parse("te doy 2 trigo por 1 mineral");

            Assert.AreEqual(1, _model.Calls);
            Assert.AreEqual(IntentType.Propose, intent.Type);
            Assert.AreEqual(ResourceBundle.Of(ResourceType.Grain, 2), intent.Offer.Give);
        }

        [Test]
        public void Cancelled_IsUnknown()
        {
            ParsedIntent intent = new HybridIntentParser(_model, null)
                .ParseAsync("te doy 2 trigo por 1 mineral", 0, 1, null, new CancellationToken(canceled: true)).GetAwaiter().GetResult();

            Assert.AreEqual(IntentType.Unknown, intent.Type);
        }

        [TestCase("te doy 20 trigo por 1 mineral")]
        [TestCase("te doy 2 trigo por 2 trigo")]
        [TestCase("   ")]
        public void AbsurdOrEmpty_IsUnknownWithoutCallingTheModel(string text)
        {
            Assert.AreEqual(IntentType.Unknown, Parse(text).Type);
            Assert.AreEqual(0, _model.Calls);
        }

        [Test]
        public void OddSentence_IsAnsweredByTheModel()
        {
            ModelSays("propose", "{\"grain\":1}", "{\"wood\":1}");

            ParsedIntent intent = Parse(OddMessage);

            Assert.AreEqual(1, _model.Calls);
            Assert.AreEqual(IntentType.Propose, intent.Type);
            Assert.AreEqual(ResourceBundle.Of(ResourceType.Wood, 1), intent.Offer.Receive);
        }

        [Test]
        public void ModelFailure_WithAnOddSentence_IsUnknown() => Assert.AreEqual(IntentType.Unknown, Parse(OddMessage).Type);

        [TestCase("accept", IntentType.SmallTalk)]
        [TestCase("reject", IntentType.SmallTalk)]
        [TestCase("counter", IntentType.Propose)]
        public void WithNothingPending_TheModelCannotAnswerADeal(string said, IntentType expected)
        {
            ModelSays(said, "{\"grain\":1}", "{\"wood\":1}");

            Assert.AreEqual(expected, Parse(OddMessage).Type);
        }

        [Test]
        public void PendingDeal_IsGivenToTheModelAsContext()
        {
            _pending = Deal();
            ModelSays("accept");

            Assert.AreEqual(IntentType.Accept, Parse("bueno, venga, me has convencido con eso").Type);
            Assert.IsTrue(_model.LastRequest.Messages.Any(m => m.Content.Contains(PromptBuilder.DescribeOffer(_pending))));
        }

        private (ParsedIntent Intent, ParseSource Source) ParseWithClassifier(string text, IntentType says, float confidence = 0.95f) =>
            new HybridIntentParser(_model, _ => _pending, new FakeClassifier { Type = says, Confidence = confidence })
                .ParseWithSourceAsync(text, 0, 1, CancellationToken.None).GetAwaiter().GetResult();

        [TestCase("¿de qué vas corto?", IntentType.AskNeeds)]
        [TestCase("qué bien juegas", IntentType.SmallTalk)]
        [TestCase("ni en sueños", IntentType.Reject)]
        [TestCase("me has convencido", IntentType.Accept)]
        public void SureClassifier_AnswersWithoutTheModel(string text, IntentType type)
        {
            _pending = Deal();

            (ParsedIntent intent, ParseSource source) = ParseWithClassifier(text, type);

            Assert.AreEqual(type, intent.Type);
            Assert.AreEqual(ParseSource.Classifier, source);
            Assert.AreEqual(0, _model.Calls);
        }

        [Test]
        public void SureClassifier_TakesTheAmountsFromTheRules()
        {
            (ParsedIntent intent, ParseSource source) = ParseWithClassifier("te doy 2 trigo por 1 mineral", IntentType.Counter);

            Assert.AreEqual(ParseSource.Classifier, source);
            Assert.AreEqual(IntentType.Propose, intent.Type, "nothing was waiting");
            Assert.AreEqual(ResourceBundle.Of(ResourceType.Grain, 2), intent.Offer.Give);
            Assert.AreEqual(ResourceBundle.Of(ResourceType.Ore, 1), intent.Offer.Receive);
        }

        [TestCase("me has convencido", IntentType.Accept, 0.84f, TestName = "Classifier_NotSure_AsksTheModel")]
        [TestCase("necesito trigo", IntentType.Unknown, 0.99f, TestName = "Classifier_SaysUnknown_AsksTheModel")]
        [TestCase(OddMessage, IntentType.Propose, 0.99f, TestName = "Classifier_OfferTheRulesCannotRead_AsksTheModel")]
        [TestCase("te doy 2 trigo por 1 mineral", IntentType.SmallTalk, 0.99f, TestName = "Classifier_DisagreesWithTheRules_AsksTheModel")]
        [TestCase("acepto, pero dame 2 trigos", IntentType.Accept, 0.99f, TestName = "Classifier_YesWithConditions_AsksTheModel")]
        [TestCase("no me convence", IntentType.Accept, 0.99f, TestName = "Classifier_YesWithANegation_AsksTheModel")]
        [TestCase("¿trato hecho?", IntentType.Accept, 0.99f, TestName = "Classifier_YesAsAQuestion_AsksTheModel")]
        public void Classifier_Doubtful(string text, IntentType says, float confidence)
        {
            _pending = Deal();
            ModelSays("smalltalk");

            Assert.AreEqual(ParseSource.Llm, ParseWithClassifier(text, says, confidence).Source);
            Assert.AreEqual(1, _model.Calls);
        }

        [Test]
        public void Classifier_WithNothingPending_CannotCloseADeal() =>
            Assert.AreEqual(IntentType.SmallTalk, ParseWithClassifier("me has convencido", IntentType.Accept).Intent.Type);

        [Test]
        public void Classifier_DoesNotSeeAbsurdOffers() =>
            Assert.AreEqual(ParseSource.Rules, ParseWithClassifier("te doy 20 trigo por 1 mineral", IntentType.Propose).Source);

        [Test]
        public void PendingDeal_ShortAnswerAlsoGoesToTheModel()
        {
            _pending = Deal();
            ModelSays("accept");

            Assert.AreEqual(IntentType.Accept, Parse("acepto").Type);
            Assert.AreEqual(1, _model.Calls);
        }
    }
}
