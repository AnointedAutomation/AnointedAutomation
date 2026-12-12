// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// What one transform did: the text it wrote, or why it wrote none. Immutable, so a mapper can turn the outcome
    /// into a finding and keep a message for the person who reads the report.
    /// </summary>
    public sealed class TransformOutcome
    {
        internal TransformOutcome(TransformStatus status, string? text, string? message)
        {
            this.status = status;
            Text = text;
            Message = message;
        }

        /// <summary>What the transform did.</summary>
        public TransformStatus status { get; }

        /// <summary>The text the transform wrote, or null when it wrote none.</summary>
        public string? Text { get; }

        /// <summary>What happened, for a person to read, or null when the transform wrote text.</summary>
        public string? Message { get; }
    }
}
