// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Moves subscribers between subscription systems without losing billing dates. Validates each subscription,
    /// maps products to the destination catalog, preserves next billing dates verbatim, and lists subscriptions
    /// that cannot be moved automatically. Stored payment methods are never read or moved and no charge is created.
    /// </summary>
    public sealed class SubscriptionMigrationRecipe : IRecipe
    {
        private const string BeforeAfterOutput = "beforeAfter";
        private const string CatalogInput = "catalog";
        private const string CustomerEmailColumn = "customerEmail";
        private const string DestinationProductIdColumn = "destinationProductId";
        private const string DestinationVariantIdColumn = "destinationVariantId";
        private const string DiscountColumn = "discount";
        private const string IntervalColumn = "interval";
        private const string MigratedOutput = "migrated";
        private const string NextBillingDateColumn = "nextBillingDate";
        private const string ProductIdColumn = "productId";
        private const string QuantityColumn = "quantity";
        private const string ShippingAddressColumn = "shippingAddress";
        private const string SourceProductIdColumn = "sourceProductId";
        private const string StatusColumn = "status";
        private const string SubscriberIdColumn = "subscriberId";
        private const string SubscriptionsInput = "subscriptions";
        private const string UnmappableOutput = "unmappable";
        private const string VariantIdColumn = "variantId";

        private readonly RecipeSpec spec;

        /// <summary>
        /// Creates a subscription migration recipe.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        public SubscriptionMigrationRecipe(RecipeSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            this.spec = spec;
        }

        /// <summary>
        /// Gets the spec this implementation serves.
        /// </summary>
        public RecipeSpec Spec => spec;

        /// <summary>
        /// Executes the recipe over the supplied inputs and parameters.
        /// </summary>
        /// <param name="context">The inputs, parameters and optional watermark.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <returns>The output rows and counts.</returns>
        public Task<RecipeExecutionResult> ExecuteAsync(RecipeExecutionContext context, CancellationToken cancellationToken)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            cancellationToken.ThrowIfCancellationRequested();
            Table subscriptions = RecipeSupport.RequireInput(context, SubscriptionsInput);
            Table catalog = RecipeSupport.RequireInput(context, CatalogInput);
            RecipeSupport.RequireColumns(subscriptions, SubscriptionsInput,
                SubscriberIdColumn, CustomerEmailColumn, ProductIdColumn, VariantIdColumn, QuantityColumn,
                IntervalColumn, NextBillingDateColumn, StatusColumn, DiscountColumn, ShippingAddressColumn);
            RecipeSupport.RequireColumns(catalog, CatalogInput, SourceProductIdColumn, DestinationProductIdColumn, DestinationVariantIdColumn);
            RecipeOutput migratedOutput = RecipeSupport.RequireOutput(context, MigratedOutput);
            RecipeOutput unmappableOutput = RecipeSupport.RequireOutput(context, UnmappableOutput);
            RecipeOutput beforeAfterOutput = RecipeSupport.RequireOutput(context, BeforeAfterOutput);

            Dictionary<string, CatalogEntry> catalogMap = ReadCatalog(catalog);
            List<IReadOnlyDictionary<string, object?>> migratedRows = new List<IReadOnlyDictionary<string, object?>>();
            List<IReadOnlyDictionary<string, object?>> unmappableRows = new List<IReadOnlyDictionary<string, object?>>();
            List<IReadOnlyDictionary<string, object?>> beforeAfterRows = new List<IReadOnlyDictionary<string, object?>>();

            long total = 0;
            long migratedCount = 0;
            long unmappableCount = 0;

            for (int index = 0; index < subscriptions.Count; index++)
            {
                total++;
                IReadOnlyDictionary<string, string?> row = subscriptions.Rows[index];
                string subscriberId = Trim(Table.Get(row, SubscriberIdColumn));
                string customerEmail = Trim(Table.Get(row, CustomerEmailColumn));
                string productId = Trim(Table.Get(row, ProductIdColumn));
                string variantId = Trim(Table.Get(row, VariantIdColumn));
                string quantityText = Trim(Table.Get(row, QuantityColumn));
                string interval = Trim(Table.Get(row, IntervalColumn));
                string nextBillingDate = Trim(Table.Get(row, NextBillingDateColumn));
                string status = Trim(Table.Get(row, StatusColumn));
                string discountText = Trim(Table.Get(row, DiscountColumn));
                string shippingAddress = Trim(Table.Get(row, ShippingAddressColumn));

                string? reason = ValidateRow(subscriberId, customerEmail, productId, variantId,
                    quantityText, interval, nextBillingDate, status, discountText, shippingAddress, catalogMap, productId);

                if (reason != null)
                {
                    unmappableRows.Add(UnmappableRow(unmappableOutput, subscriberId, reason));
                    unmappableCount++;
                    continue;
                }

                CatalogEntry entry = catalogMap[productId];
                string destinationProductId = entry.DestinationProductId;
                string destinationVariantId = string.IsNullOrEmpty(variantId) ? entry.DestinationVariantId : variantId;

                migratedRows.Add(MigratedRow(migratedOutput,
                    subscriberId,
                    customerEmail,
                    destinationProductId,
                    destinationVariantId,
                    quantityText,
                    interval,
                    nextBillingDate,
                    status));
                beforeAfterRows.Add(BeforeAfterRow(beforeAfterOutput,
                    subscriberId,
                    productId,
                    destinationProductId,
                    nextBillingDate,
                    nextBillingDate));
                migratedCount++;
            }

            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["total"] = total,
                ["migrated"] = migratedCount,
                ["unmappable"] = unmappableCount
            };
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
            {
                [migratedOutput.Id] = migratedRows,
                [unmappableOutput.Id] = unmappableRows,
                [beforeAfterOutput.Id] = beforeAfterRows
            };
            return Task.FromResult(new RecipeExecutionResult(outputs, counts, null));
        }

        private static IReadOnlyDictionary<string, object?> BeforeAfterRow(RecipeOutput output,
            string subscriberId, string beforeProductId, string afterProductId,
            string beforeNextBilling, string afterNextBilling)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["subscriberId"] = subscriberId,
                ["beforeProductId"] = beforeProductId,
                ["afterProductId"] = afterProductId,
                ["beforeNextBilling"] = beforeNextBilling,
                ["afterNextBilling"] = afterNextBilling
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static bool IsValidDiscount(string discountText)
        {
            if (!decimal.TryParse(discountText, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out decimal discount) || discount < 0m)
            {
                return false;
            }

            return true;
        }

        private static bool IsValidInterval(string interval)
        {
            if (!string.Equals(interval, "monthly", StringComparison.Ordinal)
                && !string.Equals(interval, "weekly", StringComparison.Ordinal)
                && !string.Equals(interval, "biweekly", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        private static bool IsValidNextBillingDate(string nextBillingDate)
        {
            if (string.IsNullOrWhiteSpace(nextBillingDate)) return false;

            if (DateTimeOffset.TryParse(nextBillingDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out DateTimeOffset _))
            {
                return true;
            }

            return DateTime.TryParse(nextBillingDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out DateTime _);
        }

        private static bool IsValidQuantity(string quantityText)
        {
            if (!int.TryParse(quantityText, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int _quantity) || _quantity <= 0)
            {
                return false;
            }

            return true;
        }

        private static IReadOnlyDictionary<string, object?> MigratedRow(RecipeOutput output,
            string subscriberId, string customerEmail, string destinationProductId,
            string destinationVariantId, string quantity, string interval,
            string nextBillingDate, string status)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["subscriberId"] = subscriberId,
                ["customerEmail"] = customerEmail,
                ["destinationProductId"] = destinationProductId,
                ["destinationVariantId"] = destinationVariantId,
                ["quantity"] = quantity,
                ["interval"] = interval,
                ["nextBillingDate"] = nextBillingDate,
                ["status"] = status
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static Dictionary<string, CatalogEntry> ReadCatalog(Table catalog)
        {
            Dictionary<string, CatalogEntry> map = new Dictionary<string, CatalogEntry>(StringComparer.Ordinal);
            for (int index = 0; index < catalog.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = catalog.Rows[index];
                string source = Trim(Table.Get(row, SourceProductIdColumn));
                string destination = Trim(Table.Get(row, DestinationProductIdColumn));
                string destinationVariant = Trim(Table.Get(row, DestinationVariantIdColumn));
                if (source.Length == 0) continue;

                map[source] = new CatalogEntry(destination, destinationVariant);
            }

            return map;
        }

        private static string Trim(string? value)
        {
            if (value == null) return string.Empty;

            return value.Trim();
        }

        private static IReadOnlyDictionary<string, object?> UnmappableRow(RecipeOutput output, string subscriberId, string reason)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["subscriberId"] = subscriberId,
                ["reason"] = reason
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static string? ValidateRequiredFields(string subscriberId, string customerEmail, string productId, string variantId)
        {
            if (subscriberId.Length == 0) return "missing-subscriber-id";
            if (customerEmail.Length == 0) return "missing-customer-email";
            if (productId.Length == 0) return "missing-product-id";
            if (variantId.Length == 0) return "missing-variant-id";
            return null;
        }

        private static string? ValidateRow(string subscriberId, string customerEmail, string productId,
            string variantId, string quantityText, string interval, string nextBillingDate,
            string status, string discountText, string shippingAddress,
            Dictionary<string, CatalogEntry> catalogMap, string productKey)
        {
            string? requiredError = ValidateRequiredFields(subscriberId, customerEmail, productId, variantId);
            if (requiredError != null) return requiredError;

            if (!IsValidQuantity(quantityText)) return "invalid-quantity";

            if (!IsValidInterval(interval)) return "invalid-interval";

            if (!IsValidNextBillingDate(nextBillingDate)) return "invalid-next-billing-date";

            string? statusError = ValidateStatus(status);
            if (statusError != null) return statusError;

            if (!IsValidDiscount(discountText)) return "invalid-discount";

            if (shippingAddress.Length == 0) return "missing-shipping-address";

            if (!catalogMap.ContainsKey(productKey)) return "unmappable-product";

            return null;
        }

        private static string? ValidateStatus(string status)
        {
            if (!string.Equals(status, "active", StringComparison.Ordinal)
                && !string.Equals(status, "paused", StringComparison.Ordinal)
                && !string.Equals(status, "prepaid", StringComparison.Ordinal))
            {
                if (string.Equals(status, "cancelled", StringComparison.Ordinal))
                {
                    return "cancelled-subscription";
                }

                return "invalid-status";
            }

            return null;
        }

        private sealed class CatalogEntry
        {
            public CatalogEntry(string destinationProductId, string destinationVariantId)
            {
                DestinationProductId = destinationProductId;
                DestinationVariantId = destinationVariantId;
            }

            public string DestinationProductId { get; }

            public string DestinationVariantId { get; }
        }
    }
}