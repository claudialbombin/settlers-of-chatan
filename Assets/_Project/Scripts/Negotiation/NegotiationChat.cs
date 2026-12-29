using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Chatan.AI;
using Chatan.Core;
using Chatan.LLM;

namespace Chatan.Negotiation
{
    /// <summary>
    /// The chats of the human with every bot during one turn: what has been said, when it is
    /// allowed to write and what happens when a deal is closed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It knows nothing about the UI: <c>ChatPanel</c> draws it and repaints on <see cref="Changed"/>.
    /// Only one bot answers at a time, because the language model runs on the player's computer.
    /// </para>
    /// <para>
    /// Everything is forgotten when the human's turn ends, and an answer that arrives later is
    /// thrown away. Call <see cref="Subscribe"/> when the match starts and <see cref="Unsubscribe"/>
    /// when it ends.
    /// </para>
    /// </remarks>
    public class NegotiationChat
    {
        /// <summary>Notice shown during the turns of the bots.</summary>
        public const string NotYourTurn = "Solo puedes negociar en tu turno.";

        /// <summary>Notice shown before the main phase.</summary>
        public const string NotMainPhase = "Tira los dados antes de negociar.";

        /// <summary>System message when a deal is no longer possible.</summary>
        public const string CannotExecute = "El trato no se puede hacer: alguien ya no tiene esos recursos.";

        /// <summary>System message when the human agrees to a counter-offer without having the cards.</summary>
        public const string CannotPay = "No tienes suficientes recursos para este trato.";

        /// <summary>System message when the human presses "Rechazar".</summary>
        public const string OfferRejected = "Has rechazado la oferta.";

        /// <summary>System message when something unexpected fails.</summary>
        public const string Failed = "Algo ha fallado en la negociación. Prueba otra vez.";

        private static readonly IReadOnlyList<ChatMessage> NoMessages = new ChatMessage[0];

        private readonly int _humanId;
        private readonly NegotiationManager _manager;
        private readonly ITradeExecutor _executor;
        private readonly RelationshipBook _relationships;
        private readonly Action<Exception> _onError;
        private readonly Dictionary<int, List<ChatMessage>> _messages = new Dictionary<int, List<ChatMessage>>();

        private GameState _state;
        private CancellationTokenSource _waiting;

        /// <summary>Creates the chats.</summary>
        /// <param name="humanId">The human player.</param>
        /// <param name="manager">Keeps the negotiation with each bot.</param>
        /// <param name="executor">Carries out the accepted deals.</param>
        /// <param name="relationships">Learns about the closed deals. Can be null.</param>
        /// <param name="onError">Receives unexpected exceptions, to log them. Can be null.</param>
        public NegotiationChat(int humanId, NegotiationManager manager, ITradeExecutor executor,
            RelationshipBook relationships = null, Action<Exception> onError = null)
        {
            _humanId = humanId;
            _manager = manager ?? throw new ArgumentNullException(nameof(manager));
            _executor = executor ?? throw new ArgumentNullException(nameof(executor));
            _relationships = relationships;
            _onError = onError;
        }

        /// <summary>Something to repaint: a message, an offer, the notice or the bot that is writing.</summary>
        public event Action Changed;

        /// <summary>The bot that is thinking its answer, or null.</summary>
        public int? ThinkingBot { get; private set; }

        /// <summary>Starts listening to <see cref="GameEvents"/>.</summary>
        public void Subscribe()
        {
            Unsubscribe();
            GameEvents.StateChanged += OnStateChanged;
        }

        /// <summary>Stops listening to <see cref="GameEvents"/> and drops the answer being waited for.</summary>
        public void Unsubscribe()
        {
            GameEvents.StateChanged -= OnStateChanged;
            CancelWaiting();
        }

        /// <summary>The player with that id, or null.</summary>
        public PlayerState Player(int id) => _state?.Players.FirstOrDefault(p => p.Id == id);

        /// <summary>The human player, or null before the match starts.</summary>
        public PlayerState HumanPlayer => Player(_humanId);

        /// <summary>What has been said with that bot this turn.</summary>
        public IReadOnlyList<ChatMessage> MessagesWith(int botId) =>
            _messages.TryGetValue(botId, out List<ChatMessage> list) ? list : NoMessages;

        /// <summary>The deal waiting for the human's answer, or null. The human is always the one who gives <c>Give</c>.</summary>
        public TradeOffer OfferFrom(int botId)
        {
            NegotiationSession session = _manager.Peek(botId);
            bool canAnswer = session != null && session.Status == SessionStatus.Open && LockReason(botId) == null;
            return canAnswer ? session.PendingBotOffer : null;
        }

        /// <summary>Whether the waiting deal is the bot's counter-offer and not the human's own offer.</summary>
        public bool IsCounterOffer(int botId) =>
            _manager.Peek(botId)?.History.LastOrDefault(t => t.Decision != null)?.Decision.Type == TradeDecisionType.Counter;

