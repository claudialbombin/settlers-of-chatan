using System;
using Chatan.Negotiation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chatan.UI
{
    /// <summary>
    /// Summary of the deal waiting for the human: what they give, what they get and the
    /// "Aceptar" and "Rechazar" buttons.
    /// </summary>
    public class TradeOfferPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private ResourceBundleView youGive;
        [SerializeField] private ResourceBundleView youGet;
        [SerializeField] private Button acceptButton;
        [SerializeField] private Button rejectButton;

        [Tooltip("Shown when the human does not hold what the deal asks for.")]
        [SerializeField] private GameObject cannotPayNotice;

        /// <summary>The human pressed "Aceptar".</summary>
        public event Action Accepted;

        /// <summary>The human pressed "Rechazar".</summary>
        public event Action Rejected;

        /// <summary>Whether it is on screen.</summary>
        public bool IsShown => gameObject.activeSelf;

        /// <summary>Whether "Aceptar" can be pressed.</summary>
        public bool CanAccept => acceptButton.interactable;

        /// <summary>Shows a deal.</summary>
        /// <param name="offer">The deal, from the human's side.</param>
        /// <param name="botName">The other player.</param>
        /// <param name="isCounter">Whether the bot changed what the human asked for.</param>
        /// <param name="canPay">Whether the human holds what they would give.</param>
        public void Show(TradeOffer offer, string botName, bool isCounter, bool canPay)
        {
            gameObject.SetActive(true);
            title.text = isCounter ? $"Contraoferta de {botName}" : $"{botName} acepta este trato";
            youGive.Show(offer.Give);
            youGet.Show(offer.Receive);
            // The human may go through with their own bluff; the notice warns them.
            acceptButton.interactable = canPay || !isCounter;
            cannotPayNotice.SetActive(!canPay);
        }

        /// <summary>Hides it.</summary>
        public void Hide() => gameObject.SetActive(false);

        private void Awake()
        {
            acceptButton.onClick.AddListener(() => Accepted?.Invoke());
            rejectButton.onClick.AddListener(() => Rejected?.Invoke());
        }
    }
}
