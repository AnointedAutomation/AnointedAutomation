// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Optimization.Logging;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>
    /// Blocks (403) requests by country of origin: <see cref="CountryBlockMode.Block"/> blocks listed countries,
    /// <see cref="CountryBlockMode.AllowOnly"/> allows only listed ones. Off unless
    /// <see cref="CountryBlockOptions.Enabled"/>. The unknown-country behavior is explicit configuration.
    /// </summary>
    public class CountryBlockMiddleware
    {
        private readonly Func<IpNetworkList> _cloudflareEdge;
        private readonly HashSet<string> _countries;
        private readonly PathExemptions _exemptions;
        private readonly ICountryLookup _lookup;
        private readonly RequestDelegate _next;
        private readonly CountryBlockOptions _options;
        private readonly IpNetworkList _trustedProxies;

        /// <summary>
        /// Initializes a new instance of the <see cref="CountryBlockMiddleware"/> class.
        /// </summary>
        /// <param name="next">The next middleware.</param>
        /// <param name="options">The options (validated here).</param>
        /// <param name="lookup">The IP to country source.</param>
        public CountryBlockMiddleware(RequestDelegate next, CountryBlockOptions options, ICountryLookup lookup)
            : this(next, options, lookup, () => ClientIpResolver.CloudflareEdge)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CountryBlockMiddleware"/> class with a live source of
        /// Cloudflare edge ranges (for example the refreshed list held by the IP allowlist).
        /// </summary>
        /// <param name="next">The next middleware.</param>
        /// <param name="options">The options (validated here).</param>
        /// <param name="lookup">The IP to country source.</param>
        /// <param name="cloudflareEdge">Returns the current Cloudflare edge ranges; read on every request.</param>
        public CountryBlockMiddleware(RequestDelegate next, CountryBlockOptions options, ICountryLookup lookup, Func<IpNetworkList> cloudflareEdge)
        {
            ArgumentNullException.ThrowIfNull(next);
            _cloudflareEdge = cloudflareEdge ?? throw new ArgumentNullException(nameof(cloudflareEdge));
            _next = next;
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _lookup = lookup ?? throw new ArgumentNullException(nameof(lookup));
            _options.Validate();
            _countries = _options.BuildCountrySet();
            _exemptions = new PathExemptions(_options.ExemptPaths);
            _trustedProxies = _options.ClientIp.BuildTrustedProxies();
        }

        /// <summary>
        /// Checks the request.
        /// </summary>
        /// <param name="context">The HTTP context.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            if (!_options.Enabled || _exemptions.IsExempt(context.Request.Path))
            {
                await _next(context);
                return;
            }
            IpNetworkList cloudflareEdge = _cloudflareEdge();
            IPAddress? client = ClientIpResolver.Resolve(context, _trustedProxies, _options.ClientIp.HonorCfConnectingIp, cloudflareEdge, ClientIpHeaderSetting.Effective(_options.ClientIp.ClientIpHeader));
            // One shared non-routable list (ClientIpResolver), never a private copy: the country block and the ban rules must agree on who is not a visitor.
            if (client != null && _options.AllowPrivateAddresses && ClientIpResolver.IsNonPublic(client))
            {
                await _next(context);
                return;
            }
            string? country = ResolveCountry(context, client, cloudflareEdge);
            string? reason = Decide(country);
            if (reason != null)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                    "CountryBlock blocked " + (client == null ? "(no client address)" : client.ToString())
                    + " country=" + (country == null ? "unknown" : country) + " " + ApiUtility.DescribeRequest(context) + ": " + reason + "."));
                return;
            }
            await _next(context);
        }

        private string? Decide(string? country)
        {
            if (country == null)
            {
                return _options.RequireUnknownCountry() == UnknownCountryAction.Block ? "country unknown (UnknownCountry=Block)" : null;
            }
            bool listed = _countries.Contains(country.ToUpperInvariant());
            if (_options.RequireMode() == CountryBlockMode.Block)
            {
                return listed ? "country is on the block list" : null;
            }
            return listed ? null : "country is not on the allow-only list";
        }

        private string? ResolveCountry(HttpContext context, IPAddress? client, IpNetworkList cloudflareEdge)
        {
            // Only a Cloudflare edge sets CF-IPCountry; any other trusted proxy may relay a client's forged copy.
            if (_options.UseCfIpCountryHeader && ClientIpResolver.IsPeerCloudflare(context, _trustedProxies, cloudflareEdge))
            {
                string header = context.Request.Headers["CF-IPCountry"].ToString().Trim();
                // Cloudflare sends XX when it does not know and T1 for Tor; neither is a country.
                if (header.Length == 2 && char.IsAsciiLetter(header[0]) && char.IsAsciiLetter(header[1]) && !header.Equals("XX", StringComparison.OrdinalIgnoreCase) && !header.Equals("T1", StringComparison.OrdinalIgnoreCase))
                {
                    return header.ToUpperInvariant();
                }
            }
            return client == null ? null : _lookup.Lookup(client);
        }
    }
}
