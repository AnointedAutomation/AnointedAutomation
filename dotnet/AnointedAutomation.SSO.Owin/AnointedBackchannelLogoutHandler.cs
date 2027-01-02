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
    /// Handles the provider's back-channel logout POST: 400 for an invalid token (your handler is not called),
    /// 200 for a valid one (and for a replayed jti, without calling your handler again), 500 when your handler
    /// throws or the provider's keys cannot be read, so the provider retries.
    /// </summary>
    public class AnointedBackchannelLogoutHandler
    {
        private const string FormContentType = "application/x-www-form-urlencoded";
        private readonly IAnointedLogoutReplayStore _replayStore;
        private readonly AnointedLogoutTokenValidator _validator;

        /// <summary>Creates the handler.</summary>
        /// <param name="validator">The Logout Token validator.</param>
        /// <param name="replayStore">Where processed jti values are remembered.</param>
        public AnointedBackchannelLogoutHandler(AnointedLogoutTokenValidator validator, IAnointedLogoutReplayStore replayStore)
        {
            if (validator == null)
            {
                throw new ArgumentNullException(nameof(validator));
            }
            if (replayStore == null)
            {
                throw new ArgumentNullException(nameof(replayStore));
            }
            _validator = validator;
            _replayStore = replayStore;
        }

        /// <summary>The validator, for callers that want to validate a token themselves.</summary>
        public AnointedLogoutTokenValidator Validator
        {
            get { return _validator; }
        }

        /// <summary>Processes one back-channel logout request.</summary>
        /// <param name="context">The OWIN context of the POST.</param>
        /// <param name="onLogout">Your handler: end every session for the logout's sub (or sid).</param>
        /// <returns>A task that completes when the response status is set.</returns>
        public async Task HandleAsync(IOwinContext context, Func<AnointedLogout, IOwinContext, Task> onLogout)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
            if (onLogout == null)
            {
                throw new ArgumentNullException(nameof(onLogout));
            }
            context.Response.Headers.Set("Cache-Control", "no-store");

            string contentType = context.Request.ContentType;
            if (contentType == null || !contentType.StartsWith(FormContentType, StringComparison.OrdinalIgnoreCase))
            {
                LogMessage.Info("Anointed back-channel logout rejected: the request is not a form post.");
                context.Response.StatusCode = 400;
                return;
            }
            IFormCollection form = await context.Request.ReadFormAsync().ConfigureAwait(false);
            IList<string> values = form.GetValues(AnointedAutomationDefaults.LogoutTokenFormField);
            if (values == null || values.Count != 1 || string.IsNullOrWhiteSpace(values[0]))
            {
                LogMessage.Info("Anointed back-channel logout rejected: logout_token is missing or repeated.");
                context.Response.StatusCode = 400;
                return;
            }

            AnointedLogoutValidationResult result;
            try
            {
                result = await _validator.ValidateAsync(values[0], context.Request.CallCancelled).ConfigureAwait(false);
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                LogMessage.Error("Anointed back-channel logout could not be validated (provider keys unavailable); answering 500 so it is retried.", ex);
                context.Response.StatusCode = 500;
                return;
            }
            AnointedLogout? logout = result.Logout;
            if (logout == null)
            {
                LogMessage.Warning("Anointed back-channel logout rejected: " + result.Error);
                context.Response.StatusCode = 400;
                return;
            }
            DateTimeOffset rememberUntil = logout.ExpiresAt + _validator.Options.ClockSkew;
            bool isNew = await _replayStore.TryAddAsync(logout.Jti, rememberUntil, context.Request.CallCancelled).ConfigureAwait(false);
            if (!isNew)
            {
                LogMessage.Info("Anointed back-channel logout " + logout.Jti + " was already processed.");
                context.Response.StatusCode = 200;
                return;
            }

            try
            {
                await onLogout(logout, context).ConfigureAwait(false);
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                LogMessage.Error("Anointed back-channel logout " + logout.Jti + " handler failed; answering 500 so it is retried.", ex);
                await _replayStore.RemoveAsync(logout.Jti, context.Request.CallCancelled).ConfigureAwait(false);
                context.Response.StatusCode = 500;
                return;
            }
            context.Response.StatusCode = 200;
        }
    }
}
