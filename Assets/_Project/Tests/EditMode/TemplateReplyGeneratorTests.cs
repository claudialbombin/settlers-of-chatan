using System;
using System.Collections.Generic;
using System.Linq;
using Chatan.AI;
using Chatan.Core;
using Chatan.Negotiation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Chatan.Tests
{
    /// <summary>Tests for <see cref="TemplateReplyGenerator"/> and for the canned lines in the project.</summary>
    public class TemplateReplyGeneratorTests
    {
        private const string AssetPath = "Assets/_Project/Data/Prompts/Templates/ReplyTemplates.asset";

        private static readonly ReplySituation[] OwnVoice =
            { ReplySituation.Accept, ReplySituation.Reject, ReplySituation.Counter, ReplySituation.Closing };

        private ReplyTemplates _templates;
        private PersonalityProfile _personality;

        [SetUp]
        public void SetUp()
        {
            _templates = ScriptableObject.CreateInstance<ReplyTemplates>();
            _personality = ScriptableObject.CreateInstance<PersonalityProfile>();
            _personality.id = PersonalityId.Greedy;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_templates);
            Object.DestroyImmediate(_personality);
        }

        private void AddGeneric(ReplySituation situation, params string[] lines) =>
            _templates.generic.Add(new ReplyTemplates.GenericLines { situation = situation, lines = lines.ToList() });

        /// <summary>A context in which the bot has to express <paramref name="situation"/>: 2 grain for 1 ore, countered with 3.</summary>
        private ReplyContext ContextFor(ReplySituation situation)
        {
            var context = new ReplyContext
            {
                Personality = _personality,
                HumanIntent = IntentType.Propose,
                OfferOnTable = new TradeOffer { Give = new ResourceBundle(grain: 2), Receive = new ResourceBundle(ore: 1) }
            };

            void Decide(TradeDecisionType type, TradeReason reason) => context.Decision = new TradeDecision { Type = type, Reason = reason };

            void NoOffer(IntentType intent)
            {
                context.HumanIntent = intent;
                context.OfferOnTable = null;
            }

            switch (situation)
            {
                case ReplySituation.Accept: Decide(TradeDecisionType.Accept, TradeReason.GoodDeal); break;
                case ReplySituation.Reject: Decide(TradeDecisionType.Reject, TradeReason.TooLittle); break;
                case ReplySituation.BotLacksIt: Decide(TradeDecisionType.Reject, TradeReason.DontHaveIt); break;
                case ReplySituation.HumanLacksIt: Decide(TradeDecisionType.Reject, TradeReason.YouDontHaveIt); break;
                case ReplySituation.Counter:
                    Decide(TradeDecisionType.Counter, TradeReason.AlmostThere);
                    context.CounterOffer = new TradeOffer { Give = new ResourceBundle(grain: 3), Receive = new ResourceBundle(ore: 1) };
                    break;
                case ReplySituation.Closing:
                    Decide(TradeDecisionType.Reject, TradeReason.TooLittle);
                    context.SessionClosing = true;
                    break;
                case ReplySituation.Confirmed: context.HumanIntent = IntentType.Accept; break;
                case ReplySituation.HumanRejected: NoOffer(IntentType.Reject); break;
                case ReplySituation.AskNeeds: NoOffer(IntentType.AskNeeds); break;
                case ReplySituation.SmallTalk: NoOffer(IntentType.SmallTalk); break;
                default: NoOffer(IntentType.Unknown); break;
            }

            return context;
        }

        [Test]
        public void SituationOf_ReadsEveryContext([Values] ReplySituation situation) =>
            Assert.AreEqual(situation, TemplateReplyGenerator.SituationOf(ContextFor(situation)));

        [Test]
        public void AcceptingWithNothingOnTheTable_IsSmallTalk() =>
            Assert.AreEqual(ReplySituation.SmallTalk, TemplateReplyGenerator.SituationOf(new ReplyContext { HumanIntent = IntentType.Accept }));

        [Test]
        public void Placeholders_AreFilledIn()
        {
            AddGeneric(ReplySituation.Counter, "{give} no, {counterGive} por {counterReceive}");

            Assert.AreEqual("2 trigos no, 3 trigos por 1 mineral", new TemplateReplyGenerator(_templates).Generate(ContextFor(ReplySituation.Counter)));
        }

        [Test]
        public void OwnLines_WinOverTheGenericOnes()
        {
            AddGeneric(ReplySituation.Reject, "genérica");
            AddGeneric(ReplySituation.Accept, "genérica");
            _templates.sets.Add(new ReplyTemplates.PersonalityLines
            {
                personality = PersonalityId.Greedy, situation = ReplySituation.Reject, lines = new List<string> { "propia" }
            });
            var generator = new TemplateReplyGenerator(_templates);

            Assert.AreEqual("Propia", generator.Generate(ContextFor(ReplySituation.Reject)));
            Assert.AreEqual("Genérica", generator.Generate(ContextFor(ReplySituation.Accept)));
        }

        [Test]
        public void SameLine_IsNotSaidTwiceInARow()
        {
            AddGeneric(ReplySituation.SmallTalk, "Uno", "Dos");
            var generator = new TemplateReplyGenerator(_templates);
            string previous = generator.Generate(ContextFor(ReplySituation.SmallTalk));

            for (int i = 0; i < 10; i++)
            {
                string line = generator.Generate(ContextFor(ReplySituation.SmallTalk));
                Assert.AreNotEqual(previous, line);
                previous = line;
            }
        }

        [Test]
        public void WithoutLines_StillAnswers()
        {
            Assert.AreEqual(TemplateReplyGenerator.LastResort, new TemplateReplyGenerator(_templates).Generate(ContextFor(ReplySituation.Accept)));
            Assert.AreEqual(TemplateReplyGenerator.LastResort, new TemplateReplyGenerator(null).Generate(ContextFor(ReplySituation.Accept)));
        }

        [Test]
        public void ProjectLines_CoverEveryPersonalityAndSituation()
        {
            ReplyTemplates project = AssetDatabase.LoadAssetAtPath<ReplyTemplates>(AssetPath);
            Assert.IsNotNull(project, $"missing {AssetPath}");

            foreach (PersonalityId id in Enum.GetValues(typeof(PersonalityId)))
            {
                foreach (ReplySituation situation in OwnVoice)
                {
                    int count = project.sets.Where(s => s.personality == id && s.situation == situation).Sum(s => s.lines.Count);
                    Assert.GreaterOrEqual(count, 2, $"{id} {situation}");
                }
            }

            foreach (ReplySituation situation in Enum.GetValues(typeof(ReplySituation)))
            {
                Assert.GreaterOrEqual(project.LinesFor(null, situation).Count, 2, $"generic {situation}");
            }
        }

        [Test]
        public void ProjectLines_PassTheGuard()
        {
            ReplyTemplates project = AssetDatabase.LoadAssetAtPath<ReplyTemplates>(AssetPath);
            _personality.bluffing = 0f;

            IEnumerable<(ReplySituation Situation, string Line)> all =
                project.sets.SelectMany(s => s.lines.Select(l => (s.situation, l)))
                    .Concat(project.generic.SelectMany(s => s.lines.Select(l => (s.situation, l))));
            foreach ((ReplySituation situation, string line) in all)
            {
                ReplyContext context = ContextFor(situation);
                string text = TemplateReplyGenerator.Fill(line, context);

                Assert.IsTrue(ReplyGuard.IsAcceptable(text, context, out string why), $"{situation}: \"{text}\" → {why}");
            }
        }
    }
}
