// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AnointedAutomation.Matching;
using AnointedAutomation.Reconciliation;

namespace AnointedAutomation.ETL.Recipes
{
    internal sealed class ShopifyStorePlan
    {
        /// <summary>A parameter-object overload that groups every constructor argument.</summary>
        public ShopifyStorePlan(
            (ShopifyStoreLoadedInputs Inputs,
            IReadOnlyList<ShopifyProduct> Products,
            IReadOnlyList<ShopifyCollection> Collections,
            IReadOnlyList<ShopifyCustomer> Customers,
            IReadOnlyList<ShopifyImportedOrder> Orders,
            IReadOnlyList<ShopifyRedirect> Redirects,
            IReadOnlyList<ShopifyStoreRejection> Rejections,
            IReadOnlyList<ShopifyStoreDuplicateCandidate> DuplicateCandidates,
            ReconciliationResult Reconciliation,
            int ProductRows,
            int CustomerRows,
            int OrderRows,
            int OrderItemRows,
            int CollectionRows,
            int AcceptedOrderItemRows,
            IReadOnlyList<ShopifyStoreSkippedBucket> SkippedDuplicateBuckets) parameters)
            : this(
                parameters.Inputs,
                parameters.Products,
                parameters.Collections,
                parameters.Customers,
                parameters.Orders,
                parameters.Redirects,
                parameters.Rejections,
                parameters.DuplicateCandidates,
                parameters.Reconciliation,
                parameters.ProductRows,
                parameters.CustomerRows,
                parameters.OrderRows,
                parameters.OrderItemRows,
                parameters.CollectionRows,
                parameters.AcceptedOrderItemRows,
                parameters.SkippedDuplicateBuckets)
        {
        }

        public ShopifyStorePlan(
            ShopifyStoreLoadedInputs inputs,
            IReadOnlyList<ShopifyProduct> products,
            IReadOnlyList<ShopifyCollection> collections,
            IReadOnlyList<ShopifyCustomer> customers,
            IReadOnlyList<ShopifyImportedOrder> orders,
            IReadOnlyList<ShopifyRedirect> redirects,
            IReadOnlyList<ShopifyStoreRejection> rejections,
            IReadOnlyList<ShopifyStoreDuplicateCandidate> duplicateCandidates,
            ReconciliationResult reconciliation,
            int productRows,
            int customerRows,
            int orderRows,
            int orderItemRows,
            int collectionRows,
            int acceptedOrderItemRows,
            IReadOnlyList<ShopifyStoreSkippedBucket> skippedDuplicateBuckets)
        {
            Inputs = inputs;
            Products = products;
            Collections = collections;
            Customers = customers;
            Orders = orders;
            Redirects = redirects;
            Rejections = rejections;
            DuplicateCandidates = duplicateCandidates;
            Reconciliation = reconciliation;
            ProductRows = productRows;
            CustomerRows = customerRows;
            OrderRows = orderRows;
            OrderItemRows = orderItemRows;
            CollectionRows = collectionRows;
            AcceptedOrderItemRows = acceptedOrderItemRows;
            SkippedDuplicateBuckets = skippedDuplicateBuckets;
        }

        public int AcceptedOrderItemRows { get; }

        public int CollectionRows { get; }

        public IReadOnlyList<ShopifyCollection> Collections { get; }

        public int CustomerRows { get; }

        public IReadOnlyList<ShopifyCustomer> Customers { get; }

        public IReadOnlyList<ShopifyStoreDuplicateCandidate> DuplicateCandidates { get; }

        public ShopifyStoreLoadedInputs Inputs { get; }

        public int OrderItemRows { get; }

        public int OrderRows { get; }

        public IReadOnlyList<ShopifyImportedOrder> Orders { get; }

        public int ProductRows { get; }

        public IReadOnlyList<ShopifyProduct> Products { get; }

        public ReconciliationResult Reconciliation { get; }

        public IReadOnlyList<ShopifyRedirect> Redirects { get; }

        public IReadOnlyList<ShopifyStoreRejection> Rejections { get; }

        public IReadOnlyList<ShopifyStoreSkippedBucket> SkippedDuplicateBuckets { get; }
    }

    internal static class ShopifyStorePlanBuilder
    {
        private const string CollectionEntity = "collection";
        private const string CustomerEntity = "customer";
        private const string CustomerIdField = "customerId";
        private const string InvalidPathSuffix = "' is invalid.";
        private const string NonNegativeDecimalSuffix = "' is not a non-negative decimal.";
        private const string OrderEntity = "order";
        private const string OrderIdField = "orderId";
        private const string OrderItemEntity = "orderItem";
        private const string ProductEntity = "product";
        private const string RepeatSuffix = "' repeats; the later row was rejected.";
        private const string RequiredFieldSuffix = " field was not mapped.";
        private const string TitleField = "title";
        private static readonly string[] CollectionInputFields = { "collectionId", TitleField, "oldPath" };
        private static readonly string[] CustomerInputFields = { CustomerIdField, "email" };
        private static readonly string[] CustomerValueFields = { CustomerIdField, "email" };
        private static readonly string[] OrderInputFields = { OrderIdField, "orderNumber", CustomerIdField, "currency", "orderDate", "total" };
        private static readonly string[] OrderItemInputFields = { OrderIdField, "sku", "quantity", "unitPrice" };
        private static readonly string[] ProductInputFields = { "productId", TitleField, "oldPath", "sku", "price", "inventoryQuantity" };

        public static ShopifyStorePlan Build(ShopifyStoreLoadedInputs inputs)
        {
            ShopifyStoreRecipeSpec recipe = inputs.Recipe;
            List<ShopifyStoreRejection> rejections = new List<ShopifyStoreRejection>();
            List<ShopifyProduct> products = BuildProducts(recipe, inputs.Files["products"], rejections);
            HashSet<string> productPaths = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < products.Count; index++)
            {
                productPaths.Add(products[index].OldPath);
            }

            List<ShopifyCollection> collections = BuildCollections(recipe, inputs.Files["collections"], productPaths, rejections);
            List<ShopifyCustomer> customers = BuildCustomers(recipe, inputs.Files["customers"], rejections);
            Dictionary<string, decimal> sourceTotals;
            List<ShopifyImportedOrder> orders = BuildOrders(recipe, inputs.Files["orders"], inputs.Files["orderItems"], customers, rejections, out int itemAcceptedRows, out sourceTotals);
            int productRows = inputs.Files["products"].Records.Count;
            int customerRows = inputs.Files["customers"].Records.Count;
            int orderRows = inputs.Files["orders"].Records.Count;
            int orderItemRows = inputs.Files["orderItems"].Records.Count;
            int collectionRows = inputs.Files["collections"].Records.Count;

            List<ShopifyRedirect> redirects = BuildRedirects(products, collections);
            List<ShopifyStoreSkippedBucket> skippedBuckets = new List<ShopifyStoreSkippedBucket>();
            List<ShopifyStoreDuplicateCandidate> candidates = BuildDuplicateCandidates(recipe, products, customers, skippedBuckets);
            ReconciliationResult reconciliation = BuildReconciliation(recipe, orders, sourceTotals);
            return new ShopifyStorePlan(
                inputs,
                products.AsReadOnly(),
                collections.AsReadOnly(),
                customers.AsReadOnly(),
                orders.AsReadOnly(),
                redirects.AsReadOnly(),
                rejections.AsReadOnly(),
                candidates.AsReadOnly(),
                reconciliation,
                productRows,
                customerRows,
                orderRows,
                orderItemRows,
                collectionRows,
                itemAcceptedRows,
                skippedBuckets.AsReadOnly());
        }

