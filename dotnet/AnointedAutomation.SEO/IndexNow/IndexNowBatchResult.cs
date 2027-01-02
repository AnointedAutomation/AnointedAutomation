// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.SEO.IndexNow
{

    /// <summary>The answer to one batch of at most <see cref="IndexNowOptions.MaxUrlsPerCall"/> URLs.</summary>
    public sealed class IndexNowBatchResult
    {
        /// <summary>Creates a batch answer.</summary>
        /// <param name="statusCode">The typed answer.</param>
        /// <param name="httpStatusCode">The HTTP status; 0 when the request never reached the endpoint.</param>
        /// <param name="count">How many URLs the batch held.</param>
        /// <param name="message">The endpoint's body or the transport error, when there is one.</param>
        public IndexNowBatchResult(IndexNowStatus statusCode, int httpStatusCode, int count, string? message = null)
        {
            this.statusCode = statusCode;
            this.httpStatusCode = httpStatusCode;
            this.count = count;
            Message = message;
        }

        /// <summary>True for <see cref="IndexNowStatus.Ok"/> and <see cref="IndexNowStatus.Accepted"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Accepted { get { return statusCode == IndexNowStatus.Ok || statusCode == IndexNowStatus.Accepted; } }

        /// <summary>How many URLs the batch held.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int count { get; }

        /// <summary>The HTTP status; 0 when the request never reached the endpoint.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int httpStatusCode { get; }

        /// <summary>The endpoint's body or the transport error, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Message { get; }

        /// <summary>The typed answer.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IndexNowStatus statusCode { get; }
    }
}
