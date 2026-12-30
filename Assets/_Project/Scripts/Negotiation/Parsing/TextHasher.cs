using System;
using System.Text;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Turns a sentence into the numbers the intent network reads: how many times each group of
    /// three letters appears, hashed into <see cref="Dim"/> slots and scaled to length 1.
    /// </summary>
    /// <remarks>
    /// <c>Training/intent_classifier/features.py</c> does exactly the same: change both or neither,
    /// or the network will read nonsense.
    /// </remarks>
    public static class TextHasher
    {
        /// <summary>Numbers per sentence.</summary>
        public const int Dim = 512;

        private const int GramLength = 3;

        /// <summary>The vector of a sentence. All zeros when there is no text.</summary>
        public static float[] Featurize(string text)
        {
            string padded = $" {ResourceLexicon.Normalize(text)} ";
            var vector = new float[Dim];
            for (int i = 0; i + GramLength <= padded.Length; i++)
            {
                vector[Fnv1a32(Encoding.UTF8.GetBytes(padded.Substring(i, GramLength))) % Dim] += 1f;
            }

            double sum = 0;
            foreach (float value in vector)
            {
                sum += value * value;
            }

            if (sum > 0)
            {
                double norm = Math.Sqrt(sum);
                for (int i = 0; i < Dim; i++)
                {
                    vector[i] = (float)(vector[i] / norm);
                }
            }

            return vector;
        }

        // FNV-1a: tiny, and the same in every language (unlike string.GetHashCode).
        private static uint Fnv1a32(byte[] data)
        {
            uint hash = 0x811C9DC5;
            foreach (byte b in data)
            {
                hash = unchecked((hash ^ b) * 0x01000193);
            }

            return hash;
        }
    }
}
