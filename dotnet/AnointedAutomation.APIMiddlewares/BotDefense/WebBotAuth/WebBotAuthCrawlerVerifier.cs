// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.APIMiddleware.Utility;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// Adds Web Bot Auth to BotDefense's claimed-crawler branch without dropping reverse DNS. A request that carries
    /// Signature-Input and claims a crawler with mapped <see cref="GoodCrawler.SignatureAgentOrigins"/> is proved by
    /// its signature; every other request (no signature, or a crawler such as Googlebot or Bingbot that has no
    /// mapped origin because it does not sign) is handed to the address verifier it wraps, normally
    /// <see cref="ReverseDnsCrawlerVerifier"/>, with the crawler's host suffixes. A verified signature identifies
    /// the agent origin named by Signature-Agent, not the User-Agent the request typed, so the signature path
    /// returns true only when the claimed crawler lists that origin. Without that mapping any operator could sign
    /// its own requests while claiming Googlebot.
    /// </summary>
    public sealed class WebBotAuthCrawlerVerifier : ICrawlerVerifier
    {
        private readonly IHttpContextAccessor _accessor;
        private readonly ICrawlerVerifier _addressVerifier;
        private readonly IOptions<BotDefenseOptions> _options;
        private readonly WebBotAuthVerifier _verifier;

        /// <summary>Creates the adapter.</summary>
        /// <param name="verifier">The Web Bot Auth verifier.</param>
        /// <param name="accessor">Supplies the current request.</param>
        /// <param name="options">Supplies the good crawlers and the origins each may use.</param>
        /// <param name="addressVerifier">The verifier for requests the signature path does not cover, normally reverse DNS.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public WebBotAuthCrawlerVerifier(WebBotAuthVerifier verifier, IHttpContextAccessor accessor, IOptions<BotDefenseOptions> options, ICrawlerVerifier addressVerifier)
        {
            if (verifier == null)
            {
                throw new ArgumentNullException(nameof(verifier));
            }
            if (accessor == null)
            {
                throw new ArgumentNullException(nameof(accessor));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (addressVerifier == null)
            {
                throw new ArgumentNullException(nameof(addressVerifier));
            }
            _verifier = verifier;
            _accessor = accessor;
            _options = options;
            _addressVerifier = addressVerifier;
        }

        /// <summary>
        /// Proves the claimed crawler. When the current request carries Signature-Input and its User-Agent claims a
        /// crawler with mapped Signature-Agent origins, the signature must verify for one of those origins. Otherwise
        /// the address verifier decides from the address and host suffixes. A signature failure never throws.
        /// </summary>
        /// <param name="address">The client address, used by the address verifier.</param>
        /// <param name="hostSuffixes">The claimed crawler's host suffixes, used by the address verifier.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>True when the signature or the address proves the claimed crawler.</returns>
        public async Task<bool> VerifyAsync(IPAddress address, IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken)
        {
            HttpContext? context = _accessor.HttpContext;
            if (context == null)
            {
                return await _addressVerifier.VerifyAsync(address, hostSuffixes, cancellationToken).ConfigureAwait(false);
            }
            GoodCrawler? claimed = FindClaimedCrawler(context.Request.Headers["User-Agent"].ToString());
            bool signed = !string.IsNullOrWhiteSpace(context.Request.Headers["Signature-Input"].ToString());
            if (claimed == null || !signed || claimed.SignatureAgentOrigins == null || claimed.SignatureAgentOrigins.Count == 0)
            {
                return await _addressVerifier.VerifyAsync(address, hostSuffixes, cancellationToken).ConfigureAwait(false);
            }

            WebBotAuthResult result;
            try
            {
                result = await _verifier.VerifyAsync(WebBotAuthRequest.FromHttpRequest(context.Request), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("Web Bot Auth verification failed for a request claiming " + claimed.Name + " from " + AddressLog.ForLog(address.ToString()) + ". " + AddressLog.DescribeFailure(ex)));
                return false;
            }
            if (!result.verified)
            {
                return false;
            }
            return OriginIsMapped(result.Agent, claimed.SignatureAgentOrigins);
        }

        private GoodCrawler? FindClaimedCrawler(string userAgent)
        {
            if (string.IsNullOrEmpty(userAgent))
            {
                return null;
            }
            IReadOnlyList<GoodCrawler> crawlers = _options.Value.UserAgent.ResolveGoodCrawlers();
            for (int i = 0; i < crawlers.Count; i++)
            {
                GoodCrawler crawler = crawlers[i];
                if (string.IsNullOrEmpty(crawler.UserAgentFragment))
                {
                    continue;
                }
                if (userAgent.IndexOf(crawler.UserAgentFragment, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return crawler;
                }
            }
            return null;
        }

        private static string? NormalizeOrigin(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }
            Uri? parsed;
            if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out parsed))
            {
                return null;
            }
            if (!string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal) && !string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal))
            {
                return null;
            }
            return parsed.GetLeftPart(UriPartial.Authority).ToLowerInvariant();
        }

        private static bool OriginIsMapped(string? agent, IReadOnlyList<string> origins)
        {
            string? agentOrigin = NormalizeOrigin(agent);
            if (agentOrigin == null)
            {
                return false;
            }
            for (int i = 0; i < origins.Count; i++)
            {
                string? allowed = NormalizeOrigin(origins[i]);
                if (allowed != null && string.Equals(agentOrigin, allowed, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
