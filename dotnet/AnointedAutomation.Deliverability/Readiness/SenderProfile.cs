// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Deliverability.Unsubscribe;

namespace AnointedAutomation.Deliverability.Readiness
{
    /// <summary>
    /// What the caller sends: the volume, which decides the bulk-sender requirements, the message kind, which decides
    /// the one-click unsubscribe requirement, and the optional spam rate from the provider's postmaster tools, which no
    /// DNS record carries. Every value is validated here, so the score never guesses a default.
    /// </summary>
    public sealed class SenderProfile
    {
        /// <summary>Creates a profile.</summary>
        /// <param name="volume">The sending volume. <see cref="SenderVolume.None"/> is rejected.</param>
        /// <param name="kind">The message kind. <see cref="MessageKind.None"/> is rejected.</param>
        /// <param name="spamRatePercent">The spam rate as a percentage, 0 to 100, or null when it is unknown.</param>
        /// <exception cref="ArgumentException">The volume or the message kind is undetermined.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="spamRatePercent"/> is outside 0 to 100.</exception>
        public SenderProfile(SenderVolume volume, MessageKind kind, decimal? spamRatePercent)
        {
            if (volume == SenderVolume.None)
            {
                throw new ArgumentException("A sender profile needs a volume: Bulk or NonBulk.", nameof(volume));
            }
            if (kind == MessageKind.None)
            {
                throw new ArgumentException("A sender profile needs a message kind: Marketing or Transactional.", nameof(kind));
            }
            if (spamRatePercent.HasValue && (spamRatePercent.Value < 0m || spamRatePercent.Value > 100m))
            {
                throw new ArgumentOutOfRangeException(nameof(spamRatePercent), "A spam rate must be 0 to 100 percent.");
            }

            Volume = volume;
            Kind = kind;
            SpamRatePercent = spamRatePercent;
        }

        /// <summary>The message kind: marketing or transactional.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public MessageKind Kind { get; }

        /// <summary>The spam rate from the provider's postmaster tools as a percentage, or null when it is unknown.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public decimal? SpamRatePercent { get; }

        /// <summary>The sending volume: bulk or not bulk.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public SenderVolume Volume { get; }
    }
}
