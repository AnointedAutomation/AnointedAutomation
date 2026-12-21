// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Reconciliation
{
    /// <summary>
    /// One matched pair: a left record and a right record of the same bucket within the amount tolerance.
    /// </summary>
    public sealed class MatchedPair
    {
        /// <summary>
        /// Creates a matched pair.
        /// </summary>
        /// <param name="leftId">The id of the matched left record.</param>
        /// <param name="rightId">The id of the matched right record.</param>
        /// <param name="difference">The right amount minus the left amount.</param>
        internal MatchedPair(string leftId, string rightId, decimal difference)
        {
            LeftId = leftId;
            RightId = rightId;
            Difference = difference;
        }

        /// <summary>Gets the right amount minus the left amount; zero for an exact match.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public decimal Difference { get; }

        /// <summary>Gets the id of the matched record on the left side.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string LeftId { get; }

        /// <summary>Gets the id of the matched record on the right side.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string RightId { get; }
    }
}
