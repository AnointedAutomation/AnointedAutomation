// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// Adapts <see cref="WebBotAuthVerifier"/> to <see cref="ICrawlerVerifier"/>, so BotDefense's claimed-crawler
    /// branch can prove an agent by its signature instead of reverse DNS. A verified signature identifies the
    /// agent origin named by Signature-Agent; it does not identify the User-Agent the request typed. The adapter
    /// therefore returns true only when the claimed crawler lists that origin in
    /// <see cref="GoodCrawler.SignatureAgentOrigins"/>, and returns false when the list is empty. Without that
    /// mapping any operator could sign its own requests while claiming Googlebot.
    /// </summary>
    public sealed class WebBotAuthCrawlerVerifier : ICrawlerVerifier
    {
        private readonly WebBotAuthVerifier _verifier;
        private readonly IHttpContextAccessor _accessor;
        private readonly IOptions<BotDefenseOptions> _options;

        /// <summary>Creates the adapter.</summary>
        /// <param name="verifier">The Web Bot Auth verifier.</param>
        /// <param name="accessor">Supplies the current request.</param>
        /// <param name="options">Supplies the good crawlers and the origins each may use.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public WebBotAuthCrawlerVerifier(WebBotAuthVerifier verifier, IHttpContextAccessor accessor, IOptions<BotDefenseOptions> options)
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
            _verifier = verifier;
            _accessor = accessor;
            _options = options;
        }

        /// <summary>
        /// Verifies the current request's Web Bot Auth signature and confirms that the verified agent origin is the
        /// one mapped to the crawler its User-Agent claims. Returns false when there is no current request, no
        /// claimed crawler, no mapped origin, or the signature does not verify; a failure never throws.
        /// </summary>
        /// <param name="address">Ignored; the signature, not the address, proves the agent.</param>
        /// <param name="hostSuffixes">Ignored; the origin allowlist replaces reverse DNS.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>True only when the signature verifies for an origin mapped to the claimed crawler.</returns>
        public async Task<bool> VerifyAsync(IPAddress address, IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken)
        {
            HttpContext? context = _accessor.HttpContext;
            if (context == null)
            {
                return false;
            }
            GoodCrawler? claimed = FindClaimedCrawler(context.Request.Headers["User-Agent"].ToString());
            if (claimed == null)
            {
                return false;
            }
            if (claimed.SignatureAgentOrigins == null || claimed.SignatureAgentOrigins.Count == 0)
            {
                return false;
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
            catch (Exception ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("Web Bot Auth verification failed for a request claiming " + claimed.Name + ".", ex));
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
            if (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp)
            {
                return null;
            }
            return parsed.GetLeftPart(UriPartial.Authority).ToLowerInvariant();
        }
    }

    /// <summary>
    /// DI registration for Web Bot Auth. Nothing is registered by BotDefense unless the host opts in, so an existing
    /// deployment's reverse-DNS behavior does not change.
    /// </summary>
    public static class WebBotAuthServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the verifier, the key directory client, a nonce guard and the options. Reuses an
        /// <see cref="HttpClient"/> the host already registered.
        /// </summary>
        /// <param name="services">The services.</param>
        /// <param name="configure">Sets the options.</param>
        /// <returns>The services.</returns>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public static IServiceCollection AddWebBotAuth(this IServiceCollection services, Action<WebBotAuthOptions> configure)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }
            if (configure == null)
            {
                throw new ArgumentNullException(nameof(configure));
            }
            services.Configure(configure);
            services.AddHttpContextAccessor();
            services.TryAddSingleton(provider =>
            {
                WebBotAuthOptions options = provider.GetRequiredService<IOptions<WebBotAuthOptions>>().Value;
                options.Validate();
                return HttpWebBotAuthKeyDirectoryClient.CreateHttpClient(options);
            });
            // Enumerable so a host's own verifier (for example Ed25519) runs beside the base class library one,
            // instead of replacing it and losing ECDSA/RSA support.
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IWebBotAuthSignatureVerifier, BclWebBotAuthSignatureVerifier>());
            services.TryAddSingleton<IWebBotAuthKeyDirectoryClient>(provider =>
            {
                WebBotAuthOptions options = provider.GetRequiredService<IOptions<WebBotAuthOptions>>().Value;
                options.Validate();
                return new HttpWebBotAuthKeyDirectoryClient(provider.GetRequiredService<HttpClient>(), options);
            });
            services.TryAddSingleton(provider =>
            {
                WebBotAuthOptions options = provider.GetRequiredService<IOptions<WebBotAuthOptions>>().Value;
                return new WebBotAuthNonceGuard(options.ReplayCapacity);
            });
            services.TryAddSingleton(provider => new WebBotAuthVerifier(
                provider.GetRequiredService<IWebBotAuthKeyDirectoryClient>(),
                provider.GetServices<IWebBotAuthSignatureVerifier>(),
                provider.GetRequiredService<IOptions<WebBotAuthOptions>>().Value,
                provider.GetRequiredService<WebBotAuthNonceGuard>(),
                null));
            return services;
        }

        /// <summary>
        /// Replaces the registered <see cref="ICrawlerVerifier"/> with <see cref="WebBotAuthCrawlerVerifier"/>. Call
        /// it after <see cref="AddWebBotAuth"/> and after any other crawler registration, so it wins. Map every
        /// crawler that may use Web Bot Auth to its allowed Signature-Agent origins with
        /// <see cref="GoodCrawler.SignatureAgentOrigins"/>; a crawler without a mapping is never verified this way.
        /// </summary>
        /// <param name="services">The services.</param>
        /// <returns>The services.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="services"/> is null.</exception>
        public static IServiceCollection AddWebBotAuthCrawlerVerifier(this IServiceCollection services)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }
            services.AddHttpContextAccessor();
            services.Replace(ServiceDescriptor.Singleton<ICrawlerVerifier, WebBotAuthCrawlerVerifier>());
            return services;
        }
    }
}
