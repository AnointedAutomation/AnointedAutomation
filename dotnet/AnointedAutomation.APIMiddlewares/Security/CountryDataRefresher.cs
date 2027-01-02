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

    /// <summary>
    /// Downloads the registry files and swaps them into <see cref="CountryDataState"/>. If any file fails to
    /// download or yields no ranges the whole refresh is discarded: the failure is logged at Error and the last
    /// good data stays (a half-loaded refresh would silently drop a region).
    /// </summary>
    public sealed class CountryDataRefresher
    {
        private readonly ICountryDataFetcher _fetcher;
        private readonly CountryBlockOptions _options;
        private readonly CountryDataState _state;

        /// <summary>
        /// Initializes a new instance of the <see cref="CountryDataRefresher"/> class.
        /// </summary>
        /// <param name="state">The live data.</param>
        /// <param name="fetcher">The downloader.</param>
        /// <param name="options">The options.</param>
        public CountryDataRefresher(CountryDataState state, ICountryDataFetcher fetcher, CountryBlockOptions options)
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(fetcher);
            ArgumentNullException.ThrowIfNull(options);
            _state = state;
            _fetcher = fetcher;
            _options = options;
        }

        /// <summary>
        /// Runs one refresh.
        /// </summary>
        /// <param name="cancellationToken">Cancellation (shutdown); rethrown without an error log.</param>
        /// <returns>True when new data was swapped in.</returns>
        public async Task<bool> RefreshAsync(CancellationToken cancellationToken)
        {
            try
            {
                RirDelegatedCountryLookup.Builder builder = new RirDelegatedCountryLookup.Builder();
                foreach (string url in _options.ResolveDataUrls())
                {
                    string body = await _fetcher.FetchAsync(url, cancellationToken).ConfigureAwait(false);
                    if (builder.Add(body) == 0)
                    {
                        throw new FormatException("Country data file had no allocated ranges: " + url);
                    }
                }
                _state.Replace(builder.Build());
                return true;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Error(
                    "CountryBlock data refresh failed; " + (_state.HasData ? "keeping the last good data." : "no data loaded yet, unknown-country policy applies."), ex));
                return false;
            }
        }
    }
}
