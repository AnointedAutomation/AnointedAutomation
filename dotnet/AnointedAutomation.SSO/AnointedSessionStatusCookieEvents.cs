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

    /// <summary>
    /// A cookie authentication hook that ends a local session only when Anointed Automation says it has ended.
    /// </summary>
    public static class AnointedSessionStatusCookieEvents
    {
        /// <summary>
        /// For <see cref="CookieAuthenticationEvents.OnValidatePrincipal"/>: checks the cookie principal's
        /// <c>sub</c> and rejects the principal (and signs the cookie out) only when the outcome is Ended.
        /// A principal without <c>sub</c> is left alone; Unknown keeps the session (fail open). Needs
        /// <c>AddAnointedSessionStatus</c>.
        /// </summary>
        /// <param name="context">The cookie validation context.</param>
        /// <param name="grant">True when the session came from Sign in with Anointed Automation.</param>
        /// <returns>A task that completes when the check is done.</returns>
        public static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context, bool grant)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            if (context.Principal == null)
            {
                return;
            }
            Claim? sub = context.Principal.FindFirst(AnointedClaims.Subject);
            if (sub == null || string.IsNullOrEmpty(sub.Value))
            {
                return;
            }
            IAnointedSessionStatus status = context.HttpContext.RequestServices.GetRequiredService<IAnointedSessionStatus>();
            AnointedSessionCheck check = await status.CheckAsync(sub.Value, grant, context.HttpContext.RequestAborted).ConfigureAwait(false);
            if (!check.ShouldEndSession)
            {
                return;
            }
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(context.Scheme.Name).ConfigureAwait(false);
        }
    }
}
