using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chatan.LLM;
using Chatan.Negotiation;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEditor;

namespace Chatan.Tests
{
    /// <summary>
    /// Checks that the network gives the same results in Unity and in Python. The expected values are written by
    /// <c>Training/intent_classifier/export_onnx.py</c>.
    /// </summary>
    public class OnnxIntentClassifierTests
    {
        private const string ControlPath = "Assets/_Project/Tests/EditMode/IntentClassifierControl.json";
        private const string SettingsPath = "Assets/_Project/Data/Settings/LlmSettings.asset";

        private sealed class Control
        {
            public List<HashedText> Vectors { get; set; }
            public List<Prediction> Predictions { get; set; }
        }

        private sealed class HashedText
        {
            public string Text { get; set; }
            public string Normalized { get; set; }
            public int[] Indices { get; set; }
            public float[] Values { get; set; }
        }

        private sealed class Prediction
        {
            public string Text { get; set; }
            public string Expected { get; set; }
            public string Predicted { get; set; }
            public float Confidence { get; set; }
        }

        private static readonly Dictionary<string, IntentType> Names = new Dictionary<string, IntentType>
        {
            ["propose"] = IntentType.Propose,
            ["accept"] = IntentType.Accept,
            ["reject"] = IntentType.Reject,
            ["counter"] = IntentType.Counter,
            ["ask_needs"] = IntentType.AskNeeds,
            ["smalltalk"] = IntentType.SmallTalk,
            ["unknown"] = IntentType.Unknown
        };

        private Control _control;

        [OneTimeSetUp]
        public void ReadControl() => _control = JsonConvert.DeserializeObject<Control>(File.ReadAllText(ControlPath));

        private static LlmSettings Settings => AssetDatabase.LoadAssetAtPath<LlmSettings>(SettingsPath);

        [Test]
        public void TextHasher_MatchesPython()
        {
            Assert.IsNotEmpty(_control.Vectors);
            foreach (HashedText expected in _control.Vectors)
            {
                float[] vector = TextHasher.Featurize(expected.Text);

                Assert.AreEqual(expected.Normalized, ResourceLexicon.Normalize(expected.Text));
                CollectionAssert.AreEqual(expected.Indices, Enumerable.Range(0, vector.Length).Where(i => vector[i] > 0f), expected.Text);
                for (int i = 0; i < expected.Indices.Length; i++)
                {
                    Assert.AreEqual(expected.Values[i], vector[expected.Indices[i]], 0.0001f, expected.Text);
                }
            }
        }

        [TestCase(null)]
        [TestCase("¡!")]
        public void TextHasher_WithoutText_IsAllZeros(string text) =>
            Assert.IsTrue(TextHasher.Featurize(text).All(v => v == 0f));

        [Test]
        public void Network_MatchesPython()
        {
            Assert.IsNotEmpty(_control.Predictions);
            using var classifier = new OnnxIntentClassifier(Settings.intentModel);
            foreach (Prediction expected in _control.Predictions)
            {
                (IntentType type, float confidence) = classifier.Classify(expected.Text);

                Assert.AreEqual(Names[expected.Predicted], type, expected.Text);
                Assert.AreEqual(expected.Confidence, confidence, 0.001f, expected.Text);
            }
        }

        [Test]
        public void Network_WhenSure_IsAlmostAlwaysRight()
        {
            using var classifier = new OnnxIntentClassifier(Settings.intentModel);
            List<bool> sure = _control.Predictions
                .Select(p => (Expected: Names[p.Expected], Said: classifier.Classify(p.Text)))
                .Where(p => p.Said.Confidence >= HybridIntentParser.MinConfidence)
                .Select(p => p.Expected == p.Said.Type)
                .ToList();

            Assert.Greater(sure.Count, _control.Predictions.Count / 3, "it should be useful");
            Assert.GreaterOrEqual(sure.Count(right => right) / (float)sure.Count, 0.95f);
        }

        [Test]
        public void SharedSettings_HaveTheNetworkButKeepItOff()
        {
            Assert.IsNotNull(Settings.intentModel);
            Assert.IsFalse(Settings.useOnnxClassifier, "by default every message goes to the LLM");
        }
    }
}
