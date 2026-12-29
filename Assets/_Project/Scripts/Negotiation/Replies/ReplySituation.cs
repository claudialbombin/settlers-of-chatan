namespace Chatan.Negotiation
{
    /// <summary>What the bot has to express, used to pick a canned line.</summary>
    /// <remarks>Keep the order stable: Unity serializes enums by their numeric value.</remarks>
    public enum ReplySituation
    {
        /// <summary>Accepts the human's offer.</summary>
        Accept,

        /// <summary>Rejects it, without saying why.</summary>
        Reject,

        /// <summary>Makes a counter-offer.</summary>
        Counter,

        /// <summary>The human accepted the deal on the table.</summary>
        Confirmed,

        /// <summary>The human rejected the bot's offer.</summary>
        HumanRejected,

        /// <summary>The human asks what the bot needs.</summary>
        AskNeeds,

        /// <summary>Chatter.</summary>
        SmallTalk,

        /// <summary>The parser did not understand the message.</summary>
        NotUnderstood,

        /// <summary>Last answer: the bot ends the negotiation.</summary>
        Closing,

        /// <summary>Rejects because the bot does not have what is asked for.</summary>
        BotLacksIt,

        /// <summary>Rejects because the human does not have what they offer.</summary>
        HumanLacksIt
    }
}
