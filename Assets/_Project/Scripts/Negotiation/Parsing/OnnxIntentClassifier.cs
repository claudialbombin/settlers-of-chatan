using System;
using Unity.InferenceEngine;

namespace Chatan.Negotiation
{
    /// <summary>
    /// Runs the network trained in <c>Training/intent_classifier</c>. It takes no noticeable time and needs
    /// neither Ollama nor internet.
    /// </summary>
    /// <remarks>Call it from the main thread, and <see cref="Dispose"/> it when it is no longer needed.</remarks>
    public sealed class OnnxIntentClassifier : IIntentClassifier, IDisposable
    {
        // Same order as LABELS in features.py.
        private static readonly IntentType[] Labels =
        {
            IntentType.Propose, IntentType.Accept, IntentType.Reject, IntentType.Counter,
            IntentType.AskNeeds, IntentType.SmallTalk, IntentType.Unknown
        };

        private readonly Worker _worker;

        /// <summary>Loads the network.</summary>
        public OnnxIntentClassifier(ModelAsset asset)
        {
            if (asset == null)
            {
                throw new ArgumentNullException(nameof(asset));
            }

            // It is tiny: sending it to the graphics card would take longer than running it.
            _worker = new Worker(ModelLoader.Load(asset), BackendType.CPU);
        }

        /// <inheritdoc/>
        public (IntentType Type, float Confidence) Classify(string text)
        {
            using var input = new Tensor<float>(new TensorShape(1, TextHasher.Dim), TextHasher.Featurize(text));
            _worker.Schedule(input);
            float[] probabilities = ((Tensor<float>)_worker.PeekOutput()).DownloadToArray();

            int best = 0;
            for (int i = 1; i < probabilities.Length; i++)
            {
                if (probabilities[i] > probabilities[best])
                {
                    best = i;
                }
            }

            return (Labels[best], probabilities[best]);
        }

        /// <inheritdoc/>
        public void Dispose() => _worker.Dispose();
    }
}
