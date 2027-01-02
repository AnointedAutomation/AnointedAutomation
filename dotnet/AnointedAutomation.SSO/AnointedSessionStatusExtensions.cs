// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO
{
    /// <summary>Registers <see cref="IAnointedSessionStatus"/>.</summary>
    public static class AnointedSessionStatusExtensions
    {
        /// <summary>
        /// Registers <see cref="IAnointedSessionStatus"/> as a typed HttpClient. The options are validated
        /// immediately, so a missing ApiKey or AppName throws while the app is starting.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configure">Sets ApiKey, AppName and any optional settings.</param>
        /// <returns>The HttpClient builder, for adding handlers or a proxy.</returns>
        public static IHttpClientBuilder AddAnointedSessionStatus(this IServiceCollection services, Action<AnointedSessionStatusOptions> configure)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }
            if (configure == null)
            {
                throw new ArgumentNullException(nameof(configure));
            }
            AnointedSessionStatusOptions options = new AnointedSessionStatusOptions();
            configure(options);
            options.Validate();

            services.AddSingleton(options);
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<AnointedSessionStatusCache>();
            return services.AddHttpClient<IAnointedSessionStatus, AnointedSessionStatusClient>(client =>
            {
                client.BaseAddress = options.BaseAddress;
                client.Timeout = options.Timeout + options.Timeout;
            });
        }
    }
}
