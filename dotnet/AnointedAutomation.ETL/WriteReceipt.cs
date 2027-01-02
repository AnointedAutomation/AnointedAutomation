// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>Result of a target write attempt.</summary>
    public sealed class WriteReceipt
    {
        /// <summary>Creates a receipt.</summary>
        /// <param name="status">Status.</param>
        /// <param name="message">Safe message.</param>
        public WriteReceipt(WriteStatus status, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new System.ArgumentException("The write receipt message must not be empty.", nameof(message));
            }

            Status = status;
            Message = message;
        }

        /// <summary>Gets message.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Message { get; }

        /// <summary>Gets status.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public WriteStatus Status { get; }
    }
}
