// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using AnointedAutomation.SSO.Owin;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;


namespace AnointedAutomation.SSO.Owin.Tests
{
    public partial class AnointedSessionStatusCookieEventsTests
    {
        [Fact]
        public async Task Active_Keeps()
        {
            Tuple<CookieValidateIdentityContext, StubStatus> run = await RunAsync(AnointedSessionCheck.Active("active"), new Claim("sub", "u1"));
            Assert.NotNull(run.Item1.Identity);
            Assert.Empty(Revoked(run.Item1));
        }

        [Fact]
        public async Task Ended_RejectsAndSignsOut()
        {
            Tuple<CookieValidateIdentityContext, StubStatus> run = await RunAsync(AnointedSessionCheck.Ended("account_banned"), new Claim("sub", "u1"));
            Assert.Null(run.Item1.Identity);
            Assert.Equal(new[] { "u1|True" }, run.Item2.Calls.ToArray());
            Assert.Equal(new[] { CookieAuthenticationDefaults.AuthenticationType }, Revoked(run.Item1));
        }

        [Fact]
        public async Task NoSub_NotChecked()
        {
            Tuple<CookieValidateIdentityContext, StubStatus> run = await RunAsync(AnointedSessionCheck.Ended("account_gone"), new Claim("email", "a@b.c"));
            Assert.NotNull(run.Item1.Identity);
            Assert.Empty(run.Item2.Calls);
        }

        [Fact]
        public async Task Unknown_KeepsFailOpen()
        {
            Tuple<CookieValidateIdentityContext, StubStatus> run = await RunAsync(AnointedSessionCheck.Unknown("timeout"), new Claim("sub", "u1"));
            Assert.NotNull(run.Item1.Identity);
            Assert.Empty(Revoked(run.Item1));
        }

        /// <summary>The authentication types revoked on the response, or none.</summary>
        /// <param name="context">The validation context.</param>
        /// <returns>The revoked types.</returns>
        private static string[] Revoked(CookieValidateIdentityContext context)
        {
            AuthenticationResponseRevoke revoke = context.OwinContext.Authentication.AuthenticationResponseRevoke;
            return revoke == null ? new string[0] : revoke.AuthenticationTypes;
        }

        /// <summary>Runs the hook against an identity with the given claims.</summary>
        /// <param name="answer">What the session status says.</param>
        /// <param name="claims">The cookie identity's claims.</param>
        /// <returns>The context and the stub.</returns>
        private static async Task<Tuple<CookieValidateIdentityContext, StubStatus>> RunAsync(AnointedSessionCheck answer, params Claim[] claims)
        {
            StubStatus status = new StubStatus(answer);
            OwinContext owin = new OwinContext();
            ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationType);
            AuthenticationTicket ticket = new AuthenticationTicket(identity, new AuthenticationProperties());
            CookieValidateIdentityContext context = new CookieValidateIdentityContext(owin, ticket, new CookieAuthenticationOptions());
            await AnointedSessionStatusCookieEvents.ValidateIdentityAsync(context, status, true);
            return Tuple.Create(context, status);
        }
    }
}
