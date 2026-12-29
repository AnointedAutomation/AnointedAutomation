// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Supplies Shopify store connection details without storing a token.</summary>
    public interface IShopifyStoreContext
    {
        /// <summary>Gets the shop domain.</summary>
        string ShopDomain { get; }

        /// <summary>Gets the API version.</summary>
        string ApiVersion { get; }

        /// <summary>Gets an access token.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Token.</returns>
        Task<string> GetAccessTokenAsync(CancellationToken cancellationToken);
    }
}
