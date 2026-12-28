using System;
using System.Threading;
using System.Threading.Tasks;
using Chatan.Core;
using Chatan.LLM;
using Newtonsoft.Json;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Asks the language model what the human meant and checks its answer. Anything that is
    /// not a valid answer becomes <see cref="IntentType.Unknown"/>; it never throws for bad JSON.
    /// </summary>
    public class LlmIntentParser
    {
        private readonly ILanguageModel _model;

        /// <summary>Creates the parser.</summary>
        public LlmIntentParser(ILanguageModel model) => _model = model ?? throw new ArgumentNullException(nameof(model));

        /// <summary>Parses <paramref name="text"/> with the model.</summary>
        /// <param name="text">What the human wrote.</param>
        /// <param name="humanId">The human's player id.</param>
        /// <param name="botId">The bot's player id.</param>
        /// <param name="lastBotOffer">The bot's last offer in words (<see cref="PromptBuilder.DescribeOffer"/>), or null.</param>
        /// <param name="ct">Cancels the request.</param>
        /// <returns>The intent, or null when the model did not answer (no network, timeout...).</returns>
        public async Task<ParsedIntent> ParseAsync(string text, int humanId, int botId, string lastBotOffer, CancellationToken ct)
        {
            LlmResponse response = await _model.CompleteAsync(PromptBuilder.BuildParseRequest(text, lastBotOffer), ct);
            return response.Success ? FromJson(response.Text, humanId, botId) : null;
        }

        /// <summary>Turns the model's answer into an intent. Public so it can be tested without a model.</summary>
        public static ParsedIntent FromJson(string raw, int humanId, int botId)
        {
            string json = ExtractJsonObject(raw);
            if (json == null)
            {
                return Unknown();
            }

            IntentDto dto;
            try
            {
                dto = JsonConvert.DeserializeObject<IntentDto>(json, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            }
            catch (JsonException)
            {
                return Unknown();
            }

            IntentType type = dto?.Intent?.Trim().ToLowerInvariant() switch
            {
                "propose" => IntentType.Propose,
                "accept" => IntentType.Accept,
                "reject" => IntentType.Reject,
                "counter" => IntentType.Counter,
                "ask_needs" => IntentType.AskNeeds,
                "smalltalk" => IntentType.SmallTalk,
                _ => IntentType.Unknown
            };

            if (type != IntentType.Propose && type != IntentType.Counter)
            {
                return new ParsedIntent { Type = type };
            }

            var offer = new TradeOffer
            {
                FromPlayerId = humanId,
                ToPlayerId = botId,
                Give = dto.Give?.ToBundle() ?? ResourceBundle.Empty,
                Receive = dto.Receive?.ToBundle() ?? ResourceBundle.Empty
            };
            return OfferValidator.IsSane(offer, out _) ? new ParsedIntent { Type = type, Offer = offer } : Unknown();
        }

        /// <summary>The text from the first '{' to the last '}' (models sometimes add words around), or null.</summary>
        public static string ExtractJsonObject(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            int start = text.IndexOf('{');
            int end = text.LastIndexOf('}');
            return start >= 0 && end > start ? text.Substring(start, end - start + 1) : null;
        }

        private static ParsedIntent Unknown() => new ParsedIntent { Type = IntentType.Unknown };

        private class IntentDto
        {
            [JsonProperty("intent")] public string Intent = null;
            [JsonProperty("give")] public ResourcesDto Give = null;
            [JsonProperty("receive")] public ResourcesDto Receive = null;
        }

        private class ResourcesDto
        {
            [JsonProperty("wood")] public int Wood = 0;
            [JsonProperty("brick")] public int Brick = 0;
            [JsonProperty("wool")] public int Wool = 0;
            [JsonProperty("grain")] public int Grain = 0;
            [JsonProperty("ore")] public int Ore = 0;

            public ResourceBundle ToBundle() => new ResourceBundle(Wood, Brick, Wool, Grain, Ore);
        }
    }
}
