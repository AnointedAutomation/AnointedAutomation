// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using Microsoft.Owin;
using Owin;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO.Owin
{

    /// <summary>Maps the back-channel logout endpoint.</summary>
    public static class AnointedBackchannelLogoutExtensions
    {
        /// <summary>
        /// Answers POSTs at <paramref name="path"/> with the provider's back-channel Logout Token. Register its full
        /// https URL with Anointed Automation as your back-channel logout URI. The endpoint allows anonymous callers
        /// (the token is the proof) and runs before MVC, so no antiforgery token is involved. Call
        /// <see cref="AnointedAutomationAppBuilderExtensions.UseAnointedAutomation"/> first.
        /// </summary>
        /// <param name="app">The OWIN app builder.</param>
        /// <param name="path">The path, for example <c>/auth/anointed/backchannel-logout</c>.</param>
        /// <param name="onLogout">End every session for the logout's sub (or sid) and drop its refresh tokens.</param>
        /// <returns>The same app builder.</returns>
        public static IAppBuilder MapAnointedBackchannelLogout(this IAppBuilder app, string path, Func<AnointedLogout, IOwinContext, Task> onLogout)
        {
            if (app == null)
            {
                throw new ArgumentNullException(nameof(app));
            }
            if (string.IsNullOrWhiteSpace(path) || !path.StartsWith("/", StringComparison.Ordinal))
            {
                throw new ArgumentException("A path starting with / is required.", nameof(path));
            }
            if (onLogout == null)
            {
                throw new ArgumentNullException(nameof(onLogout));
            }
            object handler;
            if (!app.Properties.TryGetValue(AnointedAutomationAppBuilderExtensions.BackchannelLogoutHandlerKey, out handler) || !(handler is AnointedBackchannelLogoutHandler))
            {
                throw new InvalidOperationException("MapAnointedBackchannelLogout needs app.UseAnointedAutomation(...) to be called first.");
            }
            return app.Use(typeof(AnointedBackchannelLogoutMiddleware), new PathString(path), (AnointedBackchannelLogoutHandler)handler, onLogout);
        }
    }
}
