// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Globalization;
using System.Resources;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>Loads the shipped IP data sources without applying culture-specific overrides.</summary>
    internal static class ProviderEndpoints
    {
        private static readonly ResourceManager Urls = new ResourceManager(
            "AnointedAutomation.APIMiddlewares.ProviderUrls", typeof(ProviderEndpoints).Assembly);

        internal static string Get(string provider)
        {
            return Urls.GetString(provider, CultureInfo.InvariantCulture)
                ?? throw new MissingManifestResourceException("Missing provider endpoint for " + provider);
        }
    }
}
