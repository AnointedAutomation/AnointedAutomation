// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Firecrawl
{
    /// <summary>Safe error with no response body or credentials.</summary>
    public sealed class FirecrawlException : Exception
    {
        /// <summary>Creates a Firecrawl failure.</summary>
        /// <param name="kind">The failure classification.</param>
        /// <param name="retryAfter">The server-provided delay, when present.</param>
        /// <param name="innerException">The underlying exception, when present.</param>
        public FirecrawlException(FirecrawlFailure kind, TimeSpan? retryAfter = null, Exception? innerException = null)
            : base("Firecrawl " + kind, innerException)
        {
            this.kind = kind;
            this.retryAfter = retryAfter;
        }

        /// <summary>Failure classification.</summary>
        public FirecrawlFailure kind { get; }

        /// <summary>Server-provided delay, when present.</summary>
        public TimeSpan? retryAfter { get; }
    }
}
