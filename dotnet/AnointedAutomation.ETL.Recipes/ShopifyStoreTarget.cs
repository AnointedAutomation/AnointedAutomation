// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>The Shopify write surface a store recipe needs. It never exposes a live order API.</summary>
    public interface IShopifyStoreTarget
    {
        /// <summary>Gets the stable identity of this target, used to bind checkpoint keys.</summary>
        string TargetId { get; }

        /// <summary>Finds a collection by its source id.</summary>
        Task<ShopifyCollection?> FindCollectionAsync(string sourceId, CancellationToken cancellationToken = default);

        /// <summary>Finds a customer by its source id.</summary>
        Task<ShopifyCustomer?> FindCustomerAsync(string sourceId, CancellationToken cancellationToken = default);

        /// <summary>Finds an imported order history record by its source order id.</summary>
        Task<ShopifyImportedOrder?> FindImportedOrderAsync(string sourceOrderId, CancellationToken cancellationToken = default);

        /// <summary>Finds a product by its source id.</summary>
        Task<ShopifyProduct?> FindProductAsync(string sourceId, CancellationToken cancellationToken = default);

        /// <summary>Finds a redirect by its old path.</summary>
        Task<ShopifyRedirect?> FindRedirectAsync(string oldPath, CancellationToken cancellationToken = default);

        /// <summary>Writes an explicitly marked imported order history record, never a live order.</summary>
        Task<ShopifyStoreWriteOutcome> ImportOrderHistoryAsync(ShopifyImportedOrder order, CancellationToken cancellationToken = default);

        /// <summary>Creates or updates a collection idempotently.</summary>
        Task<ShopifyStoreWriteOutcome> UpsertCollectionAsync(ShopifyCollection collection, CancellationToken cancellationToken = default);

        /// <summary>Creates or updates a customer idempotently.</summary>
        Task<ShopifyStoreWriteOutcome> UpsertCustomerAsync(ShopifyCustomer customer, CancellationToken cancellationToken = default);

        /// <summary>Creates or updates a product idempotently.</summary>
        Task<ShopifyStoreWriteOutcome> UpsertProductAsync(ShopifyProduct product, CancellationToken cancellationToken = default);

        /// <summary>Creates or updates a redirect idempotently.</summary>
        Task<ShopifyStoreWriteOutcome> UpsertRedirectAsync(ShopifyRedirect redirect, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// A deterministic in-memory Shopify target for tests and local recipes. It returns Created, Updated or
    /// Unchanged from each upsert and never offers a live order operation.
    /// </summary>
    public sealed class InMemoryShopifyStoreTarget : IShopifyStoreTarget
    {
        private static readonly JsonSerializerOptions EqualityOptions = new JsonSerializerOptions { WriteIndented = false };

        private readonly Dictionary<string, ShopifyCollection> collections = new Dictionary<string, ShopifyCollection>(StringComparer.Ordinal);
        private readonly Dictionary<string, ShopifyCustomer> customers = new Dictionary<string, ShopifyCustomer>(StringComparer.Ordinal);
        private readonly object gate = new object();
        private readonly Dictionary<string, ShopifyImportedOrder> importedOrders = new Dictionary<string, ShopifyImportedOrder>(StringComparer.Ordinal);
        private readonly Dictionary<string, ShopifyProduct> products = new Dictionary<string, ShopifyProduct>(StringComparer.Ordinal);
        private readonly Dictionary<string, ShopifyRedirect> redirects = new Dictionary<string, ShopifyRedirect>(StringComparer.Ordinal);
        private readonly string targetId;

        /// <summary>Creates an in-memory target with the default stable identity.</summary>
        public InMemoryShopifyStoreTarget()
            : this("in-memory")
        {
        }

        /// <summary>Creates an in-memory target with the given stable identity.</summary>
        /// <param name="targetId">The stable target identity used to bind checkpoint keys.</param>
        public InMemoryShopifyStoreTarget(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId))
            {
                throw new ArgumentException("A target id must not be blank.", nameof(targetId));
            }

            this.targetId = targetId;
        }

        /// <summary>Gets the sorted snapshot of the stored collections.</summary>
        public IReadOnlyList<ShopifyCollection> Collections
        {
            get
            {
                lock (gate)
                {
                    List<ShopifyCollection> copy = new List<ShopifyCollection>(collections.Values);
                    copy.Sort((first, second) => StringComparer.Ordinal.Compare(first.SourceId, second.SourceId));
                    return copy.AsReadOnly();
                }
            }
        }

        /// <summary>Gets a sorted snapshot of the stored customers.</summary>
        public IReadOnlyList<ShopifyCustomer> Customers
        {
            get
            {
                lock (gate)
                {
                    List<ShopifyCustomer> copy = new List<ShopifyCustomer>(customers.Values);
                    copy.Sort((first, second) => StringComparer.Ordinal.Compare(first.SourceId, second.SourceId));
                    return copy.AsReadOnly();
                }
            }
        }

        /// <summary>Gets a sorted snapshot of the stored imported order history records.</summary>
        public IReadOnlyList<ShopifyImportedOrder> ImportedOrders
        {
            get
            {
                lock (gate)
                {
                    List<ShopifyImportedOrder> copy = new List<ShopifyImportedOrder>(importedOrders.Values);
                    copy.Sort((first, second) => StringComparer.Ordinal.Compare(first.SourceOrderId, second.SourceOrderId));
                    return copy.AsReadOnly();
                }
            }
        }

        /// <summary>Gets a sorted snapshot of the stored products.</summary>
        public IReadOnlyList<ShopifyProduct> Products
        {
            get
            {
                lock (gate)
                {
                    List<ShopifyProduct> copy = new List<ShopifyProduct>(products.Values);
                    copy.Sort((first, second) => StringComparer.Ordinal.Compare(first.SourceId, second.SourceId));
                    return copy.AsReadOnly();
                }
            }
        }

        /// <summary>Gets a sorted snapshot of the stored redirects.</summary>
        public IReadOnlyList<ShopifyRedirect> Redirects
        {
            get
            {
                lock (gate)
                {
                    List<ShopifyRedirect> copy = new List<ShopifyRedirect>(redirects.Values);
                    copy.Sort((first, second) => StringComparer.Ordinal.Compare(first.OldPath, second.OldPath));
                    return copy.AsReadOnly();
                }
            }
        }

        /// <summary>Gets the stable identity of this target, used to bind checkpoint keys.</summary>
        public string TargetId => targetId;

        /// <summary>Finds a collection by its source id.</summary>
        public Task<ShopifyCollection?> FindCollectionAsync(string sourceId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyCollection? found;
                collections.TryGetValue(sourceId, out found);
                return Task.FromResult(found);
            }
        }

        /// <summary>Finds a customer by its source id.</summary>
        public Task<ShopifyCustomer?> FindCustomerAsync(string sourceId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyCustomer? found;
                customers.TryGetValue(sourceId, out found);
                return Task.FromResult(found);
            }
        }

        /// <summary>Finds an imported order history record by its source order id.</summary>
        public Task<ShopifyImportedOrder?> FindImportedOrderAsync(string sourceOrderId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyImportedOrder? found;
                importedOrders.TryGetValue(sourceOrderId, out found);
                return Task.FromResult(found);
            }
        }

        /// <summary>Finds a product by its source id.</summary>
        public Task<ShopifyProduct?> FindProductAsync(string sourceId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyProduct? found;
                products.TryGetValue(sourceId, out found);
                return Task.FromResult(found);
            }
        }

        /// <summary>Finds a redirect by its old path.</summary>
        public Task<ShopifyRedirect?> FindRedirectAsync(string oldPath, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyRedirect? found;
                redirects.TryGetValue(oldPath, out found);
                return Task.FromResult(found);
            }
        }

        /// <summary>Writes an explicitly marked imported order history record, never a live order.</summary>
        public Task<ShopifyStoreWriteOutcome> ImportOrderHistoryAsync(ShopifyImportedOrder order, CancellationToken cancellationToken = default)
        {
            if (order == null)
            {
                throw new ArgumentNullException(nameof(order));
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyStoreWriteOutcome outcome = Put(importedOrders, order.SourceOrderId, order);
                return Task.FromResult(outcome);
            }
        }

        /// <summary>Creates or updates a collection idempotently.</summary>
        public Task<ShopifyStoreWriteOutcome> UpsertCollectionAsync(ShopifyCollection collection, CancellationToken cancellationToken = default)
        {
            if (collection == null)
            {
                throw new ArgumentNullException(nameof(collection));
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyStoreWriteOutcome outcome = Put(collections, collection.SourceId, collection);
                return Task.FromResult(outcome);
            }
        }

        /// <summary>Creates or updates a customer idempotently.</summary>
        public Task<ShopifyStoreWriteOutcome> UpsertCustomerAsync(ShopifyCustomer customer, CancellationToken cancellationToken = default)
        {
            if (customer == null)
            {
                throw new ArgumentNullException(nameof(customer));
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyStoreWriteOutcome outcome = Put(customers, customer.SourceId, customer);
                return Task.FromResult(outcome);
            }
        }

        /// <summary>Creates or updates a product idempotently.</summary>
        public Task<ShopifyStoreWriteOutcome> UpsertProductAsync(ShopifyProduct product, CancellationToken cancellationToken = default)
        {
            if (product == null)
            {
                throw new ArgumentNullException(nameof(product));
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyStoreWriteOutcome outcome = Put(products, product.SourceId, product);
                return Task.FromResult(outcome);
            }
        }

        /// <summary>Creates or updates a redirect idempotently.</summary>
        public Task<ShopifyStoreWriteOutcome> UpsertRedirectAsync(ShopifyRedirect redirect, CancellationToken cancellationToken = default)
        {
            if (redirect == null)
            {
                throw new ArgumentNullException(nameof(redirect));
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ShopifyStoreWriteOutcome outcome = Put(redirects, redirect.OldPath, redirect);
                return Task.FromResult(outcome);
            }
        }

        private static ShopifyStoreWriteOutcome Put<T>(Dictionary<string, T> store, string key, T value)
            where T : class
        {
            T? existing;
            if (!store.TryGetValue(key, out existing))
            {
                store.Add(key, value);
                return ShopifyStoreWriteOutcome.Created;
            }

            string? existingJson = JsonSerializer.Serialize(existing, EqualityOptions);
            string? incomingJson = JsonSerializer.Serialize(value, EqualityOptions);
            if (string.Equals(existingJson, incomingJson, StringComparison.Ordinal))
            {
                return ShopifyStoreWriteOutcome.Unchanged;
            }

            store[key] = value;
            return ShopifyStoreWriteOutcome.Updated;
        }
    }
}
