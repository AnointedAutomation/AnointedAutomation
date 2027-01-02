// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Notifications;
using Microsoft.Owin.Security.OpenIdConnect;
using Owin;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO.Owin
{

    /// <summary>
    /// A sign-in this package refused (for example an unverified email). Handle it in the
    /// <c>AuthenticationFailed</c> notification and show the user a generic message.
    /// </summary>
    public class AnointedSignInRejectedException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">Why the sign-in was refused (for your logs).</param>
        public AnointedSignInRejectedException(string message) : base(message)
        {
        }
    }
}
