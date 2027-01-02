// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Microsoft.Extensions.Hosting;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>Downloads one country data file.</summary>
    public interface ICountryDataFetcher
    {
        /// <summary>
        /// Downloads one URL.
        /// </summary>
        /// <param name="url">The URL.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The response body.</returns>
        Task<string> FetchAsync(string url, CancellationToken cancellationToken);
    }
}
