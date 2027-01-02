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

    /// <summary>
    /// OWIN middleware that answers POSTs to one path with <see cref="AnointedBackchannelLogoutHandler"/>; any
    /// other method on that path gets 405, and every other path passes through.
    /// </summary>
    public class AnointedBackchannelLogoutMiddleware : OwinMiddleware
    {
        private readonly PathString _path;
        private readonly AnointedBackchannelLogoutHandler _handler;
        private readonly Func<AnointedLogout, IOwinContext, Task> _onLogout;

        /// <summary>Creates the middleware.</summary>
        /// <param name="next">The next middleware.</param>
        /// <param name="path">The exact path, for example <c>/auth/anointed/backchannel-logout</c>.</param>
        /// <param name="handler">The logout handler.</param>
        /// <param name="onLogout">Your handler.</param>
        public AnointedBackchannelLogoutMiddleware(OwinMiddleware next, PathString path, AnointedBackchannelLogoutHandler handler, Func<AnointedLogout, IOwinContext, Task> onLogout) : base(next)
        {
            if (!path.HasValue)
            {
                throw new ArgumentException("A path is required.", nameof(path));
            }
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }
            if (onLogout == null)
            {
                throw new ArgumentNullException(nameof(onLogout));
            }
            _path = path;
            _handler = handler;
            _onLogout = onLogout;
        }

        /// <summary>Handles the logout path or passes the request on.</summary>
        /// <param name="context">The OWIN context.</param>
        /// <returns>A task that completes when the request is handled.</returns>
        public override Task Invoke(IOwinContext context)
        {
            if (!context.Request.Path.Equals(_path))
            {
                return Next.Invoke(context);
            }
            if (!string.Equals(context.Request.Method, "POST", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = 405;
                context.Response.Headers.Set("Allow", "POST");
                return Task.CompletedTask;
            }
            return _handler.HandleAsync(context, _onLogout);
        }
    }
}
