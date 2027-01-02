// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

using static AnointedAutomation.Deliverability.ReportSerialization;

namespace AnointedAutomation.Deliverability.Readiness
{

    /// <summary>
    /// The readiness of one provider: the score from 0 to 100 (null when nothing could be scored), whether the sender
    /// is ready, every requirement in table order, and the failed and not-assessed ids in table order.
    /// </summary>
    public sealed class ProviderReadiness
    {
        private readonly IReadOnlyList<string> _failed;
        private readonly IReadOnlyList<string> _notAssessed;
        private readonly IReadOnlyList<RequirementResult> _requirements;

        /// <summary>Creates a provider result. The score is the only caller, so the constructor stays internal.</summary>
        /// <param name="provider">The provider: <c>gmail</c> or <c>yahoo</c>.</param>
        /// <param name="ready">True when no hard requirement failed or went unassessed.</param>
        /// <param name="score">The weighted score, or null when no requirement could be scored.</param>
        /// <param name="requirements">Every requirement of the provider, in table order.</param>
        /// <param name="failed">The failed requirement ids, in table order.</param>
        /// <param name="notAssessed">The not-assessed requirement ids, in table order.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal ProviderReadiness(
            string provider,
            bool ready,
            int? score,
            IReadOnlyList<RequirementResult> requirements,
            IReadOnlyList<string> failed,
            IReadOnlyList<string> notAssessed)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }
            if (requirements == null)
            {
                throw new ArgumentNullException(nameof(requirements));
            }
            if (failed == null)
            {
                throw new ArgumentNullException(nameof(failed));
            }
            if (notAssessed == null)
            {
                throw new ArgumentNullException(nameof(notAssessed));
            }

            Provider = provider;
            Ready = ready;
            Score = score;
            _requirements = new List<RequirementResult>(requirements).AsReadOnly();
            _failed = new List<string>(failed).AsReadOnly();
            _notAssessed = new List<string>(notAssessed).AsReadOnly();
        }

        /// <summary>The failed requirement ids, in table order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<string> Failed { get { return _failed; } }

        /// <summary>The not-assessed requirement ids, in table order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<string> NotAssessed { get { return _notAssessed; } }

        /// <summary>The provider: <c>gmail</c> or <c>yahoo</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Provider { get; }

        /// <summary>True when no hard requirement failed or went unassessed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Ready { get; }

        /// <summary>Every requirement of the provider, in table order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<RequirementResult> Requirements { get { return _requirements; } }

        /// <summary>The weighted score from 0 to 100, or null when no requirement could be scored.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int? Score { get; }
    }
}
