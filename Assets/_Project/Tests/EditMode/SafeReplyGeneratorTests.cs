using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Chatan.LLM;
using Chatan.Negotiation;
using NUnit.Framework;

namespace Chatan.Tests
{
    /// <summary>Tests for <see cref="SafeReplyGenerator"/> and the clean-up of <see cref="LlmReplyGenerator"/>.</summary>
    public class SafeReplyGeneratorTests
    {
        private const string Good = "Hola, ¿qué me ofreces?";
        private const string Bad = "¡Trato hecho!";   // there is no offer in these tests

        private sealed class FakeModel : ILanguageModel
        {
            private readonly Queue<LlmResponse> _answers;

            public FakeModel(params string[] answers)
            {
                _answers = new Queue<LlmResponse>();
                foreach (string a in answers)
                {
                    _answers.Enqueue(LlmResponse.Ok(a, 0f));
                }
            }

            public int Calls { get; private set; }

            public string DisplayName => "Fake";

            public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
            {
                Calls++;
                return Task.FromResult(_answers.Count > 0 ? _answers.Dequeue() : LlmResponse.Fail("sin red"));
            }
        }

        private readonly List<string> _log = new List<string>();

        [SetUp]
        public void SetUp() => _log.Clear();

        private string Ask(FakeModel model, float budgetSeconds = 60f)
        {
            var generator = new SafeReplyGenerator(model != null ? new LlmReplyGenerator(model) : null,
                                                   new TemplateReplyGenerator(null), budgetSeconds, _log.Add);
            var context = new ReplyContext { HumanIntent = IntentType.SmallTalk, HumanText = "hola" };
            return generator.GenerateAsync(context, CancellationToken.None).GetAwaiter().GetResult();
        }

        [Test]
        public void GoodAnswer_IsUsed()
        {
            var model = new FakeModel(Good);

            Assert.AreEqual(Good, Ask(model));
            Assert.AreEqual(1, model.Calls);
            Assert.IsEmpty(_log);
        }

        [Test]
        public void BadAnswer_IsAskedForAgain()
        {
            var model = new FakeModel(Bad, Good);

            Assert.AreEqual(Good, Ask(model));
            Assert.AreEqual(1, _log.Count);
        }

        [Test]
        public void TwoBadAnswers_UseACannedLine()
        {
            var model = new FakeModel(Bad, Bad, Good);

            Assert.AreEqual(TemplateReplyGenerator.LastResort, Ask(model));
            Assert.AreEqual(2, model.Calls);
        }

        [Test]
        public void WithoutTime_DoesNotTryAgain()
        {
            var model = new FakeModel(Bad, Good);

            Assert.AreEqual(TemplateReplyGenerator.LastResort, Ask(model, budgetSeconds: 0f));
            Assert.AreEqual(1, model.Calls);
        }

        [Test]
        public void NoAnswer_UsesACannedLineAtOnce()
        {
            var model = new FakeModel();

            Assert.AreEqual(TemplateReplyGenerator.LastResort, Ask(model));
            Assert.AreEqual(1, model.Calls);
        }

        [Test]
        public void WithoutModel_UsesCannedLines() => Assert.AreEqual(TemplateReplyGenerator.LastResort, Ask(null));

        [TestCase("\"No.\"", "No.")]
        [TestCase("La Conquistadora: No.", "No.")]
        [TestCase("**La Conquistadora:** No.", "No.")]
        [TestCase("Mira: así no.", "Mira: así no.")]
        [TestCase(null, "")]
        public void Clean_RemovesOnlyWhatIsAround(string raw, string expected) =>
            Assert.AreEqual(expected, LlmReplyGenerator.Clean(raw, "La Conquistadora"));
    }
}
