// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware.Security
{
    internal static class HttpTextFetcher
    {
        internal static async Task<string> FetchAsync(HttpClient client, string url, CancellationToken cancellationToken)
        {
            using (HttpResponseMessage response = await client.GetAsync(url, cancellationToken).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
