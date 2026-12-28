using System.Collections.Generic;
using Chatan.Core;
using Chatan.Negotiation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chatan.UI
{
    /// <summary>
    /// The window where the human negotiates with one bot. It opens by clicking the bot's card.
    /// </summary>
    /// <remarks>
    /// It only draws a <see cref="NegotiationChat"/> and passes on what the human types or
    /// presses. This component stays active; what is shown and hidden is <c>window</c>.
    /// Closing the window does not stop the bot: its answer will be there on opening it again.
    /// </remarks>
    public class ChatPanel : MonoBehaviour
    {
        private static readonly Color SystemColor = new Color(0.25f, 0.25f, 0.3f, 1f);

        [Header("Window")]
        [SerializeField] private GameObject window;
        [SerializeField] private TMP_Text header;
        [SerializeField] private Button closeButton;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private TMP_InputField input;
        [SerializeField] private Button sendButton;

        [Tooltip("Why the human cannot write right now.")]
        [SerializeField] private TMP_Text notice;

        [SerializeField] private TypingIndicator typing;
        [SerializeField] private TradeOfferPopup popup;

        [Header("Bubbles")]
        [SerializeField] private ChatMessageView humanBubble;
        [SerializeField] private ChatMessageView botBubble;
        [SerializeField] private ChatMessageView systemBubble;

        private readonly List<ChatMessageView> _bubbles = new List<ChatMessageView>();
        private NegotiationChat _chat;
        private PlayerInfoPanel _cards;
        private int _botId;
        private bool _focusWhenUnlocked;

        /// <summary>Whether the window is open.</summary>
        public bool IsOpen => window.activeSelf;

        /// <summary>Connects the window to the chats and to the cards that open it. Pass nulls to disconnect.</summary>
        public void Bind(NegotiationChat chat, PlayerInfoPanel cards)
        {
            if (_chat != null)
            {
                _chat.Changed -= Refresh;
            }

            if (_cards != null)
            {
                _cards.BotCardClicked -= Open;
            }

            _chat = chat;
            _cards = cards;
            if (_chat != null)
            {
                _chat.Changed += Refresh;
            }

            if (_cards != null)
            {
                _cards.BotCardClicked += Open;
            }
        }

        /// <summary>Opens the chat with that bot.</summary>
        public void Open(int botId)
        {
            if (_chat?.Player(botId) == null)
            {
                return;
            }

            ClearBubbles();
            _botId = botId;
            window.SetActive(true);
            _focusWhenUnlocked = true;
            Refresh();
        }

        /// <summary>Closes the window.</summary>
        public void Close() => window.SetActive(false);

        private void Awake()
        {
            sendButton.onClick.AddListener(Send);
            closeButton.onClick.AddListener(Close);
            input.onSubmit.AddListener(_ => Send());
            popup.Accepted += () => _chat?.AcceptOffer(_botId);
            popup.Rejected += () => _chat?.RejectOffer(_botId);
        }

        private void OnDestroy() => Bind(null, null);

        private void Send()
        {
            string text = input.text;
            if (_chat == null || string.IsNullOrWhiteSpace(text) || _chat.LockReason(_botId) != null)
            {
                return;
            }

            input.text = string.Empty;
            _focusWhenUnlocked = true;
            _ = _chat.SendAsync(_botId, text);   // it never throws; the answer arrives through Changed
        }

        private void Refresh()
        {
            if (!IsOpen)
            {
                return;
            }

            PlayerState bot = _chat.Player(_botId);
            header.text = $"Negociando con {bot.Name}";
            RefreshBubbles(bot);

            bool isWriting = _chat.ThinkingBot == _botId;
            if (isWriting)
            {
                typing.Show(bot.Name);
            }
            else
            {
                typing.Hide();
            }

            string reason = _chat.LockReason(_botId);
            notice.gameObject.SetActive(reason != null && !isWriting);
            notice.text = reason;
            input.interactable = reason == null;
            sendButton.interactable = reason == null;
            if (reason == null && _focusWhenUnlocked)
            {
                _focusWhenUnlocked = false;
                input.ActivateInputField();
            }

            TradeOffer offer = _chat.OfferFrom(_botId);
            if (offer != null)
            {
                popup.Show(offer, bot.Name, _chat.IsCounterOffer(_botId), _chat.HumanCanPay(offer));
            }
            else
            {
                popup.Hide();
            }
        }

        private void RefreshBubbles(PlayerState bot)
        {
            IReadOnlyList<ChatMessage> messages = _chat.MessagesWith(_botId);
            if (messages.Count < _bubbles.Count)
            {
                ClearBubbles();   // a new turn started
            }

            if (messages.Count == _bubbles.Count)
            {
                return;
            }

            for (int i = _bubbles.Count; i < messages.Count; i++)
            {
                _bubbles.Add(NewBubble(messages[i], bot));
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.verticalNormalizedPosition = 0f;
        }

        private ChatMessageView NewBubble(ChatMessage message, PlayerState bot)
        {
            ChatMessageView prefab = message.Speaker switch
            {
                Speaker.Human => humanBubble,
                Speaker.Bot => botBubble,
                _ => systemBubble
            };
            Color color = message.Speaker switch
            {
                Speaker.Human => _chat.HumanPlayer.Color,
                Speaker.Bot => bot.Color,
                _ => SystemColor
            };
            ChatMessageView bubble = Instantiate(prefab, scroll.content);
            bubble.Show(bot.Name, message.Text, color);
            return bubble;
        }

        private void ClearBubbles()
        {
            foreach (ChatMessageView bubble in _bubbles)
            {
                // Destroy waits until the end of the frame; inactive, it no longer takes up space.
                bubble.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(bubble.gameObject);
                }
                else
                {
                    DestroyImmediate(bubble.gameObject);
                }
            }

            _bubbles.Clear();
        }
    }
}
