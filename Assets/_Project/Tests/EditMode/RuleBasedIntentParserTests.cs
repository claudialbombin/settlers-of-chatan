using Chatan.Core;
using Chatan.Negotiation;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Tests for <see cref="RuleBasedIntentParser"/>, <see cref="ResourceLexicon"/> and <see cref="OfferValidator"/>.</summary>
    public class RuleBasedIntentParserTests
    {
        private const int Human = 0;
        private const int Bot = 1;

        private static RuleResult Parse(string text, bool pending = false) => RuleBasedIntentParser.Parse(text, Human, Bot, pending);

        // Amounts as "wood brick wool grain ore".
        private static ResourceBundle Bundle(string amounts)
        {
            int[] n = System.Array.ConvertAll(amounts.Split(' '), int.Parse);
            return new ResourceBundle(n[0], n[1], n[2], n[3], n[4]);
        }

        [TestCase("te doy 2 trigo por 1 mineral", "0 0 0 2 0", "0 0 0 0 1")]
        [TestCase("Te doy dos trigos por un mineral", "0 0 0 2 0", "0 0 0 0 1")]
        [TestCase("¡¡Te doy 2 TRIGO por 1 mineral!!", "0 0 0 2 0", "0 0 0 0 1")]
        [TestCase("te cambio una oveja por un ladrillo", "0 0 1 0 0", "0 1 0 0 0")]
        [TestCase("3 madera a cambio de 1 piedra", "3 0 0 0 0", "0 0 0 0 1")]
        [TestCase("dame 1 madera y te doy 2 lanas", "0 0 2 0 0", "1 0 0 0 0")]
        [TestCase("necesito madera, te doy una oveja", "0 0 1 0 0", "1 0 0 0 0")]
        [TestCase("un par de ovejas por un trigo", "0 0 2 0 0", "0 0 0 1 0")]
        [TestCase("trigo por mineral", "0 0 0 1 0", "0 0 0 0 1")]
        [TestCase("te doy 2 trigo y 1 lana por 2 minerales", "0 0 1 2 0", "0 0 0 0 2")]
        [TestCase("por 1 mineral te doy 2 trigos", "0 0 0 2 0", "0 0 0 0 1")]
        [TestCase("dame 1 madera por 2 lanas", "0 0 2 0 0", "1 0 0 0 0")]
        [TestCase("hola, ¿me das un mineral por 2 de trigo, por favor?", "0 0 0 2 0", "0 0 0 0 1")]
        [TestCase("te doy 2 trigo si me das 1 mineral", "0 0 0 2 0", "0 0 0 0 1")]
        [TestCase("te doy 2 trigo a cambio de que me des 1 mineral", "0 0 0 2 0", "0 0 0 0 1")]
        [TestCase("quiero cambiar 2 trigo por 1 mineral", "0 0 0 2 0", "0 0 0 0 1")]
        [TestCase("tu mineral por mi trigo", "0 0 0 1 0", "0 0 0 0 1")]
        [TestCase("yo 2 trigo y tú 1 mineral", "0 0 0 2 0", "0 0 0 0 1")]
        [TestCase("leña por arcilla", "1 0 0 0 0", "0 1 0 0 0")]
        public void Offers_AreReadWithTheRightDirection(string text, string give, string receive)
        {
            RuleResult result = Parse(text);

            Assert.IsTrue(result.Confident);
            Assert.AreEqual(IntentType.Propose, result.Intent.Type);
            Assert.AreEqual(Bundle(give), result.Intent.Offer.Give, "give");
            Assert.AreEqual(Bundle(receive), result.Intent.Offer.Receive, "receive");
            Assert.AreEqual(Human, result.Intent.Offer.FromPlayerId);
            Assert.AreEqual(Bot, result.Intent.Offer.ToPlayerId);
        }

        [Test]
        public void Offer_WithAPendingDeal_IsACounter() =>
            Assert.AreEqual(IntentType.Counter, Parse("mejor 3 trigo por 1 mineral", pending: true).Intent.Type);

        [TestCase("acepto", true, IntentType.Accept)]
        [TestCase("vale, trato hecho", true, IntentType.Accept)]
        [TestCase("sí", true, IntentType.Accept)]
        [TestCase("acepto", false, IntentType.SmallTalk)]
        [TestCase("no", true, IntentType.Reject)]
        [TestCase("ni de broma", true, IntentType.Reject)]
        [TestCase("no acepto", true, IntentType.Reject)]
        [TestCase("no vale", true, IntentType.Reject)]
        [TestCase("yo no estoy de acuerdo", true, IntentType.Reject)]
        [TestCase("¿qué necesitas?", false, IntentType.AskNeeds)]
        [TestCase("vale, ¿qué necesitas?", true, IntentType.AskNeeds)]
        [TestCase("hola", false, IntentType.SmallTalk)]
        public void ShortAnswers_AreUnderstood(string text, bool pending, IntentType expected)
        {
            RuleResult result = Parse(text, pending);

            Assert.IsTrue(result.Confident);
            Assert.AreEqual(expected, result.Intent.Type);
            Assert.IsNull(result.Intent.Offer);
        }

        [TestCase("oye, ¿me harías el favor de considerar algo de madera si yo pongo cereal?", false)]
        [TestCase("no te doy 2 trigo por 1 mineral", false)]
        [TestCase("te doy trigo o lana por 1 mineral", false)]
        [TestCase("te doy un trigo más por el mineral", true)]
        [TestCase("tengo 5 trigo, te doy 2 por 1 mineral", false)]
        [TestCase("te doy 2x trigo por 1 mineral", false)]
        [TestCase("tengo trigo, dame mineral", false)]
        [TestCase("dame 2 trigo", false)]
        [TestCase("acepto tu mineral por mi trigo", true)]
        [TestCase("te doy dos ovejitas", false)]
        [TestCase("vale, pero dame algo más", true)]
        [TestCase("acepto si me lo mejoras", true)]
        [TestCase("¿vale?", true)]
        [TestCase("no sé", true)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void DoubtfulMessages_AreNotConfident(string text, bool pending)
        {
            RuleResult result = Parse(text, pending);

            Assert.IsFalse(result.Confident);
            Assert.AreEqual(IntentType.Unknown, result.Intent.Type);
        }

        [TestCase("te doy 2 trigo por 2 trigo", "das y pides trigo a la vez")]
        [TestCase("te doy 20 trigo por 1 mineral", "cantidades exageradas")]
        [TestCase("te doy 4 trigo y 4 lana por 1 mineral", "cantidades exageradas")]
        public void Validator_RejectsAbsurdOffers(string text, string expected)
        {
            Assert.IsFalse(OfferValidator.IsSane(Parse(text).Intent.Offer, out string why));
            Assert.AreEqual(expected, why);
        }

        [Test]
        public void Validator_RejectsMissingNegativeAndHugeAmounts()
        {
            ResourceBundle ore = ResourceBundle.Of(ResourceType.Ore, 1);

            Assert.IsFalse(OfferValidator.IsSane(null, out _));
            Assert.IsFalse(OfferValidator.IsSane(new TradeOffer { Receive = ore }, out _));
            Assert.IsFalse(OfferValidator.IsSane(new TradeOffer { Give = new ResourceBundle(wood: 2, brick: -1), Receive = ore }, out _));
            // Adding these two overflows int, so Total would look small.
            Assert.IsFalse(OfferValidator.IsSane(new TradeOffer { Give = new ResourceBundle(int.MaxValue, int.MaxValue), Receive = ore }, out _));
        }

        [Test]
        public void Validator_AcceptsANormalOffer()
        {
            Assert.IsTrue(OfferValidator.IsSane(Parse("te doy 2 trigo por 1 mineral").Intent.Offer, out string why));
            Assert.IsNull(why);
        }

        [Test]
        public void Normalize_RemovesAccentsCaseAndPunctuation()
        {
            Assert.AreEqual("te doy dos ovejas y lena", ResourceLexicon.Normalize("  ¡Te dóy DOS   ovejas, y leña! "));
            Assert.AreEqual(string.Empty, ResourceLexicon.Normalize(null));
        }
    }
}
