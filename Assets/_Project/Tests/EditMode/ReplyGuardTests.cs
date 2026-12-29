using Chatan.AI;
using Chatan.Core;
using Chatan.Negotiation;
using NUnit.Framework;
using UnityEngine;

namespace Chatan.Tests
{
    /// <summary>Tests for what <see cref="ReplyGuard"/> lets through. The offer is always 2 grain for 1 ore.</summary>
    public class ReplyGuardTests
    {
        private PersonalityProfile _personality;

        [SetUp]
        public void SetUp()
        {
            _personality = ScriptableObject.CreateInstance<PersonalityProfile>();
            _personality.bluffing = 0f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_personality);

        private ReplyContext Context(TradeDecisionType? decision, IntentType intent = IntentType.Propose)
        {
            var context = new ReplyContext { Personality = _personality, HumanIntent = intent };
            if (decision.HasValue)
            {
                context.Decision = new TradeDecision { Type = decision.Value, Reason = TradeReason.TooLittle };
                context.OfferOnTable = new TradeOffer { Give = new ResourceBundle(grain: 2), Receive = new ResourceBundle(ore: 1) };
            }

            if (decision == TradeDecisionType.Counter)
            {
                context.CounterOffer = new TradeOffer { Give = new ResourceBundle(grain: 4), Receive = new ResourceBundle(ore: 1) };
            }

            return context;
        }

        private bool Passes(string reply, ReplyContext context) => ReplyGuard.IsAcceptable(reply, context, out _);

        [TestCase(TradeDecisionType.Reject, "¡Trato hecho!")]
        [TestCase(TradeDecisionType.Reject, "Vale, me lo quedo.")]
        [TestCase(TradeDecisionType.Reject, "Acepto. Considéralo un favor.")]
        [TestCase(TradeDecisionType.Accept, "No acepto eso.")]
        [TestCase(TradeDecisionType.Accept, "Ni hablar.")]
        [TestCase(TradeDecisionType.Accept, "La verdad, no me interesa.")]
        [TestCase(TradeDecisionType.Accept, "Acepto los 2 trigos y me llevo ese mineral.")]
        [TestCase(TradeDecisionType.Accept, "Eso no vale.")]
        [TestCase(TradeDecisionType.Accept, "Eso no me vale.")]
        [TestCase(TradeDecisionType.Accept, "Paso, gracias.")]
        [TestCase(TradeDecisionType.Counter, "¡Trato hecho!")]
        public void Contradictions_AreDiscarded(TradeDecisionType decision, string reply) =>
            Assert.IsFalse(Passes(reply, Context(decision)));

        [TestCase(TradeDecisionType.Accept, "Vale, me lo quedo.")]
        [TestCase(TradeDecisionType.Accept, "Poco a poco, paso a paso. Acepto.")]
        [TestCase(TradeDecisionType.Accept, "Acepto el trato: 2 trigos por 1 mineral. La madera no me interesa.")]
        [TestCase(TradeDecisionType.Accept, "Acepto; dos trigos por un mineral es justo y me deja con mi as en la manga.")]
        [TestCase(TradeDecisionType.Accept, "¡2 trigos por 1 mineral es lo mejor que he visto en mi vida! ¡Acepto!")]
        [TestCase(TradeDecisionType.Reject, "¡Ningún centavo acepto!")]
        [TestCase(TradeDecisionType.Reject, "Me quedo con mi mineral.")]
        [TestCase(TradeDecisionType.Reject, "Necesito mineral, no trigo.")]
        [TestCase(TradeDecisionType.Reject, "Eso no vale ni para empezar.")]
        [TestCase(TradeDecisionType.Reject, "Mi mineral vale mucho más.")]
        [TestCase(TradeDecisionType.Reject, "No acepto limosnas.")]
        [TestCase(TradeDecisionType.Reject, "¿Trato hecho? Ni en sueños.")]
        [TestCase(TradeDecisionType.Counter, "Acepto si me das 4 trigos.")]
        [TestCase(TradeDecisionType.Counter, "¿Y si me das cuatro trigos por un mineral?")]
        [TestCase(TradeDecisionType.Counter, "Dame 2 trigos más.")]
        public void AnswersThatMatchTheDecision_Pass(TradeDecisionType decision, string reply)
        {
            bool ok = ReplyGuard.IsAcceptable(reply, Context(decision), out string why);

            Assert.IsTrue(ok, why);
        }