        private static void AddProductImage(ProductState state, string imageUrl, string? imageAlt)
        {
            if (state.ImageUrls.Add(imageUrl))
            {
                state.Images.Add(new ShopifyProductImage(imageUrl, imageAlt, state.Images.Count + 1));
            }
        }

        private static void AddRejection(List<ShopifyStoreRejection> rejections, string entity, int sourceRow, string? sourceId, string reason, string detail)
        {
            string id = string.Empty;
            if (sourceId != null)
            {
                id = sourceId;
            }

            rejections.Add(new ShopifyStoreRejection(entity, sourceRow, id, reason, detail));
        }

        private static string AllocateHandle(string baseHandle, HashSet<string> usedHandles)
        {
            string candidate = baseHandle;
            int suffix = 2;
            while (!usedHandles.Add(candidate))
            {
                candidate = baseHandle + "-" + suffix.ToString(CultureInfo.InvariantCulture);
                suffix++;
            }

            return candidate;
        }

        private static void AppendSlugCharacter(StringBuilder builder, char character, ref bool lastHyphen)
        {
            char lower = char.ToLowerInvariant(character);
            if (char.IsAsciiLetterOrDigit(lower))
            {
                builder.Append(lower);
                lastHyphen = false;
            }
            else if (!lastHyphen && builder.Length > 0)
            {
                builder.Append('-');
                lastHyphen = true;
            }
        }

        private static List<ShopifyCollection> BuildCollections(ShopifyStoreRecipeSpec recipe, ShopifyStoreCsv file, IReadOnlySet<string> productPaths, List<ShopifyStoreRejection> rejections)
        {
            ShopifyStoreRowMapper mapper = new ShopifyStoreRowMapper(file, recipe.ColumnMaps.Collections, ShopifyStoreRecipeSpec.RequiredCollectionFields);
            List<ShopifyCollection> collections = new List<ShopifyCollection>();
            HashSet<string> usedIds = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> usedPaths = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> usedHandles = new HashSet<string>(StringComparer.Ordinal);
            for (int rowIndex = 0; rowIndex < file.Records.Count; rowIndex++)
            {
                CsvRecord record = file.Records[rowIndex];
                ShopifyStoreMappedRow mapped = mapper.Map(record);
                string? collectionId = Field(mapped, "collectionId");
                string reason;
                string detail;
                ShopifyCollection? collection;
                if (!TryReadCollection((mapped, usedIds, usedPaths, productPaths, usedHandles), out collection, out reason, out detail))
                {
                    AddRejection(rejections, CollectionEntity, record.LogicalRow, collectionId, reason, detail);
                    continue;
                }

                collections.Add(collection!);
            }

            return collections;
        }

        private static Dictionary<string, List<ShopifyCustomer>> BuildCustomerBuckets(IReadOnlyList<ShopifyCustomer> customers)
        {
            Dictionary<string, List<ShopifyCustomer>> buckets = new Dictionary<string, List<ShopifyCustomer>>(StringComparer.Ordinal);
            for (int index = 0; index < customers.Count; index++)
            {
                ShopifyCustomer customer = customers[index];
                string blocker = CustomerBlocker(customer);
                if (blocker.Length == 0)
                {
                    continue;
                }

                List<ShopifyCustomer>? bucket;
                if (!buckets.TryGetValue(blocker, out bucket))
                {
                    bucket = new List<ShopifyCustomer>();
                    buckets.Add(blocker, bucket);
                }

                bucket.Add(customer);
            }

            return buckets;
        }

        private static List<ShopifyCustomer> BuildCustomers(ShopifyStoreRecipeSpec recipe, ShopifyStoreCsv file, List<ShopifyStoreRejection> rejections)
        {
            ShopifyStoreRowMapper mapper = new ShopifyStoreRowMapper(file, recipe.ColumnMaps.Customers, CustomerValueFields);
            List<ShopifyCustomer> customers = new List<ShopifyCustomer>();
            HashSet<string> usedIds = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> usedEmails = new HashSet<string>(StringComparer.Ordinal);
            for (int rowIndex = 0; rowIndex < file.Records.Count; rowIndex++)
            {
                CsvRecord record = file.Records[rowIndex];
                ShopifyStoreMappedRow mapped = mapper.Map(record);
                string? customerId = Field(mapped, CustomerIdField);
                ShopifyCustomer? customer;
                string reason;
                string detail;
                if (!TryReadCustomer(recipe, mapped, usedIds, usedEmails, out customer, out reason, out detail))
                {
                    AddRejection(rejections, CustomerEntity, record.LogicalRow, customerId, reason, detail);
                    continue;
                }

                usedIds.Add(customer!.SourceId);
                usedEmails.Add(customer.Email);
                customers.Add(customer);
            }

            return customers;
        }

        private static List<ShopifyStoreDuplicateCandidate> BuildDuplicateCandidates(
            ShopifyStoreRecipeSpec recipe,
            IReadOnlyList<ShopifyProduct> products,
            IReadOnlyList<ShopifyCustomer> customers,
            List<ShopifyStoreSkippedBucket> skippedBuckets)
        {
            List<ShopifyStoreDuplicateCandidate> candidates = new List<ShopifyStoreDuplicateCandidate>();
            List<MatchField<ShopifyProduct>> productFields = new List<MatchField<ShopifyProduct>>
            {
                new MatchField<ShopifyProduct>(TitleField, 0.7, product => product.Title),
                new MatchField<ShopifyProduct>("vendor", 0.15, product => product.Vendor),
                new MatchField<ShopifyProduct>("productType", 0.15, product => product.ProductType)
            };
            MatchScorer<ShopifyProduct> productScorer = new MatchScorer<ShopifyProduct>(
                productFields,
                product => product.SourceId,
                recipe.Matching.Threshold,
                recipe.Matching.AmbiguityMargin,
                ignoreCase: true);
            Dictionary<string, List<ShopifyProduct>> productBuckets = BuildProductBuckets(products);
            foreach (KeyValuePair<string, List<ShopifyProduct>> pair in productBuckets)
            {
                if (pair.Value.Count <= recipe.Matching.MaxBucketSize)
                {
                    ScoreProductBucket(productScorer, recipe.Matching.Threshold, pair.Value, candidates);
                }
                else
                {
                    skippedBuckets.Add(new ShopifyStoreSkippedBucket("product", pair.Key, pair.Value.Count));
                }
            }

            List<MatchField<ShopifyCustomer>> customerFields = new List<MatchField<ShopifyCustomer>>
            {
                new MatchField<ShopifyCustomer>("firstName", 0.4, customer => customer.FirstName),
                new MatchField<ShopifyCustomer>("lastName", 0.4, customer => customer.LastName),
                new MatchField<ShopifyCustomer>("email", 0.2, customer => customer.Email)
            };
            MatchScorer<ShopifyCustomer> customerScorer = new MatchScorer<ShopifyCustomer>(
                customerFields,
                customer => customer.SourceId,
                recipe.Matching.Threshold,
                recipe.Matching.AmbiguityMargin,
                ignoreCase: true);
            Dictionary<string, List<ShopifyCustomer>> customerBuckets = BuildCustomerBuckets(customers);
            foreach (KeyValuePair<string, List<ShopifyCustomer>> pair in customerBuckets)
            {
                if (pair.Value.Count <= recipe.Matching.MaxBucketSize)
                {
                    ScoreCustomerBucket(customerScorer, recipe.Matching.Threshold, pair.Value, candidates);
                }
                else
                {
                    skippedBuckets.Add(new ShopifyStoreSkippedBucket("customer", pair.Key, pair.Value.Count));
                }
            }

            candidates.Sort(CompareCandidates);
            return candidates;
        }

