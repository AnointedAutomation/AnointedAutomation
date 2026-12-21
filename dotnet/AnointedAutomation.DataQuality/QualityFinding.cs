// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// One result of running a field check over a row: the 0-based row, the field, the check's rule id and the
    /// failure code.
    /// </summary>
    public sealed class QualityFinding
    {
        /// <summary>
        /// Creates a finding.
        /// </summary>
        /// <param name="row">The 0-based position of the row in the input list.</param>
        /// <param name="field">The field the finding applies to.</param>
        /// <param name="ruleId">The rule id of the check that produced the finding.</param>
        /// <param name="code">The stable failure code for this finding.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="row"/> is negative.</exception>
        /// <exception cref="ArgumentNullException">Any string argument is null.</exception>
        public QualityFinding(int row, string field, string ruleId, string code)
        {
            if (row < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(row), "A finding row must not be negative.");
            }

            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (ruleId == null)
            {
                throw new ArgumentNullException(nameof(ruleId));
            }

            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }

            Row = row;
            Field = field;
            RuleId = ruleId;
            Code = code;
        }

        /// <summary>Gets the stable failure code for this finding.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Code { get; }

        /// <summary>Gets the field this finding applies to.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Field { get; }

        /// <summary>Gets the 0-based position of the row in the input list.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int Row { get; }

        /// <summary>Gets the rule id of the check that produced this finding.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string RuleId { get; }
    }
}