        [TestCase("Te doy 4 trigos por 1 mineral.")]
        [TestCase("Te ofrezco 4 trigos a cambio de tu mineral, no me dejes menos.")]
        [TestCase("Son ridículas, pero... toma 4 trigos y me das 1 mineral.")]
        [TestCase("Ofrezco cuatro a cambio de un mineral.")]
        [TestCase("Quiero un mineral a cambio de 4 trigos.")]
        [TestCase("¡Qué amable! ¿Qué tal si tú me das un mineral a cambio de mis cuatro trigos?")]
        public void CounterOfferSaidBackwards_IsDiscarded(string reply)
        {
            Assert.IsFalse(ReplyGuard.IsAcceptable(reply, Context(TradeDecisionType.Counter), out string why));
            Assert.AreEqual("dice el trato al revés", why);
        }

        [TestCase("Dame 4 trigos y te doy 1 mineral.")]
        [TestCase("Tú pones 4 trigos, yo pongo 1 mineral.")]
        [TestCase("Te ofrezco 1 mineral a cambio de tus 4 trigos.")]
        [TestCase("No te doy el trigo, lo quiero: dame 4 trigos.")]
        [TestCase("4 trigos por 1 mineral. Es lo que hay.")]
        [TestCase("4 trigos a cambio de 1 mineral.")]
        public void CounterOfferSaidTheRightWay_Passes(string reply)
        {
            bool ok = ReplyGuard.IsAcceptable(reply, Context(TradeDecisionType.Counter), out string why);

            Assert.IsTrue(ok, why);
        }

        [Test]
        public void WithoutAnOffer_TheBotCannotCloseADeal()
        {
            Assert.IsFalse(Passes("¡Trato hecho!", Context(null, IntentType.SmallTalk)));
            Assert.IsFalse(Passes("Te doy 3 ovejas.", Context(null, IntentType.AskNeeds)));
            Assert.IsTrue(Passes("Hola. Me vendría bien algo de trigo.", Context(null, IntentType.AskNeeds)));
        }

        [TestCase(null)]
        [TestCase("  ")]
        [TestCase("Como IA no puedo comerciar.")]
        [TestCase("{\"reply\":\"no\"}")]
        [TestCase("decision: reject. No me interesa.")]
        public void EmptyOrOutOfCharacter_IsDiscarded(string reply) =>
            Assert.IsFalse(Passes(reply, Context(TradeDecisionType.Reject)));

        [Test]
        public void TooLong_IsDiscarded() =>
            Assert.IsFalse(Passes(new string('a', ReplyGuard.MaxChars + 1), Context(TradeDecisionType.Reject)));

        [Test]
        public void InventedAmounts_AreOnlyForBluffers()
        {
            const string reply = "¿5 minerales? Ni loco.";
            Assert.IsFalse(Passes(reply, Context(TradeDecisionType.Reject)));

            _personality.bluffing = 0.9f;
            Assert.IsTrue(Passes(reply, Context(TradeDecisionType.Reject)));
        }

        [TestCase("Es un robo, ¡quiero al menos cinco!")]
        [TestCase("Es una broma; ¡necesito al menos tres!")]
        [TestCase("Pobre de ti, ¡ofrece al menos 4 o te vete!")]
        [TestCase("¡Paga los cuatro que me faltan!")]
        public void InventedPriceWithoutAResource_IsDiscarded(string reply) =>
            Assert.IsFalse(Passes(reply, Context(TradeDecisionType.Reject)));

        [TestCase("Me da miedo que me dejen sin nada si sale un 7.")]
        [TestCase("No lo haría ni aunque me lo pidieras tres veces.")]
        [TestCase("¿Solo me das dos? Ni hablar.")]
        [TestCase("Dame una razón para hacerlo.")]
        public void OtherFigures_AreJustTalk(string reply)
        {
            bool ok = ReplyGuard.IsAcceptable(reply, Context(TradeDecisionType.Reject), out string why);
            Assert.IsTrue(ok, why);
        }

        [Test]
        public void CounterOfferAmounts_MustBeRightEvenForBluffers()
        {
            _personality.bluffing = 0.9f;

            Assert.IsFalse(Passes("Dame 5 trigos y te doy 1 mineral.", Context(TradeDecisionType.Counter)));
        }
    }
}
