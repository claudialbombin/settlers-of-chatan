using System.Collections.Generic;
using System.Linq;
using Chatan.AI;
using Chatan.Core;
using Chatan.Dev;
using Chatan.LLM;
using Chatan.Negotiation;
using Chatan.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Chatan.Tests
{
    /// <summary>
    /// Tests <see cref="ChatPanel"/> with the real prefabs and the whole negotiation behind it,
    /// using the mock language model without delay.
    /// </summary>
    public class ChatPanelTests
    {
        private const string Folder = "Assets/_Project/Prefabs/UI/";
        private const string TemplatesPath = "Assets/_Project/Data/Prompts/Templates/ReplyTemplates.asset";
        private const int Bot = 1;

        private GameObject _root;
        private ChatPanel _panel;
        private NegotiationChat _chat;
        private PersonalityProfile _personality;
        private GameState _state;

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
            _root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "ChatPanel.prefab"));
            _panel = _root.GetComponent<ChatPanel>();
            _state = FakeGameStateFactory.Create();
            _state.Phase = GamePhase.Main;

            _personality = ScriptableObject.CreateInstance<PersonalityProfile>();
            _personality.randomness = 0f;
            _personality.greed = 0f;
            _personality.cooperation = 1f;

            var model = new MockLanguageModel(0f);
            var evaluator = new TradeEvaluator(new SimpleResourceValuator(), 1);
            var replies = new SafeReplyGenerator(new LlmReplyGenerator(model),
                new TemplateReplyGenerator(AssetDatabase.LoadAssetAtPath<ReplyTemplates>(TemplatesPath), 1), 60f);
            NegotiationManager manager = null;
            var parser = new HybridIntentParser(model, id => manager.Peek(id)?.PendingBotOffer);
            manager = new NegotiationManager(id => new NegotiationSession(
                0, id, _personality, null, parser, evaluator, new CounterOfferGenerator(evaluator), replies));
            _chat = new NegotiationChat(0, manager, new FakeTradeExecutor());
            _chat.Subscribe();
            _panel.Bind(_chat, null);
            GameEvents.RaiseStateChanged(_state);
        }

        [TearDown]
        public void TearDown()
        {
            _panel.Bind(null, null);
            _chat.Unsubscribe();
            GameEvents.ClearAll();
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_personality);
        }

        private TradeOfferPopup Popup => _root.GetComponentInChildren<TradeOfferPopup>(true);

        private List<ChatMessageView> Bubbles => _root.GetComponentsInChildren<ChatMessageView>().ToList();

        private TMP_Text Label(string name) => _root.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == name);

        [TestCase("ChatPanel.prefab", "")]
        [TestCase("TradeOfferPopup.prefab", "")]
        [TestCase("ChatMessage_Bot.prefab", "")]
        [TestCase("ChatMessage_Human.prefab", "author")]
        [TestCase("ChatMessage_System.prefab", "author")]
        public void Prefabs_AreWired(string file, string optional)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + file);
            foreach (MonoBehaviour component in prefab.GetComponentsInChildren<MonoBehaviour>(true)
                         .Where(c => c.GetType().Namespace == "Chatan.UI"))
            {
                SerializedProperty property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference
                        && property.name != optional && !(component is ResourceSlotView && property.name == "nameText"))
                    {
                        Assert.IsNotNull(property.objectReferenceValue, $"{component.name}: {property.propertyPath} is empty.");
                    }
                }
            }
        }

        [Test]
        public void StartsClosed_AndOpensWithTheNameOfTheBot()
        {
            Assert.IsFalse(_panel.IsOpen);

            _panel.Open(Bot);

            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual("Negociando con Bot Azul", Label("Header").text);
            Assert.IsFalse(Popup.IsShown);
        }

        [Test]
        public void AWholeDeal_FromTheMessageToTheCards()
        {
            _panel.Open(Bot);
            _chat.SendAsync(Bot, "te doy 2 trigo por 1 mineral").GetAwaiter().GetResult();

            Assert.AreEqual(2, Bubbles.Count);
            Assert.IsTrue(Popup.IsShown);
            Assert.IsTrue(Popup.CanAccept);
            CollectionAssert.AreEquivalent(
                new[] { ResourceType.Grain, ResourceType.Ore },
                Popup.GetComponentsInChildren<ResourceSlotView>().Select(s => s.Type));

            _chat.AcceptOffer(Bot);

            Assert.IsFalse(Popup.IsShown);
            Assert.AreEqual(3, Bubbles.Count);
            Assert.AreEqual(1, _state.Players[0].Resources.Ore);
        }

        [Test]
        public void EachBotKeepsItsOwnMessages()
        {
            _panel.Open(Bot);
            _chat.SendAsync(Bot, "hola").GetAwaiter().GetResult();

            _panel.Open(2);
            Assert.IsEmpty(Bubbles);

            _panel.Open(Bot);
            Assert.AreEqual(2, Bubbles.Count);
        }

        [Test]
        public void BeforeRolling_ItExplainsWhyItIsLocked()
        {
            _state.Phase = GamePhase.Roll;
            _panel.Open(Bot);

            Assert.IsTrue(Label("Notice").gameObject.activeSelf);
            Assert.AreEqual(NegotiationChat.NotMainPhase, Label("Notice").text);
            Assert.IsFalse(_root.GetComponentInChildren<TMP_InputField>(true).interactable);
        }
    }
}
