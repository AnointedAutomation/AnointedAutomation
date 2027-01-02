// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using AnointedAutomation.SSO;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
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

namespace AnointedAutomation.SSO.Tests
{

    public partial class AnointedSessionStatusCookieEventsTests
    {

        [Fact]
        public async Task Active_Keeps()
        {
            Tuple<CookieValidatePrincipalContext, StubStatus, RecordingAuthenticationService> run = await RunAsync(AnointedSessionCheck.Active("active"), new Claim("sub", "u1"));
            Assert.NotNull(run.Item1.Principal);
            Assert.Empty(run.Item3.SignedOut);
        }

        [Fact]
        public async Task Ended_RejectsAndSignsOut()
        {
            Tuple<CookieValidatePrincipalContext, StubStatus, RecordingAuthenticationService> run = await RunAsync(AnointedSessionCheck.Ended("account_banned"), new Claim("sub", "u1"));
            Assert.Null(run.Item1.Principal);
            Assert.Equal(new[] { "u1|True" }, run.Item2.Calls.ToArray());
            Assert.Equal(new[] { CookieAuthenticationDefaults.AuthenticationScheme }, run.Item3.SignedOut.ToArray());
        }

        [Fact]
        public async Task NoSub_NotChecked()
        {
            Tuple<CookieValidatePrincipalContext, StubStatus, RecordingAuthenticationService> run = await RunAsync(AnointedSessionCheck.Ended("account_gone"), new Claim("email", "a@b.c"));
            Assert.NotNull(run.Item1.Principal);
            Assert.Empty(run.Item2.Calls);
        }

        [Fact]
        public async Task Unknown_KeepsFailOpen()
        {
            Tuple<CookieValidatePrincipalContext, StubStatus, RecordingAuthenticationService> run = await RunAsync(AnointedSessionCheck.Unknown("timeout"), new Claim("sub", "u1"));
            Assert.NotNull(run.Item1.Principal);
            Assert.Empty(run.Item3.SignedOut);
        }

        /// <summary>Runs the hook against a principal with the given claims.</summary>
        /// <param name="answer">What the session status says.</param>
        /// <param name="claims">The cookie principal's claims.</param>
        /// <returns>The context, the stub and the auth service.</returns>
        private static async Task<Tuple<CookieValidatePrincipalContext, StubStatus, RecordingAuthenticationService>> RunAsync(AnointedSessionCheck answer, params Claim[] claims)
        {
            StubStatus status = new StubStatus(answer);
            RecordingAuthenticationService auth = new RecordingAuthenticationService();
            ServiceCollection services = new ServiceCollection();
            services.AddSingleton<IAnointedSessionStatus>(status);
            services.AddSingleton<IAuthenticationService>(auth);
            DefaultHttpContext http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
            ClaimsPrincipal principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "cookie"));
            AuthenticationScheme scheme = new AuthenticationScheme(CookieAuthenticationDefaults.AuthenticationScheme, null, typeof(CookieAuthenticationHandler));
            AuthenticationTicket ticket = new AuthenticationTicket(principal, CookieAuthenticationDefaults.AuthenticationScheme);
            CookieValidatePrincipalContext context = new CookieValidatePrincipalContext(http, scheme, new CookieAuthenticationOptions(), ticket);
            await AnointedSessionStatusCookieEvents.ValidatePrincipalAsync(context, true);
            return Tuple.Create(context, status, auth);
        }

        /// <summary>An authentication service that records sign-outs.</summary>
        private sealed class RecordingAuthenticationService : IAuthenticationService
        {
            /// <summary>Schemes signed out.</summary>
            public List<string?> SignedOut { get; } = new List<string?>();

            /// <summary>Not used.</summary>
            /// <param name="context">The context.</param>
            /// <param name="scheme">The scheme.</param>
            /// <returns>No result.</returns>
            public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            /// <summary>Not used.</summary>
            /// <param name="context">The context.</param>
            /// <param name="scheme">The scheme.</param>
            /// <param name="properties">The properties.</param>
            /// <returns>A completed task.</returns>
            public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            {
                return Task.CompletedTask;
            }

            /// <summary>Not used.</summary>
            /// <param name="context">The context.</param>
            /// <param name="scheme">The scheme.</param>
            /// <param name="properties">The properties.</param>
            /// <returns>A completed task.</returns>
            public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            {
                return Task.CompletedTask;
            }

            /// <summary>Not used.</summary>
            /// <param name="context">The context.</param>
            /// <param name="scheme">The scheme.</param>
            /// <param name="principal">The principal.</param>
            /// <param name="properties">The properties.</param>
            /// <returns>A completed task.</returns>
            public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
            {
                return Task.CompletedTask;
            }

            /// <summary>Records the sign-out.</summary>
            /// <param name="context">The context.</param>
            /// <param name="scheme">The scheme.</param>
            /// <param name="properties">The properties.</param>
            /// <returns>A completed task.</returns>
            public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
            {
                SignedOut.Add(scheme);
                return Task.CompletedTask;
            }
        }
    }
}

