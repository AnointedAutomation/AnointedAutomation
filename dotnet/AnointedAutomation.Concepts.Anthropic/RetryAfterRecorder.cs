// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Concepts.Anthropic
{

    /// <summary>
    /// The Retry-After delay seen by one attempt, if the response carried one.
    /// </summary>
    internal sealed class RetryAfterSlot
    {
        public TimeSpan? Delay { get; set; }
    }
}
