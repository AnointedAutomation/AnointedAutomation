// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Reporting;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Rolls sales up by month, SKU and currency, compares inventory with a low-stock threshold and supports an
    /// incremental run filtered by the previous successful watermark.
    /// </summary>
    public sealed class MonthlySalesInventoryRollupRecipe : IRecipe
    {
        private const string InventoryInputId = "inventoryInput";
        private const string InventoryOutputId = "inventory";
        private const string MonthColumn = "month";
        private const string QuantityColumn = "quantity";
        private const string RevenueColumn = "revenue";
        private const string SalesSource = "sales";
        private const string UnitsSoldColumn = "unitsSold";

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
            Table sales = RecipeSupport.RequireInput(context, SalesSource);
            Table inventory = RecipeSupport.RequireInput(context, InventoryInputId);
            RecipeSupport.RequireColumns(sales, SalesSource, "saleId", "saleDate", RecipeSupport.SkuColumn, RecipeSupport.CurrencyColumn, QuantityColumn, "unitPrice");
            RecipeSupport.RequireColumns(inventory, InventoryInputId, RecipeSupport.SkuColumn, "onHand");
            RollupState state = new RollupState(
                RecipeSupport.RequireOutput(context, "salesBySku"),
                RecipeSupport.RequireOutput(context, InventoryOutputId),
                RecipeSupport.RequireOutput(context, "currencyTotals"),
                RecipeSupport.RequireOutput(context, "quarantine"),
                context.Parameters.GetInt("lowStockThreshold"))
            {
                SinceUtc = context.SinceUtc,
                Incremental = context.IsIncremental
            };
            state.ReadSince();
            if (state.Incremental && context.ProcessedKeys.TryGetValue(SalesSource, out IReadOnlyList<string>? priorProcessed))
            {
                foreach (string saleId in priorProcessed)
                {
                    state.ProcessedSaleIds.Add(saleId);
                    state.PriorProcessedSaleIds.Add(saleId);
                }
            }

            ReadSales(sales, state, cancellationToken);
            state.SalesRows = BuildSalesRows(state);
            state.CurrencyRows = BuildCurrencyRows(state);
            ReadInventory(inventory, state, cancellationToken);
            List<IReadOnlyDictionary<string, object?>> inventoryRows = BuildInventoryRows(state, out long lowStockItems);
            string? watermark = ComputeWatermark(state, context);
            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["currencyCount"] = state.CurrencyRows.Count,
                ["invalidInventory"] = state.InvalidInventory,
                ["invalidSales"] = state.InvalidSales,
                ["inventoryItems"] = state.InventoryEntries.Count,
                ["lowStockItems"] = lowStockItems,
                ["rolledUpRows"] = state.SalesRows.Count,
                ["skippedSales"] = state.SkippedSales,
                ["totalInventory"] = inventory.Count,
                ["totalSales"] = sales.Count,
                ["totalUnits"] = state.TotalUnits,
                ["validSales"] = state.ValidSales
            };
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
            {
                [state.SalesOutput.Id] = state.SalesRows,
                [state.InventoryOutput.Id] = inventoryRows,
                [state.CurrencyOutput.Id] = state.CurrencyRows,
                [state.QuarantineOutput.Id] = state.QuarantineRows
            };
            Dictionary<string, IReadOnlyList<string>> processedKeys = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
            {
                [SalesSource] = new List<string>(state.ProcessedSaleIds)
            };
            return Task.FromResult(new RecipeExecutionResult(outputs, counts, watermark, processedKeys));
        }

        private static List<IReadOnlyDictionary<string, object?>> BuildCurrencyRows(RollupState state)
        {
            List<IReadOnlyDictionary<string, object?>> currencyRows = new List<IReadOnlyDictionary<string, object?>>();
            List<string> currencies = new List<string>(state.CurrencyTotals.Keys);
            currencies.Sort(StringComparer.Ordinal);
            for (int index = 0; index < currencies.Count; index++)
            {
                string currency = currencies[index];
                Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    [RecipeSupport.CurrencyColumn] = currency,
                    [RevenueColumn] = RecipeSupport.FormatMoney(state.CurrencyTotals[currency])
                };
                currencyRows.Add(RecipeSupport.CreateRow(state.CurrencyOutput.Columns, values));
            }

            return currencyRows;
        }

        private static List<IReadOnlyDictionary<string, object?>> BuildInventoryRows(RollupState state, out long lowStockItems)
        {
            state.InventoryEntries.Sort(CompareInventory);
            List<IReadOnlyDictionary<string, object?>> inventoryRows = new List<IReadOnlyDictionary<string, object?>>();
            lowStockItems = 0;
            for (int index = 0; index < state.InventoryEntries.Count; index++)
            {
                InventoryEntry entry = state.InventoryEntries[index];
                if (entry.LowStock)
                {
                    lowStockItems++;
                }

                Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    [RecipeSupport.SkuColumn] = entry.Sku,
                    ["onHand"] = entry.OnHand,
                    ["lowStock"] = entry.LowStock
                };
                inventoryRows.Add(RecipeSupport.CreateRow(state.InventoryOutput.Columns, values));
            }

            return inventoryRows;
        }

        private static List<IReadOnlyDictionary<string, object?>> BuildSalesRows(RollupState state)
        {
            ReportDefinition definition = new ReportDefinition(
                new List<string> { MonthColumn, RecipeSupport.SkuColumn, RecipeSupport.CurrencyColumn },
                new List<ReportColumn>
                {
                    ReportColumn.Key(MonthColumn, MonthColumn),
                    ReportColumn.Key(RecipeSupport.SkuColumn, RecipeSupport.SkuColumn),
                    ReportColumn.Key(RecipeSupport.CurrencyColumn, RecipeSupport.CurrencyColumn),
                    ReportColumn.Aggregate(UnitsSoldColumn, AggregateKind.Sum, QuantityColumn),
                    ReportColumn.Aggregate(RevenueColumn, AggregateKind.Sum, RevenueColumn)
                });
            List<IReadOnlyDictionary<string, object?>> saleRows = new List<IReadOnlyDictionary<string, object?>>(state.ValidSaleRows.Count);
            foreach (SaleRow sale in state.ValidSaleRows)
            {
                saleRows.Add(new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    [MonthColumn] = sale.SaleDate.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    [RecipeSupport.SkuColumn] = sale.Sku,
                    [RecipeSupport.CurrencyColumn] = sale.Currency,
                    [QuantityColumn] = sale.Quantity,
                    [RevenueColumn] = sale.Quantity * sale.UnitPrice
                });
            }

            ReportTable report = ReportBuilder.Build(definition, saleRows);
            List<IReadOnlyDictionary<string, object?>> salesRows = new List<IReadOnlyDictionary<string, object?>>(report.Rows.Count);
            for (int index = 0; index < report.Rows.Count; index++)
            {
                IReadOnlyList<object?> row = report.Rows[index];
                Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    [MonthColumn] = RequireListText(row, 0),
                    [RecipeSupport.SkuColumn] = RequireListText(row, 1),
                    [RecipeSupport.CurrencyColumn] = RequireListText(row, 2),
                    [UnitsSoldColumn] = row[3],
                    [RevenueColumn] = RecipeSupport.FormatMoney(Convert.ToDecimal(row[4], CultureInfo.InvariantCulture))
                };
                salesRows.Add(RecipeSupport.CreateRow(state.SalesOutput.Columns, values));
            }

            salesRows.Sort(CompareSalesRows);
            return salesRows;
        }

        private static int CompareInventory(InventoryEntry left, InventoryEntry right)
        {
            return string.CompareOrdinal(left.Sku, right.Sku);
        }

        private static int CompareSalesRows(IReadOnlyDictionary<string, object?> left, IReadOnlyDictionary<string, object?> right)
        {
            int monthComparison = string.CompareOrdinal(RequireText(left, MonthColumn), RequireText(right, MonthColumn));
            if (monthComparison != 0)
            {
                return monthComparison;
            }

            int skuComparison = string.CompareOrdinal(RequireText(left, RecipeSupport.SkuColumn), RequireText(right, RecipeSupport.SkuColumn));
            if (skuComparison != 0)
            {
                return skuComparison;
            }

            return string.CompareOrdinal(
                RequireText(left, RecipeSupport.CurrencyColumn),
                RequireText(right, RecipeSupport.CurrencyColumn));
        }

        private static string? ComputeWatermark(RollupState state, RecipeExecutionContext context)
        {
            DateTimeOffset? previousWatermark = null;
            if (state.Incremental && !string.IsNullOrWhiteSpace(context.SinceUtc) && DateTimeOffset.TryParse(context.SinceUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTimeOffset parsedWatermark))
            {
                previousWatermark = parsedWatermark;
            }

            DateTimeOffset? newestDate = state.NewestDate;
            DateTimeOffset? effectiveWatermark;
            if (newestDate.HasValue)
            {
                if (previousWatermark.HasValue && newestDate.Value < previousWatermark.Value)
                {
                    effectiveWatermark = previousWatermark;
                }
                else
                {
                    effectiveWatermark = newestDate;
                }
            }
            else
            {
                effectiveWatermark = previousWatermark;
            }

            if (effectiveWatermark.HasValue)
            {
                return effectiveWatermark.Value.ToString("O", CultureInfo.InvariantCulture);
            }

            return context.SinceUtc;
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

        private static void ReadInventory(Table inventory, RollupState state, CancellationToken cancellationToken)
        {
            for (int index = 0; index < inventory.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IReadOnlyDictionary<string, string?> row = inventory.Rows[index];
                if (!TryReadInventoryRow(row, state, out InventoryEntry? entry, out string reason, out string value))
                {
                    state.InvalidInventory++;
                    state.QuarantineRows.Add(QuarantineRow(state.QuarantineOutput, index + 1, InventoryInputId, reason, value));
                    continue;
                }

                state.InventoryEntries.Add(entry!);
            }
        }

        private static void ReadSales(Table sales, RollupState state, CancellationToken cancellationToken)
        {
            for (int index = 0; index < sales.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IReadOnlyDictionary<string, string?> row = sales.Rows[index];
                if (!TryReadSalesRow(row, out SaleRow? parsed, out string reason, out string value))
                {
                    state.InvalidSales++;
                    state.QuarantineRows.Add(QuarantineRow(state.QuarantineOutput, index + 1, SalesSource, reason, value));
                    continue;
                }

                SaleRow sale = parsed!;
                if (state.Incremental && state.PriorProcessedSaleIds.Contains(sale.SaleId))
                {
                    state.SkippedSales++;
                    continue;
                }

                if (!state.SeenSaleIds.Add(sale.SaleId))
                {
                    state.InvalidSales++;
                    state.QuarantineRows.Add(QuarantineRow(
                        state.QuarantineOutput,
                        index + 1,
                        SalesSource,
                        "duplicate-sale-id",
                        sale.SaleId));
                    continue;
                }

                if (!state.NewestDate.HasValue || sale.SaleDate > state.NewestDate.Value)
                {
                    state.NewestDate = sale.SaleDate;
                }

                state.AddSale(sale);
                state.ValidSaleRows.Add(sale);
                state.ProcessedSaleIds.Add(sale.SaleId);
            }
        }

        private static string RequireListText(IReadOnlyList<object?> row, int index)
        {
            if (index < 0 || index >= row.Count || row[index] == null)
            {
                throw new RecipeInputException("The rollup row is missing value " + index + ".");
            }

            return Convert.ToString(row[index], CultureInfo.InvariantCulture)!;
        }

        private static string RequireText(IReadOnlyDictionary<string, object?> row, string key)
        {
            if (!row.TryGetValue(key, out object? value) || value == null)
            {
                throw new RecipeInputException("The rollup row is missing '" + key + "'.");
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture)!;
        }

        private static string Trim(string? value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return value.Trim();
        }

        private static bool TryReadInventoryRow(
            IReadOnlyDictionary<string, string?> row,
            RollupState state,
            out InventoryEntry? entry,
            out string reason,
            out string value)
        {
            entry = null;
            string sku = RecipeSupport.NormalizeKey(Table.Get(row, RecipeSupport.SkuColumn));
            if (sku.Length == 0)
            {
                reason = "missing-sku";
                value = string.Empty;
                return false;
            }

            string onHandText = Trim(Table.Get(row, "onHand"));
            if (!int.TryParse(onHandText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int onHand) || onHand < 0)
            {
                reason = "invalid-on-hand";
                value = onHandText;
                return false;
            }

            if (!state.SeenSkus.Add(sku))
            {
                reason = "duplicate-sku";
                value = sku;
                return false;
            }

            entry = new InventoryEntry(sku, onHand, onHand <= state.LowStockThreshold);
            reason = string.Empty;
            value = string.Empty;
            return true;
        }

        private static bool TryReadSalesRow(
            IReadOnlyDictionary<string, string?> row,
            out SaleRow? parsed,
            out string reason,
            out string value)
        {
            parsed = null;
            string saleId = RecipeSupport.NormalizeKey(Table.Get(row, "saleId"));
            if (saleId.Length == 0)
            {
                reason = "missing-sale-id";
                value = string.Empty;
                return false;
            }

            string saleDateText = Trim(Table.Get(row, "saleDate"));
            if (!DateTimeOffset.TryParse(saleDateText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTimeOffset saleDate))
            {
                reason = "invalid-date";
                value = saleDateText;
                return false;
            }

            string sku = RecipeSupport.NormalizeKey(Table.Get(row, RecipeSupport.SkuColumn));
            if (sku.Length == 0)
            {
                reason = "missing-sku";
                value = saleDateText;
                return false;
            }

            string currency = RecipeSupport.NormalizeKey(Table.Get(row, RecipeSupport.CurrencyColumn));
            if (!RecipeSupport.IsCurrency(currency))
            {
                reason = "invalid-currency";
                value = currency;
                return false;
            }

            string quantityText = Trim(Table.Get(row, QuantityColumn));
            if (!int.TryParse(quantityText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int quantity) || quantity <= 0)
            {
                reason = "invalid-quantity";
                value = quantityText;
                return false;
            }

            string priceText = Trim(Table.Get(row, "unitPrice"));
            if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal unitPrice) || unitPrice < 0m)
            {
                reason = "invalid-price";
                value = priceText;
                return false;
            }

            parsed = new SaleRow(saleId, saleDate, sku, currency, quantity, unitPrice);
            reason = string.Empty;
            value = string.Empty;
            return true;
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

        private sealed class RollupState
        {
            public RollupState(
                RecipeOutput salesOutput,
                RecipeOutput inventoryOutput,
                RecipeOutput currencyOutput,
                RecipeOutput quarantineOutput,
                int lowStockThreshold)
            {
                SalesOutput = salesOutput;
                InventoryOutput = inventoryOutput;
                CurrencyOutput = currencyOutput;
                QuarantineOutput = quarantineOutput;
                LowStockThreshold = lowStockThreshold;
            }

            public Dictionary<string, SaleAggregate> Aggregates { get; } = new Dictionary<string, SaleAggregate>(StringComparer.Ordinal);

            public RecipeOutput CurrencyOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> CurrencyRows { get; set; } = new List<IReadOnlyDictionary<string, object?>>();

            public Dictionary<string, decimal> CurrencyTotals { get; } = new Dictionary<string, decimal>(StringComparer.Ordinal);


            public bool Incremental { get; set; }

            public long InvalidInventory { get; set; }

            public long InvalidSales { get; set; }

            public List<InventoryEntry> InventoryEntries { get; } = new List<InventoryEntry>();

            public RecipeOutput InventoryOutput { get; }

            public int LowStockThreshold { get; }

            public DateTimeOffset? NewestDate { get; set; }

            public HashSet<string> PriorProcessedSaleIds { get; } = new HashSet<string>(StringComparer.Ordinal);

            public HashSet<string> ProcessedSaleIds { get; } = new HashSet<string>(StringComparer.Ordinal);

            public RecipeOutput QuarantineOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> QuarantineRows { get; } = new List<IReadOnlyDictionary<string, object?>>();

            public RecipeOutput SalesOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> SalesRows { get; set; } = new List<IReadOnlyDictionary<string, object?>>();

            public HashSet<string> SeenSaleIds { get; } = new HashSet<string>(StringComparer.Ordinal);

            public HashSet<string> SeenSkus { get; } = new HashSet<string>(StringComparer.Ordinal);


            public string? SinceUtc { get; set; }

            public long SkippedSales { get; set; }

            public long TotalUnits { get; set; }

            public List<SaleRow> ValidSaleRows { get; } = new List<SaleRow>();

            public long ValidSales { get; set; }

            public void AddSale(SaleRow sale)
            {
                ValidSales++;
                TotalUnits += sale.Quantity;
                string month = sale.SaleDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                string key = month + "\u001F" + sale.Sku + "\u001F" + sale.Currency;
                if (!Aggregates.TryGetValue(key, out SaleAggregate? aggregate))
                {
                    aggregate = new SaleAggregate
                    {
                        Currency = sale.Currency,
                        Month = month,
                        Sku = sale.Sku
                    };
                    Aggregates[key] = aggregate;
                }

                aggregate.Units += sale.Quantity;
                decimal revenue = sale.Quantity * sale.UnitPrice;
                aggregate.Revenue += revenue;
                if (!CurrencyTotals.TryGetValue(sale.Currency, out decimal existing))
                {
                    existing = 0m;
                }

                CurrencyTotals[sale.Currency] = existing + revenue;
            }

            public void ReadSince()
            {
                if (!Incremental || string.IsNullOrWhiteSpace(SinceUtc))
                {
                    return;
                }

                if (!DateTimeOffset.TryParse(SinceUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTimeOffset _))
                {
                    throw new RecipeInputException("The incremental watermark '" + SinceUtc + "' is not a valid timestamp.");
                }

                // Validate the watermark format; the value is not otherwise needed.
            }
        }

        private sealed class SaleAggregate
        {
            public string Currency { get; set; } = string.Empty;

            public string Month { get; set; } = string.Empty;

            public decimal Revenue { get; set; }

            public string Sku { get; set; } = string.Empty;

            public long Units { get; set; }
        }

        private sealed class SaleRow
        {
            public SaleRow(string saleId, DateTimeOffset saleDate, string sku, string currency, int quantity, decimal unitPrice)
            {
                SaleId = saleId;
                SaleDate = saleDate;
                Sku = sku;
                Currency = currency;
                Quantity = quantity;
                UnitPrice = unitPrice;
            }

            public string Currency { get; }

            public int Quantity { get; }

            public DateTimeOffset SaleDate { get; }

            public string SaleId { get; }

            public string Sku { get; }

            public decimal UnitPrice { get; }
        }
    }
}
