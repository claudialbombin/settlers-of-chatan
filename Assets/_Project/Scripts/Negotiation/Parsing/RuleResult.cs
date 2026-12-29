namespace Chatan.Negotiation
{
    /// <summary>What <see cref="RuleBasedIntentParser"/> understood, and whether it is sure.</summary>
    public class RuleResult
    {
        /// <summary>The intent. Unknown when <see cref="Confident"/> is false.</summary>
        public ParsedIntent Intent;

        /// <summary>True when the rules are sure of what the message means.</summary>
        public bool Confident;
    }
}
