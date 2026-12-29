// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ETL
{
    /// <summary>Per-row rejection envelope capturing the durable rejection context.</summary>
    public sealed class RejectionEnvelope
    {
        /// <summary>Creates a new rejection envelope.</summary>
        /// <param name="sourceId">Opaque source identifier.</param>
        /// <param name="batchDigest">Hash of the batch/recipe that produced this row.</param>
        /// <param name="stage">Processing stage where rejection occurred.</param>
        /// <param name="reasonCode">Machine-readable reason code.</param>
        /// <param name="retryable">Whether the row may be retried after correction.</param>
        /// <param name="originalReference">Protected reference to the original row data (redacted summary).</param>
        /// <param name="redactedSummary">Redacted summary for operator review (no PII/raw values).</param>
        /// <param name="receiptState">Destination receipt state at time of rejection.</param>
        public RejectionEnvelope(string sourceId, string batchDigest, string stage, string reasonCode, bool retryable, string originalReference, string redactedSummary, string receiptState)
        {
            SourceId = sourceId;
            BatchDigest = batchDigest;
            Stage = stage;
            ReasonCode = reasonCode;
            Retryable = retryable;
            OriginalReference = originalReference;
            RedactedSummary = redactedSummary;
            ReceiptState = receiptState;
        }

        /// <summary>Gets the opaque source identifier.</summary>
        public string SourceId { get; }

        /// <summary>Gets hash of the batch/recipe that produced this row.</summary>
        public string BatchDigest { get; }

        /// <summary>Gets processing stage where rejection occurred.</summary>
        public string Stage { get; }

        /// <summary>Gets machine-readable reason code.</summary>
        public string ReasonCode { get; }

        /// <summary>Gets whether the row may be retried after correction.</summary>
        public bool Retryable { get; }

        /// <summary>Gets protected reference to the original row data.</summary>
        public string OriginalReference { get; }

        /// <summary>Gets redacted summary for operator review (no PII/raw values).</summary>
        public string RedactedSummary { get; }

        /// <summary>Gets destination receipt state at time of rejection.</summary>
        public string ReceiptState { get; }
    }
}