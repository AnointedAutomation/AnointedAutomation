// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Shopify source adapter (stub).</summary>
    public sealed class ShopifySourceAdapter : ISourceAdapter
    {
        /// <summary>Creates adapter.</summary>
        /// <param name="context">Store context.</param>
        public ShopifySourceAdapter(IShopifyStoreContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
        }

        /// <inheritdoc />
        public ProviderCapabilities Capabilities => new ProviderCapabilities(true, true, true, true, true);

        /// <inheritdoc />
        public string Name => "Shopify";

        /// <inheritdoc />
        public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken) => Task.FromResult(new DataSchema("shopify", Array.Empty<FieldSchema>()));

        /// <inheritdoc />
        public Task<string> GetFingerprintAsync(CancellationToken cancellationToken) => Task.FromResult("shopify");

        /// <inheritdoc />
        public async IAsyncEnumerable<SourceRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
            yield break;
        }
    }

    /// <summary>Shopify target adapter (stub).</summary>
    public sealed class ShopifyTargetAdapter : ITargetAdapter
    {
        /// <summary>Creates adapter.</summary>
        /// <param name="context">Store context.</param>
        public ShopifyTargetAdapter(IShopifyStoreContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
        }

        /// <inheritdoc />
        public ProviderCapabilities Capabilities => new ProviderCapabilities(true, true, true, true, true);

        /// <inheritdoc />
        public string Name => "Shopify";

        /// <inheritdoc />
        public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken) => Task.FromResult(new DataSchema("shopify", Array.Empty<FieldSchema>()));

        /// <inheritdoc />
        public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken) => Task.FromResult<JsonObject?>(null);

        /// <inheritdoc />
        public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken) => Task.FromResult(new WriteReceipt(WriteStatus.Applied, "applied"));
    }
}