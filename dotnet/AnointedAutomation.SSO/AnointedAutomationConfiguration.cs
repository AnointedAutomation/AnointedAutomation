// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using System;
using System.Net.Http;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin
#else
namespace AnointedAutomation.SSO
#endif
{
    /// <summary>
    /// Builds the discovery and JWKS cache the Logout Token validator reads signing keys from.
    /// </summary>
    public static class AnointedAutomationConfiguration
    {
        /// <summary>
        /// Builds the discovery and JWKS cache the Logout Token validator reads signing keys from.
        /// </summary>
        /// <param name="httpClient">The client used for discovery and JWKS requests.</param>
        /// <param name="issuer">The issuer whose discovery document is read.</param>
        /// <returns>A configuration manager over https discovery.</returns>
        public static IConfigurationManager<OpenIdConnectConfiguration> CreateConfigurationManager(HttpClient httpClient, string issuer)
        {
            if (httpClient == null)
            {
                throw new ArgumentNullException(nameof(httpClient));
            }
            if (string.IsNullOrWhiteSpace(issuer))
            {
                throw new ArgumentException("An issuer is required.", nameof(issuer));
            }
            string metadataAddress = issuer.TrimEnd('/') + "/.well-known/openid-configuration";
            HttpDocumentRetriever retriever = new HttpDocumentRetriever(httpClient) { RequireHttps = true };
            return new ConfigurationManager<OpenIdConnectConfiguration>(metadataAddress, new OpenIdConnectConfigurationRetriever(), retriever);
        }
    }
}