using System.Linq;
using Chatan.Dev;
using Chatan.LLM;
using Chatan.Negotiation;
using NUnit.Framework;
using UnityEditor;

namespace Chatan.Tests
{
    /// <summary>Tests for the LLM playground requests and the shared settings asset.</summary>
    public class LlmPlaygroundTests
    {
        private const string SettingsPath = "Assets/_Project/Data/Settings/LlmSettings.asset";

        [Test]
        public void Parse_BuildsAParseRequest()
        {
            LlmRequest r = LlmPlayground.BuildRequest("hola", false, 0, null);

            Assert.AreEqual(LlmPurpose.ParseIntent, r.Purpose);
        }

        [TestCase(0, "decision: accept")]
        [TestCase(1, "decision: reject")]
        [TestCase(2, "decision: counter")]
        [TestCase(3, "decision: none")]
        [TestCase(4, "corta la negociación")]
        public void Reply_UsesTheChosenDecision(int index, string marker)
        {
            LlmRequest r = LlmPlayground.BuildRequest("2 trigo por 1 mineral", true, index, null);

            Assert.AreEqual(LlmPurpose.GenerateReply, r.Purpose);
            StringAssert.Contains(marker, r.Messages.Last().Content);
        }

        [TestCase(ParseSource.Rules, "vía reglas")]
        [TestCase(ParseSource.Classifier, "vía clasificador")]
        [TestCase(ParseSource.Llm, "vía LLM")]
        public void Describe_SaysWhoAnswered(ParseSource source, string expected)
        {
            StringAssert.Contains(expected, LlmPlayground.Describe(new ParsedIntent { Type = IntentType.SmallTalk }, source));
        }

        [TestCase("No.", "guard: ok")]
        [TestCase("¡Trato hecho!", "guard: descartada")]
        public void DescribeReply_ShowsTheGuard(string raw, string expected)
        {
            const int reject = 1;
            StringAssert.Contains(expected, LlmPlayground.DescribeReply(raw, LlmPlayground.BuildContext("hola", reject, null)));
        }

        [Test]
        public void SharedSettings_KeepTheMockOn()
        {
            var settings = AssetDatabase.LoadAssetAtPath<LlmSettings>(SettingsPath);

            Assert.IsNotNull(settings, $"missing {SettingsPath}");
            Assert.IsTrue(settings.useMock, "the repo copy must not need Ollama");
        }
    }
}
