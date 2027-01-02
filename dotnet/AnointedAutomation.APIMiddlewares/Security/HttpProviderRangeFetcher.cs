// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.APIMiddleware.Security
{

    /// <summary>
    /// <see cref="IProviderRangeFetcher"/> over <see cref="HttpClient"/>.
    /// </summary>
    public sealed class HttpProviderRangeFetcher : IProviderRangeFetcher
    {
        private readonly HttpClient _client;

        /// <summary>
        /// Initializes a new instance of the <see cref="HttpProviderRangeFetcher"/> class.
        /// </summary>
        /// <param name="client">The HTTP client (its Timeout applies to each download).</param>
        public HttpProviderRangeFetcher(HttpClient client)
        {
            ArgumentNullException.ThrowIfNull(client);
            _client = client;
        }

        /// <inheritdoc />
        public Task<string> FetchAsync(string url, CancellationToken cancellationToken)
        {
            return HttpTextFetcher.FetchAsync(_client, url, cancellationToken);
        }
    }
}
