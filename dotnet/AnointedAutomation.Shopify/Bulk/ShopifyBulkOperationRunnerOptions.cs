// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Shopify bulk operations over ShopifyGraphQlClient:
//   query:    bulkOperationRunQuery -> poll node(id:) -> stream the result JSONL
//   mutation: stagedUploadsCreate -> upload the JSONL once -> bulkOperationRunMutation(stagedUploadPath = "key")
//             -> poll node(id:) -> stream the result JSONL
// The starts are unkeyed mutations, so the client never resends them after an unknown outcome (that surfaces as a
// ShopifyGraphQlException with Outcome Indeterminate). Only a DEFINITE refusal because another bulk operation is
// running is retried, after a backoff wait. Polling backs off; a poll failure re-polls until MaxWait.
// Results are streamed line by line, never loaded whole.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Shopify.GraphQL;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Shopify.Bulk
{
    /// <summary>Timing collaborators of <see cref="ShopifyBulkOperationRunner"/>. Every property is required.</summary>
    public sealed class ShopifyBulkOperationRunnerOptions
    {
        /// <summary>Clock for the deadlines.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public required TimeProvider Clock { get; init; }

        /// <summary>How the runner waits (Task.Delay in production, a recorder in tests).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public required Func<TimeSpan, CancellationToken, Task> Delay { get; init; }

        /// <summary>Longest wait between polls (the interval doubles up to this).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public required TimeSpan MaxPollInterval { get; init; }

        /// <summary>How long one operation (or a busy slot) is waited on before giving up.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public required TimeSpan MaxWait { get; init; }

        /// <summary>First wait between polls.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public required TimeSpan PollInterval { get; init; }

        /// <summary>2 s first poll, 30 s cap, 25 h budget (Shopify stops a bulk operation after about 24 h).</summary>
        public static ShopifyBulkOperationRunnerOptions Standard() => new ShopifyBulkOperationRunnerOptions
        {
            PollInterval = TimeSpan.FromSeconds(2),
            MaxPollInterval = TimeSpan.FromSeconds(30),
            MaxWait = TimeSpan.FromHours(25),
            Delay = (wait, token) => Task.Delay(wait, token),
            Clock = TimeProvider.System,
        };
    }
}
