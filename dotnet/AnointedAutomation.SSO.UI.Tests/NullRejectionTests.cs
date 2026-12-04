// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using AnointedAutomation.SSO.UI.TagHelpers;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO.UI.Tests
{
    /// <summary>
    /// Proves the arguments and states the nullable annotations rule out fail with a clear message instead of a
    /// null dereference later.
    /// </summary>
    public class NullRejectionTests
    {
        private sealed class NoTokenAntiforgery : IAntiforgery
        {
            public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext)
            {
                return new AntiforgeryTokenSet(null, "cookie", "__RequestVerificationToken", "RequestVerificationToken");
            }

            public AntiforgeryTokenSet GetTokens(HttpContext httpContext)
            {
                return GetAndStoreTokens(httpContext);
            }

            public Task<bool> IsRequestValidAsync(HttpContext httpContext)
            {
                return Task.FromResult(false);
            }

            public Task ValidateRequestAsync(HttpContext httpContext)
            {
                return Task.CompletedTask;
            }

            public void SetCookieTokenAndHeader(HttpContext httpContext)
            {
            }
        }

        private sealed class FixedOptionsMonitor : IOptionsMonitor<OpenIdConnectOptions>
        {
            private readonly OpenIdConnectOptions _options;

            public FixedOptionsMonitor(OpenIdConnectOptions options)
            {
                _options = options;
            }

            public OpenIdConnectOptions CurrentValue
            {
                get { return _options; }
            }

            public OpenIdConnectOptions Get(string? name)
            {
                return _options;
            }

            public IDisposable? OnChange(Action<OpenIdConnectOptions, string?> listener)
            {
                return null;
            }
        }

        [Fact]
        public void SignOutTagHelper_WithoutAnAntiforgeryRequestToken_FailsClearly()
        {
            ServiceProvider services = new ServiceCollection().AddSingleton<IAntiforgery>(new NoTokenAntiforgery()).BuildServiceProvider();
            AnointedSignOutTagHelper helper = new AnointedSignOutTagHelper
            {
                Action = "/so",
                ViewContext = new ViewContext { HttpContext = new DefaultHttpContext { RequestServices = services } },
            };
            TagHelperOutput output = new TagHelperOutput("anointed-sign-out", new TagHelperAttributeList(), (useCachedResult, encoder) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
            TagHelperContext context = new TagHelperContext(new TagHelperAttributeList(), new Dictionary<object, object>(), Guid.NewGuid().ToString("N"));
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => helper.Process(context, output));
            Assert.Contains("request token", ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ProviderEndSession_WithoutConfigurationOrManager_FailsClearly()
        {
            ServiceCollection collection = new ServiceCollection();
            collection.AddLogging();
            collection.AddAuthentication().AddOpenIdConnect(AnointedAutomationDefaults.AuthenticationScheme, o => { });
            collection.AddSingleton<IOptionsMonitor<OpenIdConnectOptions>>(new FixedOptionsMonitor(new OpenIdConnectOptions()));
            ServiceProvider services = collection.BuildServiceProvider();
            DefaultHttpContext http = new DefaultHttpContext { RequestServices = services };
            InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(() => AnointedAuthEndpoints.ProviderEndSessionAvailableAsync(http, new AnointedAuthEndpointOptions()));
            Assert.Contains("ConfigurationManager", ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void UserInfo_FromPrincipal_RejectsANullPrincipal()
        {
            Assert.Throws<ArgumentNullException>(() => AnointedUserInfo.FromPrincipal(NullArgument.Of<ClaimsPrincipal>()));
        }
    }
}
