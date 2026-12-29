using System;
using System.Collections.Generic;
using Chatan.AI;
using UnityEngine;

namespace Chatan.Negotiation
{
    /// <summary>The canned lines of every personality, editable in the Inspector.</summary>
    /// <remarks>
    /// Placeholders: <c>{give}</c> and <c>{receive}</c> (what the human offers and asks for),
    /// <c>{counterGive}</c> and <c>{counterReceive}</c> (the same in the counter-offer) and
    /// <c>{name}</c> (the bot).
    /// </remarks>
    [CreateAssetMenu(menuName = "Chatan/Reply Templates", fileName = "ReplyTemplates")]
    public class ReplyTemplates : ScriptableObject
    {
        /// <summary>Lines of one personality in one situation.</summary>
        [Serializable]
        public class PersonalityLines
        {
            public PersonalityId personality;
            public ReplySituation situation;
            [TextArea(1, 3)] public List<string> lines = new List<string>();
        }

        /// <summary>Lines any personality can say in one situation.</summary>
        [Serializable]
        public class GenericLines
        {
            public ReplySituation situation;
            [TextArea(1, 3)] public List<string> lines = new List<string>();
        }

        [Tooltip("Frases de cada personalidad.")]
        public List<PersonalityLines> sets = new List<PersonalityLines>();

        [Tooltip("Se usan si una personalidad no tiene frases para una situación.")]
        public List<GenericLines> generic = new List<GenericLines>();

        /// <summary>The lines to choose from. Empty when nobody wrote any.</summary>
        /// <param name="personality">The bot's personality, or null to use the generic lines.</param>
        /// <param name="situation">What the bot has to express.</param>
        public IReadOnlyList<string> LinesFor(PersonalityId? personality, ReplySituation situation)
        {
            if (personality.HasValue)
            {
                PersonalityLines own = sets.Find(s => s.personality == personality.Value && s.situation == situation && s.lines.Count > 0);
                if (own != null)
                {
                    return own.lines;
                }
            }

            GenericLines shared = generic.Find(s => s.situation == situation && s.lines.Count > 0);
            return shared != null ? shared.lines : (IReadOnlyList<string>)Array.Empty<string>();
        }
    }
}
