// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.APIMiddleware.Utility;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>Confirms that an IP really belongs to a crawler.</summary>
    public interface ICrawlerVerifier
    {
        /// <summary>
        /// Verifies by reverse DNS plus forward confirmation.
        /// </summary>
        /// <param name="address">The client address.</param>
        /// <param name="hostSuffixes">The accepted host name suffixes.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>True only when the address verifiably belongs to the crawler.</returns>
        Task<bool> VerifyAsync(IPAddress address, IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken);
    }
}
