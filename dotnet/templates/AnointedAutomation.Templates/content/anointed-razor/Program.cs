// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.SSO;
using AnointedAutomation.SSO.UI;
using AnointedRazorApp.Setup;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Set these with user-secrets in development (see README.md) and your secret store in production.
string clientId = ConfigurationReader.Required(builder.Configuration, "Anointed:ClientId");
string clientSecret = ConfigurationReader.Required(builder.Configuration, "Anointed:ClientSecret");

AuthenticationSetup.Configure(builder, clientId, clientSecret);

WebApplication app = builder.Build();

ApplicationPipeline.Configure(app);

await app.RunAsync();

namespace AnointedRazorApp.Setup
{
    /// <summary>Reads required settings and fails at startup when one is missing.</summary>
    internal static class ConfigurationReader
    {
        /// <summary>Gets a required configuration value.</summary>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="key">The setting name.</param>
        /// <returns>The setting value.</returns>
        internal static string Required(IConfiguration configuration, string key)
        {
            string? value = configuration[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException(key + " is not set. Run: dotnet user-secrets set \"" + key + "\" \"<value>\"");
            }
            return value;
        }
    }

    /// <summary>Sets up sign-in with Anointed Automation.</summary>
    internal static class AuthenticationSetup
    {
        /// <summary>Registers cookie authentication with the Anointed Automation sign-in as the challenge scheme.</summary>
        /// <param name="builder">The application builder.</param>
        /// <param name="clientId">The OAuth client id.</param>
        /// <param name="clientSecret">The OAuth client secret.</param>
        internal static void Configure(WebApplicationBuilder builder, string clientId, string clientSecret)
        {
            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = AnointedAutomationDefaults.AuthenticationScheme;
                })
                .AddCookie(options =>
                {
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
                    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
                })
                .AddAnointedAutomation(options =>
                {
                    options.ClientId = clientId;
                    options.ClientSecret = clientSecret;
                    options.CallbackPath = "/auth/anointed/callback"; // register https://<your host>/auth/anointed/callback in the partner portal
                });
            builder.Services.AddAuthorization();
            builder.Services.AddRazorPages();
        }
    }

    /// <summary>Sets up the request pipeline.</summary>
    internal static class ApplicationPipeline
    {
        /// <summary>Adds error handling, security middleware and the application endpoints.</summary>
        /// <param name="app">The web application.</param>
        internal static void Configure(WebApplication app)
        {
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }
            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseAntiforgery();

            app.MapRazorPages();
            app.MapAnointedAutomationAuth("/auth/anointed");
        }
    }
}