        private static List<ShopifyImportedOrder> BuildOrders(
            ShopifyStoreRecipeSpec recipe,
            ShopifyStoreCsv orderFile,
            ShopifyStoreCsv itemFile,
            IReadOnlyList<ShopifyCustomer> customers,
            List<ShopifyStoreRejection> rejections,
            out int itemAcceptedRows,
            out Dictionary<string, decimal> sourceTotals)
        {
            sourceTotals = new Dictionary<string, decimal>(StringComparer.Ordinal);
            HashSet<string> acceptedCustomers = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < customers.Count; index++)
            {
                acceptedCustomers.Add(customers[index].SourceId);
            }

            ShopifyStoreRowMapper orderMapper = new ShopifyStoreRowMapper(orderFile, recipe.ColumnMaps.Orders, ShopifyStoreRecipeSpec.RequiredOrderFields);
            Dictionary<string, OrderState> states = new Dictionary<string, OrderState>(StringComparer.Ordinal);
            List<OrderState> stateOrder = new List<OrderState>();
            HashSet<string> seenOrderIds = new HashSet<string>(StringComparer.Ordinal);
            for (int rowIndex = 0; rowIndex < orderFile.Records.Count; rowIndex++)
            {
                CsvRecord record = orderFile.Records[rowIndex];
                ShopifyStoreMappedRow mapped = orderMapper.Map(record);
                string? orderId = Field(mapped, OrderIdField);
                OrderState? state;
                string reason;
                string detail;
                if (!TryReadOrderState(mapped, record, acceptedCustomers, seenOrderIds, out state, out reason, out detail))
                {
                    AddRejection(rejections, OrderEntity, record.LogicalRow, orderId, reason, detail);
                    continue;
                }

                states.Add(state!.SourceId, state);
                stateOrder.Add(state);
            }

            ShopifyStoreRowMapper itemMapper = new ShopifyStoreRowMapper(itemFile, recipe.ColumnMaps.OrderItems, ShopifyStoreRecipeSpec.RequiredOrderItemFields);
            for (int rowIndex = 0; rowIndex < itemFile.Records.Count; rowIndex++)
            {
                CsvRecord record = itemFile.Records[rowIndex];
                ShopifyStoreMappedRow mapped = itemMapper.Map(record);
                string? orderId = Field(mapped, OrderIdField);
                OrderState? state;
                ShopifyImportedOrderLine? line;
                string reason;
                string detail;
                if (!TryReadOrderItem(mapped, states, out state, out line, out reason, out detail))
                {
                    AddRejection(rejections, OrderItemEntity, record.LogicalRow, orderId, reason, detail);
                    continue;
                }

                state!.Lines.Add(line!);
            }

            List<ShopifyImportedOrder> orders = new List<ShopifyImportedOrder>();
            int acceptedItems = 0;
            for (int index = 0; index < stateOrder.Count; index++)
            {
                OrderState state = stateOrder[index];
                if (state.Lines.Count == 0)
                {
                    AddRejection(rejections, OrderEntity, state.Record.LogicalRow, state.SourceId, ShopifyStoreRejectionReasons.InvalidOrderItems, "The order '" + state.SourceId + "' has no accepted line items.");
                    continue;
                }

                decimal total = state.SourceTotal;
                ShopifyImportedOrder order = new ShopifyImportedOrder(
                    state.SourceId,
                    state.OrderNumber,
                    state.CustomerId,
                    state.Currency,
                    state.OrderDateUtc,
                    total,
                    state.Lines.AsReadOnly());
                sourceTotals.Add(order.SourceOrderId, state.SourceTotal);
                orders.Add(order);
                acceptedItems += state.Lines.Count;
            }