        /// <summary>Whether the human holds what the deal asks for.</summary>
        public bool HumanCanPay(TradeOffer offer) => HumanPlayer != null && HumanPlayer.Resources.Contains(offer.Give);

        /// <summary>Why the human cannot write to that bot right now, in Spanish, or null if they can.</summary>
        public string LockReason(int botId)
        {
            if (_state == null || _state.CurrentPlayer.Id != _humanId)
            {
                return NotYourTurn;
            }

            if (_state.Phase != GamePhase.Main)
            {
                return NotMainPhase;
            }

            if (ThinkingBot != null)
            {
                return $"Espera a que conteste {NameOf(ThinkingBot.Value)}.";
            }

            return _manager.Peek(botId)?.Status == SessionStatus.Closed ? ClosedText(botId) : null;
        }

        /// <summary>
        /// Sends a message and waits for the answer. Does nothing if the text is empty or the
        /// chat is locked. Never throws.
        /// </summary>
        public async Task SendAsync(int botId, string text)
        {
            if (string.IsNullOrWhiteSpace(text) || LockReason(botId) != null)
            {
                return;
            }

            var waiting = new CancellationTokenSource();
            _waiting = waiting;
            NegotiationSession session = _manager.Get(botId);
            ThinkingBot = botId;
            Add(botId, Speaker.Human, text.Trim());

            try
            {
                NegotiationTurn turn = await session.HandleHumanMessageAsync(text.Trim(), _state, waiting.Token);
                if (waiting.IsCancellationRequested)
                {
                    return;   // the turn ended while the bot was thinking
                }

                ThinkingBot = null;
                Add(botId, turn.Speaker, turn.Text);
                if (session.Status == SessionStatus.DealAccepted)
                {
                    Execute(botId, session.PendingBotOffer);
                }
                else if (session.Status == SessionStatus.Closed)
                {
                    Add(botId, Speaker.System, ClosedText(botId));
                }
            }
            catch (Exception e)
            {
                if (!waiting.IsCancellationRequested)
                {
                    _onError?.Invoke(e);
                    ThinkingBot = null;
                    Add(botId, Speaker.System, Failed);
                }
            }
            finally
            {
                if (_waiting == waiting)
                {
                    _waiting = null;
                    ThinkingBot = null;
                }

                waiting.Dispose();
                Changed?.Invoke();
            }
        }

        /// <summary>The human pressed "Aceptar".</summary>
        public void AcceptOffer(int botId)
        {
            if (OfferFrom(botId) != null)
            {
                Execute(botId, _manager.Get(botId).AcceptPendingFromButton());
            }
        }

        /// <summary>The human pressed "Rechazar".</summary>
        public void RejectOffer(int botId)
        {
            if (OfferFrom(botId) != null)
            {
                _manager.Get(botId).RejectPendingFromButton();
                Add(botId, Speaker.System, OfferRejected);
            }
        }

        private void Execute(int botId, TradeOffer deal)
        {
            if (!_executor.CanExecute(deal, _state))
            {
                if (HumanCanPay(deal))
                {
                    Add(botId, Speaker.System, CannotExecute);
                }
                else if (IsCounterOffer(botId))
                {
                    Add(botId, Speaker.System, CannotPay);   // the bot asked for it: nobody bluffed
                }
                else
                {
                    _relationships?.OnBluffFound(botId, _humanId);
                    Add(botId, Speaker.System, BluffText(botId));
                }

                return;
            }

            _executor.Execute(deal, _state);
            _relationships?.OnTradeCompleted(_humanId, botId);
            Add(botId, Speaker.System,
                $"Trato cerrado: das {PromptBuilder.Spanish(deal.Give)} y recibes {PromptBuilder.Spanish(deal.Receive)}.");
        }

        private void OnStateChanged(GameState state)
        {
            _state = state;
            if (state != null && state.CurrentPlayer.Id != _humanId)
            {
                CancelWaiting();
                _manager.ResetAll();
                _messages.Clear();
            }

            Changed?.Invoke();
        }

        private void CancelWaiting()
        {
            CancellationTokenSource waiting = _waiting;
            _waiting = null;
            ThinkingBot = null;
            waiting?.Cancel();
        }

        private void Add(int botId, Speaker speaker, string text)
        {
            if (!_messages.TryGetValue(botId, out List<ChatMessage> list))
            {
                _messages[botId] = list = new List<ChatMessage>();
            }

            list.Add(new ChatMessage(speaker, text));
            Changed?.Invoke();
        }

        private string ClosedText(int botId) => $"{NameOf(botId)} no quiere seguir negociando este turno.";

        /// <summary>System message when the human offered cards they do not have.</summary>
        public string BluffText(int botId) => $"No tienes esas cartas: {NameOf(botId)} ha pillado tu farol y se ha enfadado.";

        private string NameOf(int botId) => Player(botId)?.Name ?? "El bot";
    }
}
