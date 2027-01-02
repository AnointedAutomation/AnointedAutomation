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
    /// Background service that loads the country data at startup and refreshes it on the interval. Does nothing
    /// when country blocking is off, when <see cref="CountryBlockOptions.DownloadRirData"/> is false, or when the
    /// host registered its own <see cref="ICountryLookup"/>.
    /// </summary>
    public sealed class CountryDataRefreshService : BackgroundService
    {
        private readonly CountryBlockOptions _options;
        private readonly CountryDataRefresher _refresher;
        private readonly ICountryLookup _registeredLookup;
        private readonly CountryDataState _state;

        /// <summary>
        /// Initializes a new instance of the <see cref="CountryDataRefreshService"/> class.
        /// </summary>
        /// <param name="options">The options.</param>
        /// <param name="state">The live data.</param>
        /// <param name="refresher">The refresher.</param>
        /// <param name="registeredLookup">The lookup the middleware uses.</param>
        public CountryDataRefreshService(CountryBlockOptions options, CountryDataState state, CountryDataRefresher refresher, ICountryLookup registeredLookup)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(refresher);
            ArgumentNullException.ThrowIfNull(registeredLookup);
            _options = options;
            _state = state;
            _refresher = refresher;
            _registeredLookup = registeredLookup;
        }

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.Enabled || !_options.DownloadRirData || !object.ReferenceEquals(_registeredLookup, _state))
            {
                return;
            }
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await _refresher.RefreshAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    IPBlacklistMiddleware.AddLog(LogMessage.Error("CountryBlock refresh cycle crashed; will retry.", ex));
                }
                await Task.Delay(_state.HasData ? _options.RefreshInterval : _options.RetryInterval, stoppingToken).ConfigureAwait(false);
            }
        }
    }
}
