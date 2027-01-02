// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using System;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO
{

    /// <summary>Maps the back-channel logout endpoint.</summary>
    public static class AnointedBackchannelLogoutExtensions
    {
        /// <summary>
        /// Maps a POST endpoint at <paramref name="pattern"/> for the provider's back-channel Logout Token. Register
        /// its full https URL with Anointed Automation as your back-channel logout URI. The endpoint allows
        /// anonymous callers (the token is the proof). Needs <c>AddAnointedAutomation</c>.
        /// </summary>
        /// <param name="endpoints">The route builder.</param>
        /// <param name="pattern">The route, for example <c>/auth/anointed/backchannel-logout</c>.</param>
        /// <param name="onLogout">End every session for the logout's sub (or sid) and drop its refresh tokens.</param>
        /// <returns>The endpoint convention builder.</returns>
        public static IEndpointConventionBuilder MapAnointedBackchannelLogout(this IEndpointRouteBuilder endpoints, string pattern, Func<AnointedLogout, HttpContext, Task> onLogout)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }
            if (string.IsNullOrWhiteSpace(pattern))
            {
                throw new ArgumentException("A route pattern is required.", nameof(pattern));
            }
            if (onLogout == null)
            {
                throw new ArgumentNullException(nameof(onLogout));
            }
            AnointedBackchannelLogoutHandler? handler = endpoints.ServiceProvider.GetService<AnointedBackchannelLogoutHandler>();
            if (handler == null)
            {
                throw new InvalidOperationException("MapAnointedBackchannelLogout needs AddAnointedAutomation to be called on the authentication builder first.");
            }
            RequestDelegate requestDelegate = context => handler.HandleAsync(context, onLogout);
            return endpoints.MapPost(pattern, requestDelegate).AllowAnonymous().DisableAntiforgery();
        }
    }
}