            itemAcceptedRows = acceptedItems;
            return orders;
        }

        private static ShopifyProduct BuildProduct(ProductState state, string handle)
        {
            List<ShopifyProductOption> options = new List<ShopifyProductOption>();
            for (int optionIndex = 0; optionIndex < state.OptionNames.Count; optionIndex++)
            {
                string name = state.OptionNames[optionIndex];
                options.Add(new ShopifyProductOption(name, state.OptionValues[name].AsReadOnly()));
            }

            return new ShopifyProduct(
                state.SourceId,
                state.Title,
                state.OldPath,
                handle,
                state.Vendor,
                state.ProductType,
                options.AsReadOnly(),
                state.Variants.AsReadOnly(),
                state.Images.AsReadOnly());
        }

        private static Dictionary<string, List<ShopifyProduct>> BuildProductBuckets(IReadOnlyList<ShopifyProduct> products)
        {
            Dictionary<string, List<ShopifyProduct>> buckets = new Dictionary<string, List<ShopifyProduct>>(StringComparer.Ordinal);
            for (int index = 0; index < products.Count; index++)
            {
                ShopifyProduct product = products[index];
                string blocker = ProductBlocker(product.Title);
                if (blocker.Length == 0)
                {
                    continue;
                }

                List<ShopifyProduct>? bucket;
                if (!buckets.TryGetValue(blocker, out bucket))
                {
                    bucket = new List<ShopifyProduct>();
                    buckets.Add(blocker, bucket);
                }

                bucket.Add(product);
            }

            return buckets;
        }

        private static List<ShopifyProduct> BuildProducts(ShopifyStoreRecipeSpec recipe, ShopifyStoreCsv file, List<ShopifyStoreRejection> rejections)
        {
            ShopifyStoreRowMapper mapper = new ShopifyStoreRowMapper(file, recipe.ColumnMaps.Products, ShopifyStoreRecipeSpec.RequiredProductFields);
            Dictionary<string, ProductState> states = new Dictionary<string, ProductState>(StringComparer.Ordinal);
            List<ProductState> stateOrder = new List<ProductState>();
            HashSet<string> usedSkus = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, string> pathOwners = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<string> usedHandles = new HashSet<string>(StringComparer.Ordinal);
            List<ShopifyProduct> products = new List<ShopifyProduct>();
            for (int rowIndex = 0; rowIndex < file.Records.Count; rowIndex++)
            {
                CsvRecord record = file.Records[rowIndex];
                ShopifyStoreMappedRow mapped = mapper.Map(record);
                string? sourceId = Field(mapped, "productId");
                ProductRow? row;
                string reason;
                string detail;
                if (!TryReadProductRow(recipe, mapped, out row, out reason, out detail))
                {
                    AddRejection(rejections, ProductEntity, record.LogicalRow, sourceId, reason, detail);
                    continue;
                }

                if (usedSkus.Contains(row!.Sku))
                {
                    AddRejection(rejections, ProductEntity, record.LogicalRow, sourceId, ShopifyStoreRejectionReasons.DuplicateSku, "The SKU '" + row.Sku + RepeatSuffix);
                    continue;
                }

                ProductState? state;
                bool isNew;
                if (!TryPrepareProductState((row, states, stateOrder, pathOwners), out state, out isNew, out reason, out detail))
                {
                    AddRejection(rejections, ProductEntity, record.LogicalRow, sourceId, reason, detail);
                    continue;
                }

                if (!TryAddProductVariant((recipe, row, state!, isNew, states, stateOrder, usedSkus, pathOwners), out reason, out detail))
                {
                    AddRejection(rejections, ProductEntity, record.LogicalRow, sourceId, reason, detail);
                }
            }

            for (int stateIndex = 0; stateIndex < stateOrder.Count; stateIndex++)
            {
                ProductState state = stateOrder[stateIndex];
                if (state.Variants.Count == 0)
                {
                    continue;
                }

                products.Add(BuildProduct(state, AllocateHandle(state.HandleBase, usedHandles)));
            }

            return products;
        }

        private static ReconciliationResult BuildReconciliation(ShopifyStoreRecipeSpec recipe, IReadOnlyList<ShopifyImportedOrder> orders, IReadOnlyDictionary<string, decimal> sourceTotals)
        {
            List<ReconRecord> left = new List<ReconRecord>();
            List<ReconRecord> right = new List<ReconRecord>();
            for (int index = 0; index < orders.Count; index++)
            {
                ShopifyImportedOrder order = orders[index];
                Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
                keys.Add("orderId", order.SourceOrderId);
                left.Add(new ReconRecord(order.SourceOrderId, keys, order.Currency, sourceTotals[order.SourceOrderId]));
                right.Add(new ReconRecord(order.SourceOrderId, keys, order.Currency, order.LineItemsTotal));
            }

            List<string> keyFields = new List<string> { "orderId" };
            ReconciliationOptions options = new ReconciliationOptions(keyFields, recipe.ReconciliationTolerance);
            return Reconciler.Reconcile(left, right, options);
        }

        private static List<ShopifyRedirect> BuildRedirects(IReadOnlyList<ShopifyProduct> products, IReadOnlyList<ShopifyCollection> collections)
        {
            List<ShopifyRedirect> redirects = new List<ShopifyRedirect>();
            for (int index = 0; index < products.Count; index++)
            {
                ShopifyProduct product = products[index];
                string newPath = "/products/" + product.Handle;
                if (!string.Equals(product.OldPath, newPath, StringComparison.Ordinal))
                {
                    redirects.Add(new ShopifyRedirect(product.OldPath, newPath));
                }
            }

            for (int index = 0; index < collections.Count; index++)
            {
                ShopifyCollection collection = collections[index];
                string newPath = "/collections/" + collection.Handle;
                if (!string.Equals(collection.OldPath, newPath, StringComparison.Ordinal))
                {
                    redirects.Add(new ShopifyRedirect(collection.OldPath, newPath));
                }
            }

            return redirects;
        }

        private static string CheckOptionValueLimits(ShopifyStoreRecipeSpec recipe, ProductState state, IReadOnlyList<KeyValuePair<string, string>> rowOptions)
        {
            for (int optionIndex = 0; optionIndex < rowOptions.Count; optionIndex++)
            {
                string name = rowOptions[optionIndex].Key;
                string value = rowOptions[optionIndex].Value;
                List<string> values = state.OptionValues[name];
                bool exists = false;
                for (int valueIndex = 0; valueIndex < values.Count; valueIndex++)
                {
                    if (string.Equals(values[valueIndex], value, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists && values.Count >= recipe.Limits.MaxValuesPerOption)
                {
                    return "Option '" + name + "' exceeds the recipe value limit of " + recipe.Limits.MaxValuesPerOption + ".";
                }
            }

            return string.Empty;
        }

        private static int CompareCandidates(ShopifyStoreDuplicateCandidate first, ShopifyStoreDuplicateCandidate second)
        {
            int byEntity = StringComparer.Ordinal.Compare(first.Entity, second.Entity);
            if (byEntity != 0)
            {
                return byEntity;
            }

            int byFirst = StringComparer.Ordinal.Compare(first.FirstId, second.FirstId);
            if (byFirst != 0)
            {
                return byFirst;
            }

            int bySecond = StringComparer.Ordinal.Compare(first.SecondId, second.SecondId);
            if (bySecond != 0)
            {
                return bySecond;
            }

            return second.Score.CompareTo(first.Score);
        }

        private static string CustomerBlocker(ShopifyCustomer customer)
        {
            string domain = CustomerBlockerDomain(customer.Email);
            if (string.IsNullOrWhiteSpace(customer.LastName))
            {
                return domain;
            }

            return customer.LastName.Trim().ToUpperInvariant() + "|" + domain;
        }

        private static string CustomerBlockerDomain(string email)
        {
            int at = email.IndexOf('@');
            if (at >= 0 && at + 1 < email.Length)
            {
                return email.Substring(at + 1).ToUpperInvariant();
            }

            return string.Empty;
        }

        private static string? Field(ShopifyStoreMappedRow row, string field)
        {
            string? value;
            if (!row.Fields.TryGetValue(field, out value))
            {
                return null;
            }

            return value;
        }

        private static string HandleSource(string? explicitHandle, string title)
        {
            if (explicitHandle != null)
            {
                return explicitHandle;
            }

            return title;
        }

        private static bool HasDuplicateOptionNames(IReadOnlyList<KeyValuePair<string, string>> options)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < options.Count; index++)
            {
                if (!names.Add(options[index].Key))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsCurrency(string value)
        {
            if (value.Length != 3)
            {
                return false;
            }

            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                if (character < 'A' || character > 'Z')
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsValidImageUrl(string value)
        {
            Uri? uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri))
            {
                return false;
            }

            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
            {
                return false;
            }

            if (uri.Host.Length == 0)
            {
                return false;
            }

            string path = uri.AbsolutePath.ToLowerInvariant();
            string[] extensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            for (int index = 0; index < extensions.Length; index++)
            {
                if (path.EndsWith(extensions[index], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsValidPath(string value)
        {
            if (value.Length < 2 || value[0] != '/')
            {
                return false;
            }

            for (int index = 0; index < value.Length; index++)
            {
                if (char.IsWhiteSpace(value[index]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool MatchesExistingProduct(ProductState state, ProductRow row, out string reason, out string detail)
        {
            reason = string.Empty;
            detail = string.Empty;
            if (!string.Equals(state.Title, row.Title, StringComparison.Ordinal) || !string.Equals(state.OldPath, row.OldPath, StringComparison.Ordinal))
            {
                reason = ShopifyStoreRejectionReasons.InconsistentProduct;
                detail = "The product title or old path differs from the product's earlier rows.";
                return false;
            }

            if (!SameOptionNames(state, row.Options))
            {
                reason = ShopifyStoreRejectionReasons.InconsistentOptions;
                detail = "The product option names differ from the product's earlier rows.";
                return false;
            }

            return true;
        }

        private static string ProductBlocker(string title)
        {
            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < title.Length; index++)
            {
                char character = title[index];
                if (char.IsLetterOrDigit(character))
                {
                    builder.Append(char.ToUpperInvariant(character));
                }
                else if (builder.Length > 0)
                {
                    break;
                }
            }

            return builder.ToString();
        }

        private static void RollbackNewProduct(ProductState state, bool isNew, Dictionary<string, ProductState> states, List<ProductState> stateOrder)
        {
            if (!isNew)
            {
                return;
            }

            states.Remove(state.SourceId);
            stateOrder.Remove(state);
        }

        private static bool SameOptionNames(ProductState state, IReadOnlyList<KeyValuePair<string, string>> rowOptions)
        {
            if (state.OptionNames.Count != rowOptions.Count)
            {
                return false;
            }

            for (int index = 0; index < rowOptions.Count; index++)
            {
                if (!string.Equals(state.OptionNames[index], rowOptions[index].Key, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private static void ScoreCustomerBucket(MatchScorer<ShopifyCustomer> scorer, double threshold, IReadOnlyList<ShopifyCustomer> bucket, List<ShopifyStoreDuplicateCandidate> candidates)
        {
            HashSet<string> pairs = new HashSet<string>(StringComparer.Ordinal);
            for (int firstIndex = 0; firstIndex < bucket.Count; firstIndex++)
            {
                for (int secondIndex = firstIndex + 1; secondIndex < bucket.Count; secondIndex++)
                {
                    ShopifyCustomer first = bucket[firstIndex];
                    ShopifyCustomer second = bucket[secondIndex];
                    MatchCandidate<ShopifyCustomer> score = scorer.Score(first, second);
                    if (score.Score.HasValue && score.Score.Value >= threshold)
                    {
                        string firstId = first.SourceId;
                        string secondId = second.SourceId;
                        if (StringComparer.Ordinal.Compare(firstId, secondId) > 0)
                        {
                            string swap = firstId;
                            firstId = secondId;
                            secondId = swap;
                        }

                        string key = firstId + "\u001F" + secondId;
                        if (pairs.Add(key))
                        {
                            candidates.Add(new ShopifyStoreDuplicateCandidate("customer", firstId, secondId, score.Score.Value));
                        }
                    }
                }
            }
        }

        private static void ScoreProductBucket(MatchScorer<ShopifyProduct> scorer, double threshold, IReadOnlyList<ShopifyProduct> bucket, List<ShopifyStoreDuplicateCandidate> candidates)
        {
            HashSet<string> pairs = new HashSet<string>(StringComparer.Ordinal);
            for (int firstIndex = 0; firstIndex < bucket.Count; firstIndex++)
            {
                for (int secondIndex = firstIndex + 1; secondIndex < bucket.Count; secondIndex++)
                {
                    ShopifyProduct first = bucket[firstIndex];
                    ShopifyProduct second = bucket[secondIndex];
                    MatchCandidate<ShopifyProduct> score = scorer.Score(first, second);
                    if (score.Score.HasValue && score.Score.Value >= threshold)
                    {
                        string firstId = first.SourceId;
                        string secondId = second.SourceId;
                        if (StringComparer.Ordinal.Compare(firstId, secondId) > 0)
                        {
                            string swap = firstId;
                            firstId = secondId;
                            secondId = swap;
                        }

                        string key = firstId + "\u001F" + secondId;
                        if (pairs.Add(key))
                        {
                            candidates.Add(new ShopifyStoreDuplicateCandidate("product", firstId, secondId, score.Score.Value));
                        }
                    }
                }
            }
        }

        private static string Slug(string value)
        {
            string decomposed = value.Normalize(NormalizationForm.FormD);
            StringBuilder builder = new StringBuilder(decomposed.Length);
            bool lastHyphen = false;
            for (int index = 0; index < decomposed.Length; index++)
            {
                char character = decomposed[index];
                if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                AppendSlugCharacter(builder, character, ref lastHyphen);
            }

            while (builder.Length > 0 && builder[builder.Length - 1] == '-')
            {
                builder.Length = builder.Length - 1;
            }

            return builder.ToString();
        }

        private static bool TryAddProductVariant(
            (ShopifyStoreRecipeSpec Recipe,
            ProductRow Row,
            ProductState State,
            bool IsNew,
            Dictionary<string, ProductState> States,
            List<ProductState> StateOrder,
            HashSet<string> UsedSkus,
            Dictionary<string, string> PathOwners) parameters,
            out string reason,
            out string detail)
        {
            return TryAddProductVariant(parameters.Recipe, parameters.Row, parameters.State, parameters.IsNew, parameters.States, parameters.StateOrder, parameters.UsedSkus, parameters.PathOwners, out reason, out detail);
        }

        private static bool TryAddProductVariant(
            ShopifyStoreRecipeSpec recipe,
            ProductRow row,
            ProductState state,
            bool isNew,
            Dictionary<string, ProductState> states,
            List<ProductState> stateOrder,
            HashSet<string> usedSkus,
            Dictionary<string, string> pathOwners,
            out string reason,
            out string detail)
        {
            reason = string.Empty;
            detail = string.Empty;
            if (state.Variants.Count >= recipe.Limits.MaxVariantsPerProduct)
            {
                RollbackNewProduct(state, isNew, states, stateOrder);
                reason = ShopifyStoreRejectionReasons.VariantLimit;
                detail = "The product exceeds the recipe variant limit of " + recipe.Limits.MaxVariantsPerProduct + ".";
                return false;
            }

            string optionValueReason = CheckOptionValueLimits(recipe, state, row.Options);
            if (optionValueReason.Length > 0)
            {
                RollbackNewProduct(state, isNew, states, stateOrder);
                reason = ShopifyStoreRejectionReasons.OptionValueLimit;
                detail = optionValueReason;
                return false;
            }

            List<ShopifyVariantOption> variantOptions = new List<ShopifyVariantOption>();
            for (int optionIndex = 0; optionIndex < row.Options.Count; optionIndex++)
            {
                variantOptions.Add(new ShopifyVariantOption(row.Options[optionIndex].Key, row.Options[optionIndex].Value));
            }

            StringBuilder combinationBuilder = new StringBuilder();
            for (int optionIndex = 0; optionIndex < variantOptions.Count; optionIndex++)
            {
                if (optionIndex > 0)
                {
                    combinationBuilder.Append('\u001F');
                }

                combinationBuilder.Append(variantOptions[optionIndex].Name);
                combinationBuilder.Append('\u001F');
                combinationBuilder.Append(variantOptions[optionIndex].Value);
            }

            string combinationKey = combinationBuilder.ToString();
            if (state.VariantCombinations.Contains(combinationKey))
            {
                RollbackNewProduct(state, isNew, states, stateOrder);
                reason = ShopifyStoreRejectionReasons.DuplicateVariantCombination;
                detail = "The option combination [" + combinationKey + "] is already used by another variant.";
                return false;
            }

            state.VariantCombinations.Add(combinationKey);
            state.Variants.Add(new ShopifyProductVariant(
                row.Sku,
                row.Price,
                row.CompareAtPrice,
                row.Barcode,
                row.InventoryQuantity,
                variantOptions.AsReadOnly()));
            usedSkus.Add(row.Sku);
            if (!pathOwners.ContainsKey(row.OldPath))
            {
                pathOwners.Add(row.OldPath, "product:" + row.SourceId);
            }

            if (row.ImageUrl != null)
            {
                AddProductImage(state, row.ImageUrl, row.ImageAlt);
            }

            for (int optionIndex = 0; optionIndex < row.Options.Count; optionIndex++)
            {
                state.AddOptionValue(row.Options[optionIndex].Key, row.Options[optionIndex].Value);
            }

            return true;
        }

        private static bool TryBuildAddress(ShopifyStoreMappedRow mapped, out ShopifyAddress? address, out string reason)
        {
            address = null;
            reason = string.Empty;
            string? address1 = Field(mapped, "address1");
            string? city = Field(mapped, "city");
            string? country = Field(mapped, "country");
            string? postalCode = Field(mapped, "postalCode");
            bool any = address1 != null || city != null || country != null || postalCode != null;
            if (!any)
            {
                return true;
            }

            if (address1 == null || city == null || country == null || postalCode == null)
            {
                reason = "A customer address needs address1, city, country and postalCode together.";
                return false;
            }

            address = new ShopifyAddress(address1, Field(mapped, "address2"), city, Field(mapped, "province"), country, postalCode);
            return true;
        }

        private static bool TryParseConsent(ShopifyStoreRecipeSpec recipe, string? value, out bool granted, out string reason)
        {
            granted = false;
            reason = string.Empty;
            if (value == null)
            {
                return true;
            }

            for (int index = 0; index < recipe.MarketingConsent.TrueValues.Count; index++)
            {
                string candidate = recipe.MarketingConsent.TrueValues[index].Trim();
                if (string.Equals(value, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    granted = true;
                    return true;
                }
            }

            for (int index = 0; index < recipe.MarketingConsent.FalseValues.Count; index++)
            {
                string candidate = recipe.MarketingConsent.FalseValues[index].Trim();
                if (string.Equals(value, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            reason = "The marketing consent value '" + value + "' is not listed as an explicit true or false value.";
            return false;
        }

        private static bool TryParseNonNegativeDecimal(string text, out decimal value)
        {
            if (!decimal.TryParse(text, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }

            return value >= 0m;
        }

        private static bool TryParseOrderDate(string value, out DateTimeOffset parsed)
        {
            return DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out parsed);
        }

        private static bool TryPrepareProductState(
            (ProductRow Row,
            Dictionary<string, ProductState> States,
            List<ProductState> StateOrder,
            Dictionary<string, string> PathOwners) parameters,
            out ProductState? current,
            out bool isNew,
            out string reason,
            out string detail)
        {
            return TryPrepareProductState(parameters.Row, parameters.States, parameters.StateOrder, parameters.PathOwners, out current, out isNew, out reason, out detail);
        }

        private static bool TryPrepareProductState(
            ProductRow row,
            Dictionary<string, ProductState> states,
            List<ProductState> stateOrder,
            Dictionary<string, string> pathOwners,
            out ProductState? current,
            out bool isNew,
            out string reason,
            out string detail)
        {
            current = null;
            isNew = false;
            reason = string.Empty;
            detail = string.Empty;
            string owner = "product:" + row.SourceId;
            string? pathOwner;
            if (pathOwners.TryGetValue(row.OldPath, out pathOwner) && !string.Equals(pathOwner, owner, StringComparison.Ordinal))
            {
                reason = ShopifyStoreRejectionReasons.DuplicatePath;
                detail = "The old path '" + row.OldPath + "' is already used by another item.";
                return false;
            }

            ProductState? state;
            if (states.TryGetValue(row.SourceId, out state))
            {
                if (!MatchesExistingProduct(state, row, out reason, out detail))
                {
                    return false;
                }

                current = state;
                return true;
            }

            if (HasDuplicateOptionNames(row.Options))
            {
                reason = ShopifyStoreRejectionReasons.InvalidOption;
                detail = "The product row repeats an option name.";
                return false;
            }

            string handle = Slug(HandleSource(row.Handle, row.Title));
            if (handle.Length == 0)
            {
                reason = ShopifyStoreRejectionReasons.InvalidHandle;
                detail = "The product title or handle cannot produce a handle.";
                return false;
            }

            state = new ProductState(row.SourceId, row.Title, row.OldPath, row.Options);
            state.HandleBase = handle;
            state.Vendor = row.Vendor;
            state.ProductType = row.ProductType;
            states.Add(row.SourceId, state);
            stateOrder.Add(state);
            current = state;
            isNew = true;
            return true;
        }

        private static bool TryReadCollection(
            (ShopifyStoreMappedRow Mapped,
            HashSet<string> UsedIds,
            HashSet<string> UsedPaths,
            IReadOnlySet<string> ProductPaths,
            HashSet<string> UsedHandles) parameters,
            out ShopifyCollection? collection,
            out string reason,
            out string detail)
        {
            return TryReadCollection(parameters.Mapped, parameters.UsedIds, parameters.UsedPaths, parameters.ProductPaths, parameters.UsedHandles, out collection, out reason, out detail);
        }

        private static bool TryReadCollection(
            ShopifyStoreMappedRow mapped,
            HashSet<string> usedIds,
            HashSet<string> usedPaths,
            IReadOnlySet<string> productPaths,
            HashSet<string> usedHandles,
            out ShopifyCollection? collection,
            out string reason,
            out string detail)
        {
            collection = null;
            reason = string.Empty;
            detail = string.Empty;
            if (!mapped.Success)
            {
                reason = mapped.Reason;
                detail = mapped.Detail;
                return false;
            }

            string?[] values;
            if (!TryReadRequiredFields(mapped, CollectionInputFields, out values))
            {
                reason = ShopifyStoreRejectionReasons.MappingFailed;
                detail = "A required collection" + RequiredFieldSuffix;
                return false;
            }

            string collectionId = values[0]!;
            string title = values[1]!;
            string oldPath = values[2]!;
            if (!usedIds.Add(collectionId))
            {
                reason = ShopifyStoreRejectionReasons.DuplicateCollectionId;
                detail = "The collection id '" + collectionId + RepeatSuffix;
                return false;
            }

            if (!IsValidPath(oldPath))
            {
                usedIds.Remove(collectionId);
                reason = ShopifyStoreRejectionReasons.InvalidPath;
                detail = "The old collection path '" + oldPath + InvalidPathSuffix;
                return false;
            }

            if (usedPaths.Contains(oldPath) || productPaths.Contains(oldPath))
            {
                usedIds.Remove(collectionId);
                reason = ShopifyStoreRejectionReasons.DuplicatePath;
                detail = "The old path '" + oldPath + "' is already used by another item.";
                return false;
            }

            string handle = Slug(HandleSource(Field(mapped, "handle"), title));
            if (handle.Length == 0)
            {
                usedIds.Remove(collectionId);
                reason = ShopifyStoreRejectionReasons.InvalidHandle;
                detail = "The collection title or handle cannot produce a handle.";
                return false;
            }

            usedPaths.Add(oldPath);
            collection = new ShopifyCollection(collectionId, title, oldPath, AllocateHandle(handle, usedHandles));
            return true;
        }

        private static bool TryReadCustomer(
            ShopifyStoreRecipeSpec recipe,
            ShopifyStoreMappedRow mapped,
            HashSet<string> usedIds,
            HashSet<string> usedEmails,
            out ShopifyCustomer? customer,
            out string reason,
            out string detail)
        {
            customer = null;
            reason = string.Empty;
            detail = string.Empty;
            if (!mapped.Success)
            {
                reason = mapped.Reason;
                detail = mapped.Detail;
                return false;
            }

            string?[] values;
            if (!TryReadRequiredFields(mapped, CustomerInputFields, out values))
            {
                reason = ShopifyStoreRejectionReasons.MappingFailed;
                detail = "A required customer" + RequiredFieldSuffix;
                return false;
            }

            if (!mapped.Fields.ContainsKey("marketingConsent"))
            {
                reason = ShopifyStoreRejectionReasons.MappingFailed;
                detail = "A required customer field was not mapped.";
                return false;
            }

            string customerId = values[0]!;
            string email = values[1]!;
            bool consent;
            string consentReason;
            if (!TryParseConsent(recipe, mapped.Fields["marketingConsent"], out consent, out consentReason))
            {
                reason = ShopifyStoreRejectionReasons.InvalidConsent;
                detail = consentReason;
                return false;
            }

            if (usedIds.Contains(customerId))
            {
                reason = ShopifyStoreRejectionReasons.DuplicateCustomerId;
                detail = "The customer id '" + customerId + RepeatSuffix;
                return false;
            }

            if (usedEmails.Contains(email))
            {
                reason = ShopifyStoreRejectionReasons.DuplicateCustomerEmail;
                detail = "The customer email '" + email + RepeatSuffix;
                return false;
            }

            ShopifyAddress? address;
            string addressReason;
            if (!TryBuildAddress(mapped, out address, out addressReason))
            {
                reason = ShopifyStoreRejectionReasons.InvalidAddress;
                detail = addressReason;
                return false;
            }

            customer = new ShopifyCustomer(
                customerId,
                email,
                Field(mapped, "firstName"),
                Field(mapped, "lastName"),
                Field(mapped, "phone"),
                consent,
                address);
            return true;
        }

        private static bool TryReadOrderItem(
            ShopifyStoreMappedRow mapped,
            IReadOnlyDictionary<string, OrderState> states,
            out OrderState? state,
            out ShopifyImportedOrderLine? line,
            out string reason,
            out string detail)
        {
            state = null;
            line = null;
            reason = string.Empty;
            detail = string.Empty;
            if (!mapped.Success)
            {
                reason = mapped.Reason;
                detail = mapped.Detail;
                return false;
            }

            string?[] values;
            if (!TryReadRequiredFields(mapped, OrderItemInputFields, out values))
            {
                reason = ShopifyStoreRejectionReasons.MappingFailed;
                detail = "A required order item" + RequiredFieldSuffix;
                return false;
            }

            string orderId = values[0]!;
            OrderState? found;
            if (!states.TryGetValue(orderId, out found))
            {
                reason = ShopifyStoreRejectionReasons.UnknownOrder;
                detail = "The order item order id '" + orderId + "' is not an accepted order.";
                return false;
            }

            int quantity;
            if (!int.TryParse(values[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out quantity) || quantity < 1)
            {
                reason = ShopifyStoreRejectionReasons.InvalidQuantity;
                detail = "The order item quantity '" + values[2] + "' is not a positive whole number.";
                return false;
            }

            decimal unitPrice;
            if (!TryParseNonNegativeDecimal(values[3]!, out unitPrice))
            {
                reason = ShopifyStoreRejectionReasons.InvalidPrice;
                detail = "The order item unit price '" + values[3] + NonNegativeDecimalSuffix;
                return false;
            }

            state = found;
            line = new ShopifyImportedOrderLine(values[1]!, Field(mapped, TitleField), quantity, unitPrice);
            return true;
        }

        private static bool TryReadOrderState(
            ShopifyStoreMappedRow mapped,
            CsvRecord record,
            IReadOnlySet<string> acceptedCustomers,
            HashSet<string> seenOrderIds,
            out OrderState? state,
            out string reason,
            out string detail)
        {
            state = null;
            reason = string.Empty;
            detail = string.Empty;
            if (!mapped.Success)
            {
                reason = mapped.Reason;
                detail = mapped.Detail;
                return false;
            }

            string?[] values;
            if (!TryReadRequiredFields(mapped, OrderInputFields, out values))
            {
                reason = ShopifyStoreRejectionReasons.MappingFailed;
                detail = "A required order" + RequiredFieldSuffix;
                return false;
            }

            string orderId = values[0]!;
            if (!seenOrderIds.Add(orderId))
            {
                reason = ShopifyStoreRejectionReasons.DuplicateOrder;
                detail = "The order id '" + orderId + RepeatSuffix;
                return false;
            }

            if (!acceptedCustomers.Contains(values[2]!))
            {
                reason = ShopifyStoreRejectionReasons.UnknownCustomer;
                detail = "The order customer id '" + values[2] + "' is not an accepted customer.";
                return false;
            }

            if (!IsCurrency(values[3]!))
            {
                reason = ShopifyStoreRejectionReasons.InvalidCurrency;
                detail = "The order currency '" + values[3] + "' is not three uppercase ASCII letters.";
                return false;
            }

            DateTimeOffset parsedDate;
            if (!TryParseOrderDate(values[4]!, out parsedDate))
            {
                reason = ShopifyStoreRejectionReasons.InvalidOrderDate;
                detail = "The order date '" + values[4] + "' is not an ISO 8601 date.";
                return false;
            }

            decimal sourceTotal;
            if (!TryParseNonNegativeDecimal(values[5]!, out sourceTotal))
            {
                reason = ShopifyStoreRejectionReasons.InvalidPrice;
                detail = "The order total '" + values[5] + NonNegativeDecimalSuffix;
                return false;
            }

            state = new OrderState(
                record,
                orderId,
                values[1]!,
                values[2]!,
                values[3]!,
                parsedDate.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
                sourceTotal);
            return true;
        }

        private static bool TryReadProductNumbers(
            (string PriceText,
            string? CompareAtText,
            string InventoryText) parameters,
            out decimal price,
            out decimal? compareAtPrice,
            out int inventoryQuantity,
            out string reason,
            out string detail)
        {
            return TryReadProductNumbers(parameters.PriceText, parameters.CompareAtText, parameters.InventoryText, out price, out compareAtPrice, out inventoryQuantity, out reason, out detail);
        }

        private static bool TryReadProductNumbers(
            string priceText,
            string? compareAtText,
            string inventoryText,
            out decimal price,
            out decimal? compareAtPrice,
            out int inventoryQuantity,
            out string reason,
            out string detail)
        {
            price = 0m;
            compareAtPrice = null;
            inventoryQuantity = 0;
            reason = string.Empty;
            detail = string.Empty;
            if (!TryParseNonNegativeDecimal(priceText, out price))
            {
                reason = ShopifyStoreRejectionReasons.InvalidPrice;
                detail = "The price '" + priceText + NonNegativeDecimalSuffix;
                return false;
            }

            if (compareAtText != null)
            {
                decimal parsedCompareAt;
                if (!TryParseNonNegativeDecimal(compareAtText, out parsedCompareAt))
                {
                    reason = ShopifyStoreRejectionReasons.InvalidPrice;
                    detail = "The compare-at price '" + compareAtText + NonNegativeDecimalSuffix;
                    return false;
                }

                compareAtPrice = parsedCompareAt;
            }

            if (!int.TryParse(inventoryText, NumberStyles.Integer, CultureInfo.InvariantCulture, out inventoryQuantity))
            {
                reason = ShopifyStoreRejectionReasons.InvalidInventory;
                detail = "The inventory quantity '" + inventoryText + "' is not a 32-bit integer.";
                return false;
            }

            if (inventoryQuantity < 0)
            {
                reason = ShopifyStoreRejectionReasons.OutOfRange;
                detail = "The inventory quantity '" + inventoryText + "' is negative.";
                return false;
            }

            return true;
        }

        private static bool TryReadProductPathAndImage(
            ShopifyStoreMappedRow mapped,
            string oldPath,
            out string? imageUrl,
            out string reason,
            out string detail)
        {
            imageUrl = Field(mapped, "imageUrl");
            reason = string.Empty;
            detail = string.Empty;
            if (!IsValidPath(oldPath))
            {
                reason = ShopifyStoreRejectionReasons.InvalidPath;
                detail = "The old product path '" + oldPath + InvalidPathSuffix;
                return false;
            }

            if (imageUrl != null && !IsValidImageUrl(imageUrl))
            {
                reason = ShopifyStoreRejectionReasons.InvalidImage;
                detail = "The image URL '" + imageUrl + "' is not an absolute http or https image URL.";
                return false;
            }

            return true;
        }

        private static bool TryReadProductRow(
            ShopifyStoreRecipeSpec recipe,
            ShopifyStoreMappedRow mapped,
            out ProductRow? row,
            out string reason,
            out string detail)
        {
            row = null;
            reason = string.Empty;
            detail = string.Empty;
            if (!mapped.Success)
            {
                reason = mapped.Reason;
                detail = mapped.Detail;
                return false;
            }

            string?[] values;
            if (!TryReadRequiredFields(mapped, ProductInputFields, out values))
            {
                reason = ShopifyStoreRejectionReasons.MappingFailed;
                detail = "A required product" + RequiredFieldSuffix;
                return false;
            }

            List<KeyValuePair<string, string>> options;
            string optionReason;
            if (!TryReadRowOptions(recipe, mapped, out options, out optionReason))
            {
                reason = optionReason;
                detail = "The product option pairs are invalid.";
                return false;
            }

            decimal price;
            decimal? compareAtPrice;
            int inventoryQuantity;
            if (!TryReadProductNumbers((values[4]!, Field(mapped, "compareAtPrice"), values[5]!), out price, out compareAtPrice, out inventoryQuantity, out reason, out detail))
            {
                return false;
            }

            string? imageUrl;
            if (!TryReadProductPathAndImage(mapped, values[2]!, out imageUrl, out reason, out detail))
            {
                return false;
            }

            row = new ProductRow
            {
                Barcode = Field(mapped, "barcode"),
                CompareAtPrice = compareAtPrice,
                Handle = Field(mapped, "handle"),
                ImageAlt = Field(mapped, "imageAlt"),
                ImageUrl = imageUrl,
                InventoryQuantity = inventoryQuantity,
                OldPath = values[2]!,
                Options = options,
                Price = price,
                ProductType = Field(mapped, "productType"),
                Sku = values[3]!,
                SourceId = values[0]!,
                Title = values[1]!,
                Vendor = Field(mapped, "vendor")
            };
            return true;
        }

        private static bool TryReadRequiredFields(ShopifyStoreMappedRow mapped, string[] fields, out string?[] values)
        {
            values = new string?[fields.Length];
            for (int index = 0; index < fields.Length; index++)
            {
                string? value = Field(mapped, fields[index]);
                if (value == null)
                {
                    return false;
                }

                values[index] = value;
            }

            return true;
        }

        private static bool TryReadRowOptions(ShopifyStoreRecipeSpec recipe, ShopifyStoreMappedRow mapped, out List<KeyValuePair<string, string>> options, out string reason)
        {
            options = new List<KeyValuePair<string, string>>();
            reason = string.Empty;
            for (int option = 1; option <= 4; option++)
            {
                string number = option.ToString(CultureInfo.InvariantCulture);
                string nameKey = "option" + number + "Name";
                string valueKey = "option" + number + "Value";
                string? name = Field(mapped, nameKey);
                string? value = Field(mapped, valueKey);
                if (name == null && value == null)
                {
                    continue;
                }

                if (name == null || value == null)
                {
                    reason = ShopifyStoreRejectionReasons.InvalidOption;
                    return false;
                }

                options.Add(new KeyValuePair<string, string>(name, value));
            }

            if (options.Count > recipe.Limits.MaxOptionsPerProduct)
            {
                reason = ShopifyStoreRejectionReasons.OptionLimit;
                return false;
            }

            return true;
        }

        private sealed class OrderState
        {
            public OrderState(CsvRecord record, string sourceId, string orderNumber, string customerId, string currency, string orderDateUtc, decimal sourceTotal)
            {
                Record = record;
                SourceId = sourceId;
                OrderNumber = orderNumber;
                CustomerId = customerId;
                Currency = currency;
                OrderDateUtc = orderDateUtc;
                SourceTotal = sourceTotal;
                Lines = new List<ShopifyImportedOrderLine>();
            }

            public string Currency { get; }

            public string CustomerId { get; }

            public List<ShopifyImportedOrderLine> Lines { get; }

            public string OrderDateUtc { get; }

            public string OrderNumber { get; }

            public CsvRecord Record { get; }

            public string SourceId { get; }

            public decimal SourceTotal { get; }
        }

        private sealed class ProductRow
        {
            public string? Barcode { get; set; }

            public decimal? CompareAtPrice { get; set; }

            public string? Handle { get; set; }

            public string? ImageAlt { get; set; }

            public string? ImageUrl { get; set; }

            public int InventoryQuantity { get; set; }

            public string OldPath { get; set; } = string.Empty;

            public List<KeyValuePair<string, string>> Options { get; set; } = new List<KeyValuePair<string, string>>();

            public decimal Price { get; set; }

            public string? ProductType { get; set; }

            public string Sku { get; set; } = string.Empty;

            public string SourceId { get; set; } = string.Empty;

            public string Title { get; set; } = string.Empty;

            public string? Vendor { get; set; }
        }

        private sealed class ProductState
        {
            public ProductState(string sourceId, string title, string oldPath, IReadOnlyList<KeyValuePair<string, string>> rowOptions)
            {
                SourceId = sourceId;
                Title = title;
                OldPath = oldPath;
                Vendor = null;
                ProductType = null;
                HandleBase = title;
                OptionNames = new List<string>();
                OptionValues = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                VariantCombinations = new HashSet<string>(StringComparer.Ordinal);
                for (int index = 0; index < rowOptions.Count; index++)
                {
                    string name = rowOptions[index].Key;
                    OptionNames.Add(name);
                    OptionValues.Add(name, new List<string>());
                }

                Variants = new List<ShopifyProductVariant>();
                Images = new List<ShopifyProductImage>();
                ImageUrls = new HashSet<string>(StringComparer.Ordinal);
            }

            public string HandleBase { get; set; }

            public List<ShopifyProductImage> Images { get; }

            public HashSet<string> ImageUrls { get; }

            public string OldPath { get; }

            public List<string> OptionNames { get; }

            public Dictionary<string, List<string>> OptionValues { get; }

            public string? ProductType { get; set; }

            public string SourceId { get; }

            public string Title { get; }

            public HashSet<string> VariantCombinations { get; }

            public List<ShopifyProductVariant> Variants { get; }

            public string? Vendor { get; set; }

            public void AddOptionValue(string name, string value)
            {
                List<string> values = OptionValues[name];
                for (int index = 0; index < values.Count; index++)
                {
                    if (string.Equals(values[index], value, StringComparison.Ordinal))
                    {
                        return;
                    }
                }

                values.Add(value);
            }
        }
    }
}
