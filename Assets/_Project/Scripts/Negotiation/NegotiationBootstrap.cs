using System;
using Chatan.AI;
using Chatan.LLM;
using Chatan.UI;
using UnityEngine;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Puts the pieces of the negotiation together (language model, parser, evaluator, replies)
    /// and connects them to the chat window.
    /// </summary>
    /// <remarks>
    /// Whoever runs the match calls <see cref="Begin"/> once, before the first
    /// <c>GameEvents.StateChanged</c>, and gives it the parts that belong to the rules: who executes the
    /// trades and how much each resource is worth.
    /// </remarks>
    public class NegotiationBootstrap : MonoBehaviour
    {
        [SerializeField] private LlmSettings llmSettings;
        [SerializeField] private ReplyTemplates replyTemplates;
        [SerializeField] private ChatPanel chatPanel;
        [SerializeField] private PlayerInfoPanel infoPanel;

        private NegotiationChat _chat;
        private OnnxIntentClassifier _classifier;

        /// <summary>Starts the negotiation of a match.</summary>
        /// <param name="humanId">The human player.</param>
        /// <param name="personalities">The personality of each bot. Its seed is reused here.</param>
        /// <param name="relationships">What each bot feels about the others.</param>
        /// <param name="executor">Carries out the accepted deals.</param>
        /// <param name="valuator">How much each resource is worth, or null for the simple one.</param>
        public void Begin(int humanId, BotPersonalityRegistry personalities, RelationshipBook relationships,
            ITradeExecutor executor, IResourceValuator valuator = null)
        {
            End();

            int seed = personalities.Seed;
            ILanguageModel model = LanguageModelFactory.Create(llmSettings);
            var evaluator = new TradeEvaluator(valuator ?? new SimpleResourceValuator(), seed);
            var counter = new CounterOfferGenerator(evaluator);
            Action<string> log = llmSettings.logPrompts ? message => Debug.Log(message, this) : (Action<string>)null;
            var replies = new SafeReplyGenerator(
                new LlmReplyGenerator(model), new TemplateReplyGenerator(replyTemplates, seed), llmSettings.timeoutSeconds, log);

            if (llmSettings.useOnnxClassifier && llmSettings.intentModel != null)
            {
                _classifier = new OnnxIntentClassifier(llmSettings.intentModel);
            }

            NegotiationManager manager = null;
            var parser = new HybridIntentParser(model, botId => manager.Peek(botId)?.PendingBotOffer, _classifier);
            manager = new NegotiationManager(botId => new NegotiationSession(
                humanId, botId, personalities.Get(botId), relationships.For(botId), parser, evaluator, counter, replies));

            _chat = new NegotiationChat(humanId, manager, executor, relationships, e => Debug.LogException(e, this));
            _chat.Subscribe();
            chatPanel.Bind(_chat, infoPanel);
        }

        private void OnDestroy() => End();

        private void End()
        {
            _classifier?.Dispose();
            _classifier = null;
            if (_chat == null)
            {
                return;
            }

            _chat.Unsubscribe();
            _chat = null;
            if (chatPanel != null)
            {
                chatPanel.Bind(null, null);
            }
        }
    }
}
