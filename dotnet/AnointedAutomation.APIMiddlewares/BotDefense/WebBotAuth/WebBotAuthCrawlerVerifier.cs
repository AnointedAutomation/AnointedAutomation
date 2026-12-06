// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// Adapts <see cref="WebBotAuthVerifier"/> to <see cref="ICrawlerVerifier"/>, so BotDefense's claimed-crawler
    /// branch can prove an agent by its signature instead of reverse DNS. The interface only receives an address and
    /// host suffixes; the request itself is read from the current <see cref="HttpContext"/>, which is where the
    /// signature headers live. The address and host suffixes are therefore ignored: this verifier trusts
    /// cryptography, not DNS.
    /// </summary>
    public sealed class WebBotAuthCrawlerVerifier : ICrawlerVerifier
    {
        private readonly WebBotAuthVerifier _verifier;
        private readonly IHttpContextAccessor _accessor;

        /// <summary>Creates the adapter.</summary>
        /// <param name="verifier">The Web Bot Auth verifier.</param>
        /// <param name="accessor">Supplies the current request.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public WebBotAuthCrawlerVerifier(WebBotAuthVerifier verifier, IHttpContextAccessor accessor)
        {
            _verifier = verifier ?? throw new ArgumentNullException(nameof(verifier));
            _accessor = accessor ?? throw new ArgumentNullException(nameof(accessor));
        }

        /// <summary>
        /// Verifies the current request's Web Bot Auth signature. Returns false when there is no current request or
        /// the signature does not verify; a failure never throws.
        /// </summary>
        /// <param name="address">Ignored.</param>
        /// <param name="hostSuffixes">Ignored.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>True only when the signature verifies.</returns>
        public async Task<bool> VerifyAsync(IPAddress address, IReadOnlyList<string> hostSuffixes, CancellationToken cancellationToken)
        {
            HttpContext? context = _accessor.HttpContext;
            if (context == null)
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
            catch (Exception)
            {
                return false;
            }
            return result.verified;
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
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configure);
            services.Configure(configure);
            services.AddHttpContextAccessor();
            services.TryAddSingleton(provider => new HttpClient { Timeout = TimeSpan.FromSeconds(10) });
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
        /// it after <see cref="AddWebBotAuth"/> and after any other crawler registration, so it wins.
        /// </summary>
        /// <param name="services">The services.</param>
        /// <returns>The services.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="services"/> is null.</exception>
        public static IServiceCollection AddWebBotAuthCrawlerVerifier(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.AddHttpContextAccessor();
            services.Replace(ServiceDescriptor.Singleton<ICrawlerVerifier, WebBotAuthCrawlerVerifier>());
            return services;
        }
    }
}
