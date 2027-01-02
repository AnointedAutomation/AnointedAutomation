// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

using static AnointedAutomation.Deliverability.ReportSerialization;

namespace AnointedAutomation.Deliverability.Readiness
{
    /// <summary>
    /// How one requirement came out for one provider: its stable id, the status, whether it is required for bulk
    /// senders, and its weight in the score.
    /// </summary>
    public sealed class RequirementResult
    {
        /// <summary>Creates a requirement result. The score is the only caller, so the constructor stays internal.</summary>
        /// <param name="id">The stable requirement id from the table.</param>
        /// <param name="status">How the requirement came out.</param>
        /// <param name="hard">True when the sender is not ready while the requirement is failed or not assessed.</param>
        /// <param name="weight">The weight of the requirement in the score, 0 to 100.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
        internal RequirementResult(string id, RequirementStatus status, bool hard, int weight)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            Id = id;
            Status = status;
            Hard = hard;
            Weight = weight;
        }

        /// <summary>True when the sender is not ready while the requirement is failed or not assessed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool Hard { get; }

        /// <summary>The stable requirement id from the table, for example <c>dmarc</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>How the requirement came out.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public RequirementStatus Status { get; }

        /// <summary>The weight of the requirement in the score, 0 to 100.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int Weight { get; }
    }
}
