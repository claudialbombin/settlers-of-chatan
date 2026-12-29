using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Chatan.Core;
using Chatan.Negotiation;

namespace Chatan.LLM
{
    /// <summary>
    /// Fake language model with canned answers. It lets the parser, the reply generator
    /// and the chat be built and tested without Ollama, without internet and without
    /// waiting seconds for each answer.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="LlmPurpose.ParseIntent"/>: reads the message with
    /// <see cref="RuleBasedIntentParser"/> and returns the JSON the real intent parser expects,
    /// with the resources and amounts of the message. What the rules do not understand is
    /// <c>unknown</c>; the mock never makes up an offer. Resource names in the JSON are
    /// lower-case English (<c>grain</c>, <c>ore</c>...) on purpose, to match the parser's
    /// data class.
    /// </para>
    /// <para>
    /// <see cref="LlmPurpose.GenerateReply"/>: a random line from a fixed pool, chosen by
    /// the <c>decision: accept|reject|counter</c> marker that the prompt builder writes in
    /// the last message. If that marker format changes there, change it here too.
    /// </para>
    /// </remarks>
    public class MockLanguageModel : ILanguageModel
    {
        /// <summary>Marker the prompt builder writes for an accepted trade.</summary>
        public const string AcceptMarker = "decision: accept";

        /// <summary>Marker the prompt builder writes for a rejected trade.</summary>
        public const string RejectMarker = "decision: reject";

        /// <summary>Marker the prompt builder writes for a counter-offer.</summary>
        public const string CounterMarker = "decision: counter";

        /// <summary>Lines used when the decision is to accept.</summary>
        public static readonly IReadOnlyList<string> AcceptLines = new[] { "¡Trato hecho!", "Me parece justo, acepto.", "Venga, va." };

        /// <summary>Lines used when the decision is to reject.</summary>
        public static readonly IReadOnlyList<string> RejectLines = new[] { "Ni lo sueñes.", "No me interesa.", "Paso, gracias." };

        /// <summary>Lines used when the bot makes a counter-offer.</summary>
        public static readonly IReadOnlyList<string> CounterLines = new[] { "Casi... ¿y si me das uno más?", "Te hago una contraoferta." };

        /// <summary>Lines used when there is no decision marker (small talk).</summary>
        public static readonly IReadOnlyList<string> SmallTalkLines = new[] { "Mmm, a ver qué me ofreces.", "Hablemos de negocios." };

        private readonly TimeSpan _fakeDelay;
        private readonly Random _random;

        /// <summary>Creates the mock.</summary>
        /// <param name="fakeDelaySeconds">
        /// Artificial wait before answering. Use a value above 0 to see the chat's
        /// "typing..." indicator; keep it at 0 in tests.
        /// </param>
        /// <param name="seed">Seed for picking reply lines, so runs are reproducible.</param>
        public MockLanguageModel(float fakeDelaySeconds = 0f, int seed = 42)
        {
            _fakeDelay = TimeSpan.FromSeconds(Math.Max(0f, fakeDelaySeconds));
            _random = new Random(seed);
        }

        /// <inheritdoc/>
        public string DisplayName => "Mock";

        /// <inheritdoc/>
        public async Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            if (request == null || !request.HasMessages)
            {
                return LlmResponse.Fail("Empty request: there is no message to answer.");
            }

            try
            {
                if (_fakeDelay > TimeSpan.Zero)
                {
                    await Task.Delay(_fakeDelay, cancellationToken);
                }

                cancellationToken.ThrowIfCancellationRequested();

                string lastMessage = request.Messages.Last().Content ?? string.Empty;
                float latency = (float)stopwatch.Elapsed.TotalSeconds;

                return request.Purpose switch
                {
                    LlmPurpose.ParseIntent => LlmResponse.Ok(FakeParse(lastMessage), latency),
                    LlmPurpose.GenerateReply => LlmResponse.Ok(FakeReply(lastMessage.ToLowerInvariant()), latency),
                    _ => LlmResponse.Fail($"Unknown purpose: {request.Purpose}.", latency)
                };
            }
            catch (OperationCanceledException)
            {
                return LlmResponse.Fail("Cancelled.", (float)stopwatch.Elapsed.TotalSeconds);
            }
            catch (Exception exception)
            {
                // The contract forbids throwing: report anything unexpected as a failure.
                return LlmResponse.Fail($"Mock error: {exception.Message}", (float)stopwatch.Elapsed.TotalSeconds);
            }
        }

        private static string FakeParse(string message)
        {
            string text = message.StartsWith(PromptBuilder.PlayerPrefix, StringComparison.Ordinal)
                ? message.Substring(PromptBuilder.PlayerPrefix.Length)
                : message;

            // As if a deal were pending, so "acepto" and "no" are always recognised; the
            // hybrid parser ignores them when there is nothing to answer.
            ParsedIntent intent = RuleBasedIntentParser.Parse(text, 0, 1, hasPendingBotOffer: true).Intent;
            string name = intent.Type switch
            {
                IntentType.Propose => "propose",
                IntentType.Counter => "propose",
                IntentType.Accept => "accept",
                IntentType.Reject => "reject",
                IntentType.AskNeeds => "ask_needs",
                IntentType.SmallTalk => "smalltalk",
                _ => "unknown"
            };
            ResourceBundle give = intent.Offer?.Give ?? ResourceBundle.Empty;
            ResourceBundle receive = intent.Offer?.Receive ?? ResourceBundle.Empty;
            return $"{{\"intent\":\"{name}\",\"give\":{ToJson(give)},\"receive\":{ToJson(receive)}}}";
        }

        private static string ToJson(ResourceBundle b) =>
            $"{{\"wood\":{b.Wood},\"brick\":{b.Brick},\"wool\":{b.Wool},\"grain\":{b.Grain},\"ore\":{b.Ore}}}";

        /// <summary>Picks a canned line matching the decision marker in the text.</summary>
        private string FakeReply(string text)
        {
            IReadOnlyList<string> pool = SelectReplyPool(text);
            return pool[_random.Next(pool.Count)];
        }

        private static IReadOnlyList<string> SelectReplyPool(string text)
        {
            if (text.Contains(AcceptMarker))
            {
                return AcceptLines;
            }

            if (text.Contains(RejectMarker))
            {
                return RejectLines;
            }

            if (text.Contains(CounterMarker))
            {
                return CounterLines;
            }

            return SmallTalkLines;
        }
    }
}
