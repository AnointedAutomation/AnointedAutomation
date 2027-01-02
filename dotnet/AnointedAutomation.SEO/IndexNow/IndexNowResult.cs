// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.SEO.IndexNow
{

    /// <summary>
    /// The answers to a whole submission, including one <see cref="IndexNowBatchResult"/> per batch when the URL list
    /// was split.
    /// </summary>
    public sealed class IndexNowResult
    {
        private readonly List<IndexNowBatchResult> _batches;

        /// <summary>Creates a result from its batches.</summary>
        /// <param name="batches">The batch answers. A null list is treated as empty.</param>
        /// <exception cref="ArgumentException">A batch is null.</exception>
        public IndexNowResult(IEnumerable<IndexNowBatchResult>? batches = null)
        {
            _batches = new List<IndexNowBatchResult>();
            if (batches == null)
            {
                return;
            }
            foreach (IndexNowBatchResult batch in batches)
            {
                if (batch == null)
                {
                    throw new ArgumentException("A batch result is null.", nameof(batches));
                }
                _batches.Add(batch);
            }
        }

        /// <summary>True when every batch was accepted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Accepted
        {
            get
            {
                for (int i = 0; i < _batches.Count; i++)
                {
                    if (!_batches[i].Accepted)
                    {
                        return false;
                    }
                }
                return _batches.Count > 0;
            }
        }

        /// <summary>One answer per submitted batch, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<IndexNowBatchResult> Batches { get { return _batches; } }

        /// <summary>The first message that is set, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? Message
        {
            get
            {
                for (int i = 0; i < _batches.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(_batches[i].Message))
                    {
                        return _batches[i].Message;
                    }
                }
                return null;
            }
        }

        /// <summary>
        /// The overall answer: the first failing batch, else <see cref="IndexNowStatus.Accepted"/> when any batch was
        /// accepted and <see cref="IndexNowStatus.Ok"/> when every batch was.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IndexNowStatus statusCode
        {
            get
            {
                IndexNowStatus status = IndexNowStatus.None;
                for (int i = 0; i < _batches.Count; i++)
                {
                    if (!_batches[i].Accepted)
                    {
                        return _batches[i].statusCode;
                    }
                    status = _batches[i].statusCode == IndexNowStatus.Accepted ? IndexNowStatus.Accepted : IndexNowStatus.Ok;
                }
                return status;
            }
        }

        /// <summary>How many URLs were submitted in total.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int UrlCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _batches.Count; i++)
                {
                    count += _batches[i].count;
                }
                return count;
            }
        }

        /// <summary>Renders every batch answer on one line, for a log or a console tool.</summary>
        /// <returns>The readable summary.</returns>
        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(Accepted ? "accepted" : "not accepted");
            builder.Append(" (").Append(UrlCount.ToString(CultureInfo.InvariantCulture)).Append(" URL(s) in ");
            builder.Append(_batches.Count.ToString(CultureInfo.InvariantCulture)).Append(" batch(es))");
            for (int i = 0; i < _batches.Count; i++)
            {
                IndexNowBatchResult batch = _batches[i];
                builder.Append('\n').Append("  batch ").Append((i + 1).ToString(CultureInfo.InvariantCulture));
                builder.Append(": ").Append(batch.statusCode.ToString());
                builder.Append(" (").Append(batch.httpStatusCode.ToString(CultureInfo.InvariantCulture)).Append(')');
            }
            return builder.ToString();
        }
    }
}
