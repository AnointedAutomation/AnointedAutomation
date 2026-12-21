// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Pipelines
{
    /// <summary>
    /// The context of one pipeline run. Every <see cref="Pipeline{TIn, TOut}.RunAsync"/> call creates its own
    /// context, so concurrent runs share nothing.
    /// </summary>
    public sealed class StageContext
    {
        /// <summary>
        /// Creates the context of one run with a fresh run id and an empty item dictionary.
        /// </summary>
        /// <param name="runId">The run id, unique per run.</param>
        internal StageContext(string runId)
        {
            RunId = runId;
            Items = new Dictionary<string, object>(StringComparer.Ordinal);
        }

        /// <summary>Gets the item dictionary the stages of this run share.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IDictionary<string, object> Items { get; }

        /// <summary>Gets the run id, unique to this run.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string RunId { get; }
    }
}
