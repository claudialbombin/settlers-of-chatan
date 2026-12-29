namespace Chatan.Negotiation
{
    /// <summary>Who understood a message.</summary>
    public enum ParseSource
    {
        /// <summary><see cref="RuleBasedIntentParser"/>.</summary>
        Rules,

        /// <summary>The trained network (<see cref="OnnxIntentClassifier"/>).</summary>
        Classifier,

        /// <summary>The language model.</summary>
        Llm
    }
}
