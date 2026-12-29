namespace Chatan.Negotiation
{
    /// <summary>Says what kind of message a sentence is, and how sure it is.</summary>
    public interface IIntentClassifier
    {
        /// <summary>Classifies one message.</summary>
        /// <returns>The most likely intent and its probability, from 0 to 1.</returns>
        (IntentType Type, float Confidence) Classify(string text);
    }
}
