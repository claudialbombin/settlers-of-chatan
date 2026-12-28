using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Chatan.Core;

namespace Chatan.Negotiation
{
    /// <summary>
    /// The words players use for resources and small numbers, and the text clean-up done
    /// before looking them up. All keys are lower-case and without accents.
    /// </summary>
    public static class ResourceLexicon
    {
        /// <summary>Every known way of naming a resource.</summary>
        public static readonly IReadOnlyDictionary<string, ResourceType> Words = new Dictionary<string, ResourceType>
        {
            { "madera", ResourceType.Wood }, { "maderas", ResourceType.Wood }, { "lena", ResourceType.Wood },
            { "tronco", ResourceType.Wood }, { "troncos", ResourceType.Wood }, { "wood", ResourceType.Wood },

            { "ladrillo", ResourceType.Brick }, { "ladrillos", ResourceType.Brick }, { "arcilla", ResourceType.Brick },
            { "arcillas", ResourceType.Brick }, { "barro", ResourceType.Brick }, { "brick", ResourceType.Brick },

            { "lana", ResourceType.Wool }, { "lanas", ResourceType.Wool }, { "oveja", ResourceType.Wool },
            { "ovejas", ResourceType.Wool }, { "wool", ResourceType.Wool },

            { "trigo", ResourceType.Grain }, { "trigos", ResourceType.Grain }, { "cereal", ResourceType.Grain },
            { "cereales", ResourceType.Grain }, { "grano", ResourceType.Grain }, { "granos", ResourceType.Grain },
            { "grain", ResourceType.Grain },

            { "mineral", ResourceType.Ore }, { "minerales", ResourceType.Ore }, { "piedra", ResourceType.Ore },
            { "piedras", ResourceType.Ore }, { "roca", ResourceType.Ore }, { "rocas", ResourceType.Ore },
            { "ore", ResourceType.Ore }
        };

        /// <summary>Numbers written as words. "par" is 2, as in "un par de ovejas".</summary>
        public static readonly IReadOnlyDictionary<string, int> Numbers = new Dictionary<string, int>
        {
            { "un", 1 }, { "una", 1 }, { "uno", 1 }, { "dos", 2 }, { "par", 2 }, { "tres", 3 },
            { "cuatro", 4 }, { "cinco", 5 }, { "seis", 6 }, { "siete", 7 }
        };

        /// <summary>
        /// Lower-case, no accents, punctuation turned into spaces and single spaces:
        /// "¡Te dóy DOS ovejas!" → "te doy dos ovejas".
        /// </summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(text.Length);
            foreach (char c in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                {
                    continue;   // the accent of the previous letter
                }

                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                }
                else if (sb.Length > 0 && sb[sb.Length - 1] != ' ')
                {
                    sb.Append(' ');
                }
            }

            return sb.ToString().TrimEnd();
        }
    }
}
