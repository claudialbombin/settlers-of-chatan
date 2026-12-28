using Chatan.Core;
using Chatan.Negotiation;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Tests for how <see cref="LlmIntentParser"/> reads the model's answer, without a model.</summary>
    public class LlmIntentParserTests
    {
        private const string GoodJson = "{\"intent\":\"propose\",\"give\":{\"grain\":2},\"receive\":{\"ore\":1}}";

        private static ParsedIntent Read(string raw) => LlmIntentParser.FromJson(raw, 0, 1);

        [TestCase(GoodJson)]
        [TestCase("Claro: " + GoodJson + " espero ayudar")]
        [TestCase("{\"intent\":\" PROPOSE \",\"give\":{\"grain\":2,\"wood\":null},\"receive\":{\"ore\":1}}")]
        public void ValidOffer_IsRead(string raw)
        {
            ParsedIntent intent = Read(raw);

            Assert.AreEqual(IntentType.Propose, intent.Type);
            Assert.AreEqual(ResourceBundle.Of(ResourceType.Grain, 2), intent.Offer.Give);
            Assert.AreEqual(ResourceBundle.Of(ResourceType.Ore, 1), intent.Offer.Receive);
            Assert.AreEqual(0, intent.Offer.FromPlayerId);
            Assert.AreEqual(1, intent.Offer.ToPlayerId);
        }

        [TestCase("accept", IntentType.Accept)]
        [TestCase("reject", IntentType.Reject)]
        [TestCase("ask_needs", IntentType.AskNeeds)]
        [TestCase("smalltalk", IntentType.SmallTalk)]
        public void OtherIntents_HaveNoOffer(string name, IntentType expected)
        {
            ParsedIntent intent = Read("{\"intent\":\"" + name + "\",\"give\":{},\"receive\":{}}");

            Assert.AreEqual(expected, intent.Type);
            Assert.IsNull(intent.Offer);
        }

        [TestCase(null)]
        [TestCase("no lo sé")]
        [TestCase("{\"intent\":\"propose\",\"give\":{\"grain\":}")]
        [TestCase("{\"intent\":\"propose\",\"give\":{\"grain\":\"muchos\"},\"receive\":{\"ore\":1}}")]
        [TestCase("{\"intent\":\"dance\"}")]
        [TestCase("{\"give\":{\"grain\":2},\"receive\":{\"ore\":1}}")]
        [TestCase("{\"intent\":\"propose\",\"give\":{},\"receive\":{\"ore\":1}}")]
        [TestCase("{\"intent\":\"propose\",\"give\":{\"grain\":99},\"receive\":{\"ore\":1}}")]
        [TestCase("{\"intent\":\"counter\",\"receive\":{\"ore\":1}}")]
        public void BadAnswers_AreUnknown(string raw)
        {
            ParsedIntent intent = Read(raw);

            Assert.AreEqual(IntentType.Unknown, intent.Type);
            Assert.IsNull(intent.Offer);
        }
    }
}
