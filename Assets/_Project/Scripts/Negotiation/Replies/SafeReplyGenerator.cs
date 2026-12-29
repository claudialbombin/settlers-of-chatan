using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Chatan.Negotiation
{
    /// <summary>
    /// The reply generator the game uses: the LLM's sentence when <see cref="ReplyGuard"/>
    /// lets it through, otherwise a canned line.
    /// </summary>
    /// <remarks>
    /// A discarded sentence is asked for again once, only if there seems to be time for it. The
    /// limit of each call is the model's own (<c>LlmSettings.timeoutSeconds</c>); there is no
    /// timer here because it would cancel the web request outside Unity's main thread.
    /// </remarks>
    public class SafeReplyGenerator : IReplyGenerator
    {
        private readonly IReplyGenerator _llm;
        private readonly TemplateReplyGenerator _templates;
        private readonly float _budgetSeconds;
        private readonly Action<string> _log;

        /// <summary>Creates the generator.</summary>
        /// <param name="llm">Usually an <see cref="LlmReplyGenerator"/>. Null uses only canned lines.</param>
        /// <param name="templates">The canned lines.</param>
        /// <param name="budgetSeconds">Seconds both attempts should fit in, e.g. <c>LlmSettings.timeoutSeconds</c>.</param>
        /// <param name="log">Receives each discarded sentence and why, e.g. <c>Debug.Log</c>. It can be null.</param>
        public SafeReplyGenerator(IReplyGenerator llm, TemplateReplyGenerator templates, float budgetSeconds, Action<string> log = null)
        {
            _llm = llm;
            _templates = templates ?? throw new ArgumentNullException(nameof(templates));
            _budgetSeconds = budgetSeconds;
            _log = log;
        }

        /// <inheritdoc/>
        public async Task<string> GenerateAsync(ReplyContext context, CancellationToken ct)
        {
            if (_llm == null)
            {
                return _templates.Generate(context);
            }

            Stopwatch watch = Stopwatch.StartNew();
            string reply = await _llm.GenerateAsync(context, ct);
            if (IsGood(reply, context))
            {
                return reply;
            }

            // No answer at all (Ollama closed, timeout, cancelled) would only fail again.
            bool timeForAnother = watch.Elapsed.TotalSeconds * 2 <= _budgetSeconds;
            if (reply != null && timeForAnother && !ct.IsCancellationRequested)
            {
                reply = await _llm.GenerateAsync(context, ct);
                if (IsGood(reply, context))
                {
                    return reply;
                }
            }

            return _templates.Generate(context);
        }

        private bool IsGood(string reply, ReplyContext context)
        {
            if (reply == null)
            {
                return false;
            }

            if (ReplyGuard.IsAcceptable(reply, context, out string why))
            {
                return true;
            }

            _log?.Invoke($"[Respuesta descartada] {why}: {reply}");
            return false;
        }
    }
}
