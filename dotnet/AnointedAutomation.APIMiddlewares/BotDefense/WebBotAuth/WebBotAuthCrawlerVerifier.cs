// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.APIMiddleware.Utility;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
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
            catch (HttpRequestException ex)
            {
                return FailClosed(ex, claimed, address);
            }
            catch (JsonException ex)
            {
                return FailClosed(ex, claimed, address);
            }
            catch (FormatException ex)
            {
                return FailClosed(ex, claimed, address);
            }
            catch (IOException ex)
            {
                return FailClosed(ex, claimed, address);
            }
            catch (ArgumentException ex)
            {
                return FailClosed(ex, claimed, address);
            }
            catch (InvalidOperationException ex)
            {
                return FailClosed(ex, claimed, address);
            }
            catch (CryptographicException ex)
            {
                return FailClosed(ex, claimed, address);
            }
            catch (TaskCanceledException ex)
            {
                return FailClosed(ex, claimed, address);
            }
            if (!result.verified)
            {
                return false;
            }
            return OriginIsMapped(result.Agent, claimed.SignatureAgentOrigins);
        }

        private static bool FailClosed(Exception ex, GoodCrawler claimed, IPAddress address)
        {
            IPBlacklistMiddleware.AddLog(LogMessage.Warning("Web Bot Auth verification failed for a request claiming " + claimed.Name + " from " + AddressLog.ForLog(address.ToString()) + ". " + AddressLog.DescribeFailure(ex)));
            return false;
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

    /// <summary>
    /// DI registration for Web Bot Auth. Nothing is registered by BotDefense unless the host opts in, so an existing
    /// deployment's reverse-DNS behavior does not change.
    /// </summary>
    public static class WebBotAuthServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the verifier, the key directory client, a nonce guard and the options. The key directory client
        /// builds its own guarded <see cref="HttpClient"/> (<see cref="HttpWebBotAuthKeyDirectoryClient.CreateHttpClient"/>),
        /// so the host's own <see cref="HttpClient"/> registration, if any, is neither replaced nor used, and the
        /// private-address guard always applies to key directory fetches.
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
            // Enumerable so a host's own verifier (for example Ed25519) runs beside the base class library one,
            // instead of replacing it and losing ECDSA/RSA support.
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IWebBotAuthSignatureVerifier, BclWebBotAuthSignatureVerifier>());
            services.TryAddSingleton<IWebBotAuthKeyDirectoryClient>(provider =>
            {
                WebBotAuthOptions options = provider.GetRequiredService<IOptions<WebBotAuthOptions>>().Value;
                options.Validate();
                return new HttpWebBotAuthKeyDirectoryClient(HttpWebBotAuthKeyDirectoryClient.CreateHttpClient(options), options);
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
        /// Wraps the registered <see cref="ICrawlerVerifier"/> in <see cref="WebBotAuthCrawlerVerifier"/>: signed
        /// requests from crawlers with mapped <see cref="GoodCrawler.SignatureAgentOrigins"/> are proved by
        /// signature, and every other request still goes to the verifier registered before (reverse DNS when none
        /// was). Call it after <see cref="AddWebBotAuth"/> and after any other crawler registration.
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
            ServiceDescriptor? existing = null;
            for (int i = services.Count - 1; i >= 0; i--)
            {
                if (services[i].ServiceType == typeof(ICrawlerVerifier) && !services[i].IsKeyedService)
                {
                    existing = services[i];
                    break;
                }
            }
            Func<IServiceProvider, ICrawlerVerifier> addressVerifier = AddressVerifierFactory(existing);
            services.Replace(ServiceDescriptor.Singleton<ICrawlerVerifier>(provider => new WebBotAuthCrawlerVerifier(
                provider.GetRequiredService<WebBotAuthVerifier>(),
                provider.GetRequiredService<IHttpContextAccessor>(),
                provider.GetRequiredService<IOptions<BotDefenseOptions>>(),
                addressVerifier(provider))));
            return services;
        }

        private static Func<IServiceProvider, ICrawlerVerifier> AddressVerifierFactory(ServiceDescriptor? existing)
        {
            if (existing == null)
            {
                return provider => new ReverseDnsCrawlerVerifier();
            }
            object? instance = existing.ImplementationInstance;
            if (instance != null)
            {
                ICrawlerVerifier verifier = (ICrawlerVerifier)instance;
                return provider => verifier;
            }
            Func<IServiceProvider, object>? factory = existing.ImplementationFactory;
            if (factory != null)
            {
                return provider => (ICrawlerVerifier)factory(provider);
            }
            Type? type = existing.ImplementationType;
            if (type == null)
            {
                throw new InvalidOperationException("The registered ICrawlerVerifier has no instance, factory or type to wrap.");
            }
            if (type == typeof(ReverseDnsCrawlerVerifier))
            {
                return provider => new ReverseDnsCrawlerVerifier();
            }
            return provider => (ICrawlerVerifier)ActivatorUtilities.CreateInstance(provider, type);
        }
    }
}
