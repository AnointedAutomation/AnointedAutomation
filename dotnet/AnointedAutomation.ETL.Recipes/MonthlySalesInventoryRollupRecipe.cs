// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Rolls sales up by month, SKU and currency, compares inventory with a low-stock threshold and supports an
    /// incremental run filtered by the previous successful watermark.
    /// </summary>
    public sealed class MonthlySalesInventoryRollupRecipe : IRecipe
    {
        private readonly RecipeSpec spec;

        /// <summary>
        /// Creates a monthly sales/inventory rollup recipe.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        public MonthlySalesInventoryRollupRecipe(RecipeSpec spec)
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
            Table sales = RecipeSupport.RequireInput(context, "sales");
            Table inventory = RecipeSupport.RequireInput(context, "inventory");
            RecipeSupport.RequireColumns(sales, "sales", "saleId", "saleDate", "sku", "currency", "quantity", "unitPrice");
            RecipeSupport.RequireColumns(inventory, "inventory", "sku", "onHand");
            RecipeOutput salesOutput = RecipeSupport.RequireOutput(context, "salesBySku");
            RecipeOutput inventoryOutput = RecipeSupport.RequireOutput(context, "inventory");
            RecipeOutput totalsOutput = RecipeSupport.RequireOutput(context, "currencyTotals");
            RecipeOutput quarantineOutput = RecipeSupport.RequireOutput(context, "quarantine");
            int lowStockThreshold = context.Parameters.GetInt("lowStockThreshold");
            DateTimeOffset since = default(DateTimeOffset);
            bool hasSince = false;
            if (context.IsIncremental && !string.IsNullOrWhiteSpace(context.SinceUtc))
            {
                if (!DateTimeOffset.TryParse(context.SinceUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out since))
                {
                    throw new RecipeInputException("The incremental watermark '" + context.SinceUtc + "' is not a valid timestamp.");
                }

                hasSince = true;
            }

            List<IReadOnlyDictionary<string, object?>> quarantineRows = new List<IReadOnlyDictionary<string, object?>>();
            Dictionary<string, SaleAggregate> aggregates = new Dictionary<string, SaleAggregate>(StringComparer.Ordinal);
            Dictionary<string, decimal> currencyTotals = new Dictionary<string, decimal>(StringComparer.Ordinal);
            DateTimeOffset? newestDate = null;
            long invalidSales = 0;
            long skippedSales = 0;
            long validSales = 0;
            long totalUnits = 0;

            for (int index = 0; index < sales.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = sales.Rows[index];
                string saleDateText = Trim(Table.Get(row, "saleDate"));
                if (!DateTimeOffset.TryParse(saleDateText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTimeOffset saleDate))
                {
                    invalidSales++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "sales", "invalid-date", saleDateText));
                    continue;
                }

                string sku = RecipeSupport.NormalizeKey(Table.Get(row, "sku"));
                if (sku.Length == 0)
                {
                    invalidSales++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "sales", "missing-sku", saleDateText));
                    continue;
                }

                string currency = RecipeSupport.NormalizeKey(Table.Get(row, "currency"));
                if (!IsCurrency(currency))
                {
                    invalidSales++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "sales", "invalid-currency", currency));
                    continue;
                }

                string quantityText = Trim(Table.Get(row, "quantity"));
                if (!int.TryParse(quantityText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int quantity) || quantity <= 0)
                {
                    invalidSales++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "sales", "invalid-quantity", quantityText));
                    continue;
                }

                string priceText = Trim(Table.Get(row, "unitPrice"));
                if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal unitPrice) || unitPrice < 0m)
                {
                    invalidSales++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "sales", "invalid-price", priceText));
                    continue;
                }

                if (!newestDate.HasValue || saleDate > newestDate.Value)
                {
                    newestDate = saleDate;
                }

                if (hasSince && saleDate <= since)
                {
                    skippedSales++;
                    continue;
                }

                validSales++;
                totalUnits += quantity;
                string month = saleDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                string key = month + "\u001F" + sku + "\u001F" + currency;
                if (!aggregates.TryGetValue(key, out SaleAggregate? aggregate))
                {
                    aggregate = new SaleAggregate
                    {
                        Currency = currency,
                        Month = month,
                        Sku = sku
                    };
                    aggregates[key] = aggregate;
                }

                aggregate.Units += quantity;
                aggregate.Revenue += quantity * unitPrice;
                if (!currencyTotals.TryGetValue(currency, out decimal existing))
                {
                    existing = 0m;
                }

                currencyTotals[currency] = existing + (quantity * unitPrice);
            }

            List<SaleAggregate> orderedAggregates = new List<SaleAggregate>(aggregates.Values);
            orderedAggregates.Sort(CompareAggregates);
            List<IReadOnlyDictionary<string, object?>> salesRows = new List<IReadOnlyDictionary<string, object?>>();
            for (int index = 0; index < orderedAggregates.Count; index++)
            {
                SaleAggregate aggregate = orderedAggregates[index];
                Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["month"] = aggregate.Month,
                    ["sku"] = aggregate.Sku,
                    ["currency"] = aggregate.Currency,
                    ["unitsSold"] = aggregate.Units,
                    ["revenue"] = RecipeSupport.FormatMoney(aggregate.Revenue)
                };
                salesRows.Add(RecipeSupport.CreateRow(salesOutput.Columns, values));
            }

            List<IReadOnlyDictionary<string, object?>> currencyRows = new List<IReadOnlyDictionary<string, object?>>();
            List<string> currencies = new List<string>(currencyTotals.Keys);
            currencies.Sort(StringComparer.Ordinal);
            for (int index = 0; index < currencies.Count; index++)
            {
                string currency = currencies[index];
                Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["currency"] = currency,
                    ["revenue"] = RecipeSupport.FormatMoney(currencyTotals[currency])
                };
                currencyRows.Add(RecipeSupport.CreateRow(totalsOutput.Columns, values));
            }

            List<InventoryEntry> inventoryEntries = new List<InventoryEntry>();
            HashSet<string> seenSkus = new HashSet<string>(StringComparer.Ordinal);
            long invalidInventory = 0;
            for (int index = 0; index < inventory.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = inventory.Rows[index];
                string sku = RecipeSupport.NormalizeKey(Table.Get(row, "sku"));
                if (sku.Length == 0)
                {
                    invalidInventory++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "inventory", "missing-sku", string.Empty));
                    continue;
                }

                string onHandText = Trim(Table.Get(row, "onHand"));
                if (!int.TryParse(onHandText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int onHand) || onHand < 0)
                {
                    invalidInventory++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "inventory", "invalid-on-hand", onHandText));
                    continue;
                }

                if (!seenSkus.Add(sku))
                {
                    invalidInventory++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "inventory", "duplicate-sku", sku));
                    continue;
                }

                inventoryEntries.Add(new InventoryEntry(sku, onHand, onHand <= lowStockThreshold));
            }

            inventoryEntries.Sort(CompareInventory);
            List<IReadOnlyDictionary<string, object?>> inventoryRows = new List<IReadOnlyDictionary<string, object?>>();
            long lowStockItems = 0;
            for (int index = 0; index < inventoryEntries.Count; index++)
            {
                InventoryEntry entry = inventoryEntries[index];
                if (entry.LowStock)
                {
                    lowStockItems++;
                }

                Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["sku"] = entry.Sku,
                    ["onHand"] = entry.OnHand,
                    ["lowStock"] = entry.LowStock
                };
                inventoryRows.Add(RecipeSupport.CreateRow(inventoryOutput.Columns, values));
            }

            string? watermark = newestDate.HasValue
                ? newestDate.Value.ToString("O", CultureInfo.InvariantCulture)
                : context.SinceUtc;
            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["currencyCount"] = currencies.Count,
                ["invalidInventory"] = invalidInventory,
                ["invalidSales"] = invalidSales,
                ["inventoryItems"] = inventoryEntries.Count,
                ["lowStockItems"] = lowStockItems,
                ["rolledUpRows"] = salesRows.Count,
                ["skippedSales"] = skippedSales,
                ["totalInventory"] = inventory.Count,
                ["totalSales"] = sales.Count,
                ["totalUnits"] = totalUnits,
                ["validSales"] = validSales
            };
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
            {
                [salesOutput.Id] = salesRows,
                [inventoryOutput.Id] = inventoryRows,
                [totalsOutput.Id] = currencyRows,
                [quarantineOutput.Id] = quarantineRows
            };
            return Task.FromResult(new RecipeExecutionResult(outputs, counts, watermark));
        }

        private static int CompareAggregates(SaleAggregate left, SaleAggregate right)
        {
            int monthComparison = string.CompareOrdinal(left.Month, right.Month);
            if (monthComparison != 0)
            {
                return monthComparison;
            }

            int skuComparison = string.CompareOrdinal(left.Sku, right.Sku);
            if (skuComparison != 0)
            {
                return skuComparison;
            }

            return string.CompareOrdinal(left.Currency, right.Currency);
        }

        private static int CompareInventory(InventoryEntry left, InventoryEntry right)
        {
            return string.CompareOrdinal(left.Sku, right.Sku);
        }

        private static bool IsCurrency(string currency)
        {
            if (currency.Length != 3)
            {
                return false;
            }

            for (int index = 0; index < currency.Length; index++)
            {
                char character = currency[index];
                if (character < 'A' || character > 'Z')
                {
                    return false;
                }
            }

            return true;
        }

        private static IReadOnlyDictionary<string, object?> QuarantineRow(
            RecipeOutput output,
            int rowNumber,
            string source,
            string reason,
            string value)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["rowNumber"] = rowNumber,
                ["source"] = source,
                ["reason"] = reason,
                ["value"] = value
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static string Trim(string? value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return value.Trim();
        }

        private sealed class InventoryEntry
        {
            public InventoryEntry(string sku, int onHand, bool lowStock)
            {
                Sku = sku;
                OnHand = onHand;
                LowStock = lowStock;
            }

            public bool LowStock { get; }

            public int OnHand { get; }

            public string Sku { get; }
        }

        private sealed class SaleAggregate
        {
            public string Currency { get; set; } = string.Empty;

            public string Month { get; set; } = string.Empty;

            public decimal Revenue { get; set; }

            public string Sku { get; set; } = string.Empty;

            public long Units { get; set; }
        }
    }
}
