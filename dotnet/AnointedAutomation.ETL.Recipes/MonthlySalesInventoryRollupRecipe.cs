// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Rolls sales and stock up by product and month from two or more sales channels. Channel SKUs are mapped to one
    /// product key through the lookup table, refunds are reported separately, low stock and stock disagreements are
    /// flagged, products missing from a channel are flagged, and incremental runs use an overlap window with seen
    /// order keys so a late order in an already reported month is picked up without double counting.
    /// </summary>
    public sealed class MonthlySalesInventoryRollupRecipe : IRecipe
    {

        private const string AggregateSeparator = "\u001F";

        private const string ChannelColumn = "channel";

        private const string ChannelSeparator = "\u001F";

        private const string DateColumn = "asOfDate";

        private const string FlagsOutputId = "flags";

        private const string InventoryColumn = "onHand";

        private const string OrderIdColumn = "orderId";

        private const string OrderTypeColumn = "orderType";

        private const string PeriodAll = "*";

        private const string PeriodColumn = "period";

        private const string PeriodFormat = "yyyy-MM";

        private const string ProductKeyColumn = "productKey";

        private const string QuantityColumn = "quantity";

        private const string QuarantineOutputId = "quarantine";

        private const string RefundType = "refund";

        private const string RollupOutputId = "rollup";

        private const string SalesInputPrefix = "sales-";

        private const string SaleType = "sale";

        private const string SkuColumn = "sku";

        private const string SkuMapInputId = "sku-map";

        private const string StockInputPrefix = "stock-";

        private const string StockOutputId = "stock";

        private const string UnitPriceColumn = "unitPrice";

        private static readonly INormalizer LowerNormalizer = new CaseNormalizer(CaseMode.Lower);

        private static readonly INormalizer TrimNormalizer = new TrimNormalizer();

        private static readonly INormalizer UpperNormalizer = new CaseNormalizer(CaseMode.Upper);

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
        /// <param name="context">The inputs, parameters, prior incremental state and optional watermark.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <returns>The output rows, exact counts, watermark and next incremental state.</returns>
        public Task<RecipeExecutionResult> ExecuteAsync(RecipeExecutionContext context, CancellationToken cancellationToken)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            cancellationToken.ThrowIfCancellationRequested();
            RecipeOutput rollupOutput = RecipeSupport.RequireOutput(context, RollupOutputId);
            RecipeOutput stockOutput = RecipeSupport.RequireOutput(context, StockOutputId);
            RecipeOutput flagsOutput = RecipeSupport.RequireOutput(context, FlagsOutputId);
            RecipeOutput quarantineOutput = RecipeSupport.RequireOutput(context, QuarantineOutputId);
            int lowStockThreshold = context.Parameters.GetInt("lowStockThreshold");
            int overlapDays = context.Parameters.GetInt("overlapDays");
            ValidateThresholds(lowStockThreshold, overlapDays);
            List<string> channels = ResolveChannels(context);
            Dictionary<string, string> skuMap = LoadSkuMap(context);
            RollupState state = CreateState(context, lowStockThreshold);
            DateTimeOffset? cutoff = ResolveCutoff(context, overlapDays);
            for (int index = 0; index < channels.Count; index++)
            {
                string channel = channels[index];
                ReadSales(context, channel, state, skuMap, cutoff);
                ReadStock(context, channel, state, skuMap);
            }

            state.BuildFlags(channels);
            if (!state.Watermark.HasValue)
            {
                throw new RecipeInputException("The recipe found no valid sales rows and cannot determine an incremental watermark.");
            }

            List<IReadOnlyDictionary<string, object?>> rollupRows = state.BuildRollupRows(rollupOutput.Columns);
            List<IReadOnlyDictionary<string, object?>> stockRows = state.BuildStockRows(stockOutput.Columns);
            List<IReadOnlyDictionary<string, object?>> flagRows = state.BuildFlagRows(flagsOutput.Columns);
            List<IReadOnlyDictionary<string, object?>> quarantineRows = state.BuildQuarantineRows(quarantineOutput.Columns);
            Dictionary<string, long> counts = state.BuildCounts(rollupRows.Count, stockRows.Count, flagRows.Count, quarantineRows.Count);
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
            {
                [rollupOutput.Id] = rollupRows,
                [stockOutput.Id] = stockRows,
                [flagsOutput.Id] = flagRows,
                [quarantineOutput.Id] = quarantineRows
            };
            string watermark = state.Watermark.Value.ToString("O", CultureInfo.InvariantCulture);
            return Task.FromResult(new RecipeExecutionResult(outputs, counts, watermark, state.ToJson(watermark)));
        }

        private static List<string> CollectSalesChannels(RecipeExecutionContext context)
        {
            List<string> channels = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string inputId in context.Inputs.Keys)
            {
                if (!inputId.StartsWith(SalesInputPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string channel = NormalizeChannel(inputId.Substring(SalesInputPrefix.Length));
                if (channel.Length == 0)
                {
                    throw new RecipeInputException("The input id '" + inputId + "' has no channel name.");
                }

                if (!seen.Add(channel))
                {
                    throw new RecipeInputException("The sales channel '" + channel + "' appears more than once.");
                }

                channels.Add(channel);
            }

            return channels;
        }

        private static RollupState CreateState(RecipeExecutionContext context, int lowStockThreshold)
        {
            RollupState state = new RollupState(lowStockThreshold);
            if (context.IsIncremental && !string.IsNullOrWhiteSpace(context.PriorStateJson))
            {
                state.LoadState(context.PriorStateJson);
            }

            return state;
        }

        private static string FieldText(IReadOnlyDictionary<string, string?> row, string column)
        {
            string? value = Table.Get(row, column);
            if (value == null)
            {
                return string.Empty;
            }

            return value;
        }

        private static Dictionary<string, string> LoadSkuMap(RecipeExecutionContext context)
        {
            Table map = RecipeSupport.RequireInput(context, SkuMapInputId);
            RecipeSupport.RequireColumns(map, SkuMapInputId, ChannelColumn, SkuColumn, ProductKeyColumn);
            Dictionary<string, string> mappings = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int index = 0; index < map.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = map.Rows[index];
                string channel = NormalizeChannel(Table.Get(row, ChannelColumn));
                string sku = NormalizeKey(Table.Get(row, SkuColumn));
                string productKey = NormalizeKey(Table.Get(row, ProductKeyColumn));
                if (channel.Length == 0 || sku.Length == 0 || productKey.Length == 0)
                {
                    throw new RecipeInputException("The input '" + SkuMapInputId + "' row " + (index + 1) + " must declare channel, sku and productKey.");
                }

                string key = channel + ChannelSeparator + sku;
                if (mappings.ContainsKey(key))
                {
                    throw new RecipeInputException("The input '" + SkuMapInputId + "' maps channel '" + channel + "' sku '" + sku + "' more than once.");
                }

                mappings[key] = productKey;
            }

            return mappings;
        }

        private static string MapProductKey(Dictionary<string, string> skuMap, string channel, string sku)
        {
            string key = channel + ChannelSeparator + sku;
            if (skuMap.TryGetValue(key, out string? mapped))
            {
                return mapped;
            }

            return sku;
        }

        private static string NormalizeChannel(string? value)
        {
            string trimmed = Trim(value);
            string? normalized = LowerNormalizer.Normalize(trimmed);
            if (normalized == null)
            {
                return string.Empty;
            }

            return normalized;
        }

        private static string NormalizeKey(string? value)
        {
            string trimmed = Trim(value);
            string? normalized = UpperNormalizer.Normalize(trimmed);
            if (normalized == null)
            {
                return string.Empty;
            }

            return normalized;
        }

        private static void ReadSales(
            RecipeExecutionContext context,
            string channel,
            RollupState state,
            Dictionary<string, string> skuMap,
            DateTimeOffset? cutoff)
        {
            string inputId = SalesInputPrefix + channel;
            Table sales = RecipeSupport.RequireInput(context, inputId);
            RecipeSupport.RequireColumns(sales, inputId, OrderIdColumn, "orderDate", SkuColumn, QuantityColumn, UnitPriceColumn, OrderTypeColumn);
            for (int index = 0; index < sales.Count; index++)
            {
                int rowNumber = index + 1;
                IReadOnlyDictionary<string, string?> row = sales.Rows[index];
                string orderId = NormalizeKey(Table.Get(row, OrderIdColumn));
                string dateText = FieldText(row, "orderDate");
                string sku = NormalizeKey(Table.Get(row, SkuColumn));
                string quantityText = FieldText(row, QuantityColumn);
                string priceText = FieldText(row, UnitPriceColumn);
                string orderType = NormalizeChannel(Table.Get(row, OrderTypeColumn));
                state.TotalSalesRows++;
                string? invalidReason = ValidateSaleRow(orderId, dateText, sku, quantityText, priceText, orderType, out DateTimeOffset orderDate, out int quantity, out decimal unitPrice, out string invalidValue);
                if (invalidReason != null)
                {
                    state.Quarantines.Add(new QuarantineEntry(rowNumber, inputId, invalidReason, invalidValue));
                    state.InvalidSales++;
                    continue;
                }

                state.ObserveDate(orderDate);
                state.ValidSales++;
                if (cutoff.HasValue && orderDate < cutoff.Value)
                {
                    state.SkippedOutsideWindow++;
                    continue;
                }

                string orderKey = channel + ChannelSeparator + orderId;
                if (!state.SeenOrders.Add(orderKey))
                {
                    state.DuplicateOrders++;
                    continue;
                }

                string productKey = MapProductKey(skuMap, channel, sku);
                state.RecordSalesProduct(channel, productKey);
                state.AddSale(productKey, orderDate, orderType, quantity, unitPrice);
            }
        }

        private static void ReadStock(
            RecipeExecutionContext context,
            string channel,
            RollupState state,
            Dictionary<string, string> skuMap)
        {
            string inputId = StockInputPrefix + channel;
            Table stock = RecipeSupport.RequireInput(context, inputId);
            RecipeSupport.RequireColumns(stock, inputId, SkuColumn, InventoryColumn, DateColumn);
            for (int index = 0; index < stock.Count; index++)
            {
                int rowNumber = index + 1;
                IReadOnlyDictionary<string, string?> row = stock.Rows[index];
                string sku = NormalizeKey(Table.Get(row, SkuColumn));
                string onHandText = FieldText(row, InventoryColumn);
                string dateText = FieldText(row, DateColumn);
                state.TotalStockRows++;
                string? invalidReason = ValidateStockRow(sku, onHandText, dateText, out DateTimeOffset asOfDate, out int onHand, out string invalidValue);
                if (invalidReason != null)
                {
                    state.Quarantines.Add(new QuarantineEntry(rowNumber, inputId, invalidReason, invalidValue));
                    state.InvalidStock++;
                    continue;
                }

                string productKey = MapProductKey(skuMap, channel, sku);
                string period = asOfDate.UtcDateTime.ToString(PeriodFormat, CultureInfo.InvariantCulture);
                string stockKey = period + AggregateSeparator + productKey + AggregateSeparator + channel;
                if (state.StockKeys.Contains(stockKey))
                {
                    state.Quarantines.Add(new QuarantineEntry(rowNumber, inputId, "duplicate-stock", sku));
                    state.DuplicateStock++;
                    continue;
                }

                state.StockKeys.Add(stockKey);
                state.RecordStockProduct(channel, productKey);
                state.StockEntries.Add(new StockEntry(period, productKey, channel, onHand, onHand <= state.LowStockThreshold));
            }
        }

        private static List<string> ResolveChannels(RecipeExecutionContext context)
        {
            List<string> channels = CollectSalesChannels(context);
            channels.Sort(StringComparer.Ordinal);
            if (channels.Count < 2)
            {
                throw new RecipeInputException("The recipe needs at least two sales channel inputs named 'sales-<channel>'.");
            }

            foreach (string inputId in context.Inputs.Keys)
            {
                if (!inputId.StartsWith(StockInputPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string channel = NormalizeChannel(inputId.Substring(StockInputPrefix.Length));
                if (!channels.Contains(channel))
                {
                    throw new RecipeInputException("The stock input '" + inputId + "' has no matching sales input 'sales-" + channel + "'.");
                }
            }

            for (int index = 0; index < channels.Count; index++)
            {
                string channel = channels[index];
                if (!context.Inputs.ContainsKey(StockInputPrefix + channel))
                {
                    throw new RecipeInputException("The sales channel '" + channel + "' needs a matching stock input 'stock-" + channel + "'.");
                }
            }

            return channels;
        }

        private static DateTimeOffset? ResolveCutoff(RecipeExecutionContext context, int overlapDays)
        {
            if (!context.IsIncremental)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(context.SinceUtc))
            {
                throw new RecipeStateException("An incremental run needs a saved watermark.");
            }

            if (!DateTimeOffset.TryParse(context.SinceUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTimeOffset since))
            {
                throw new RecipeStateException("The saved watermark is not a valid timestamp.");
            }

            return since.AddDays(-overlapDays);
        }

        private static string Trim(string? value)
        {
            string? trimmed = TrimNormalizer.Normalize(value);
            if (trimmed == null)
            {
                return string.Empty;
            }

            return trimmed;
        }

        private static string? ValidateOrderIdentity(string orderId, string dateText, string sku, out DateTimeOffset orderDate, out string invalidValue)
        {
            orderDate = default(DateTimeOffset);
            invalidValue = string.Empty;
            if (orderId.Length == 0)
            {
                invalidValue = orderId;
                return "missing-order-id";
            }

            if (string.IsNullOrWhiteSpace(dateText))
            {
                invalidValue = dateText;
                return "missing-order-date";
            }

            if (!DateTimeOffset.TryParse(dateText.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out orderDate))
            {
                invalidValue = dateText;
                return "invalid-order-date";
            }

            if (sku.Length == 0)
            {
                invalidValue = sku;
                return "missing-sku";
            }

            return null;
        }

        private static string? ValidateSaleAmounts(string quantityText, string priceText, string orderType, out int quantity, out decimal unitPrice, out string invalidValue)
        {
            quantity = 0;
            unitPrice = 0m;
            invalidValue = string.Empty;
            if (!int.TryParse(quantityText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out quantity) || quantity <= 0)
            {
                invalidValue = quantityText;
                return "invalid-quantity";
            }

            if (!decimal.TryParse(priceText.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out unitPrice) || unitPrice < 0m)
            {
                invalidValue = priceText;
                return "invalid-price";
            }

            if (!string.Equals(orderType, SaleType, StringComparison.Ordinal) && !string.Equals(orderType, RefundType, StringComparison.Ordinal))
            {
                invalidValue = orderType;
                return "invalid-order-type";
            }

            return null;
        }

        private static string? ValidateSaleRow(
            string orderId,
            string dateText,
            string sku,
            string quantityText,
            string priceText,
            string orderType,
            out DateTimeOffset orderDate,
            out int quantity,
            out decimal unitPrice,
            out string invalidValue)
        {
            quantity = 0;
            unitPrice = 0m;
            string? reason = ValidateOrderIdentity(orderId, dateText, sku, out orderDate, out invalidValue);
            if (reason != null)
            {
                return reason;
            }

            return ValidateSaleAmounts(quantityText, priceText, orderType, out quantity, out unitPrice, out invalidValue);
        }

        private static string? ValidateStockRow(
            string sku,
            string onHandText,
            string dateText,
            out DateTimeOffset asOfDate,
            out int onHand,
            out string invalidValue)
        {
            asOfDate = default(DateTimeOffset);
            onHand = 0;
            invalidValue = string.Empty;
            if (sku.Length == 0)
            {
                invalidValue = sku;
                return "missing-sku";
            }

            if (string.IsNullOrWhiteSpace(dateText))
            {
                invalidValue = dateText;
                return "missing-stock-date";
            }

            if (!DateTimeOffset.TryParse(dateText.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out asOfDate))
            {
                invalidValue = dateText;
                return "invalid-stock-date";
            }

            if (!int.TryParse(onHandText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out onHand) || onHand < 0)
            {
                invalidValue = onHandText;
                return "invalid-on-hand";
            }

            return null;
        }

        private static void ValidateThresholds(int lowStockThreshold, int overlapDays)
        {
            if (lowStockThreshold < 0)
            {
                throw new RecipeInputException("The parameter 'lowStockThreshold' must not be negative.");
            }

            if (overlapDays < 0)
            {
                throw new RecipeInputException("The parameter 'overlapDays' must not be negative.");
            }
        }

        private sealed class FlagEntry
        {
            public FlagEntry(string flagType, string period, string productKey, string channel, string detail)
            {
                FlagType = flagType;
                Period = period;
                ProductKey = productKey;
                Channel = channel;
                Detail = detail;
            }

            public string Channel { get; }

            public string Detail { get; }

            public string FlagType { get; }

            public string Period { get; }

            public string ProductKey { get; }
        }

        private sealed class QuarantineEntry
        {
            public QuarantineEntry(int rowNumber, string source, string reason, string value)
            {
                RowNumber = rowNumber;
                Source = source;
                Reason = reason;
                Value = value;
            }

            public string Reason { get; }

            public int RowNumber { get; }

            public string Source { get; }

            public string Value { get; }
        }

        private sealed class RollupState
        {

            public RollupState(int lowStockThreshold)
            {
                LowStockThreshold = lowStockThreshold;
            }

            public Dictionary<string, SaleAggregate> Aggregates { get; } = new Dictionary<string, SaleAggregate>(StringComparer.Ordinal);

            public long DuplicateOrders { get; set; }

            public long DuplicateStock { get; set; }

            public List<FlagEntry> Flags { get; } = new List<FlagEntry>();

            public long InvalidSales { get; set; }

            public long InvalidStock { get; set; }

            public int LowStockThreshold { get; }

            public List<QuarantineEntry> Quarantines { get; } = new List<QuarantineEntry>();

            public Dictionary<string, HashSet<string>> SalesProductsByChannel { get; } = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            public HashSet<string> SeenOrders { get; } = new HashSet<string>(StringComparer.Ordinal);

            public long SkippedOutsideWindow { get; set; }

            public List<StockEntry> StockEntries { get; } = new List<StockEntry>();

            public HashSet<string> StockKeys { get; } = new HashSet<string>(StringComparer.Ordinal);

            public Dictionary<string, HashSet<string>> StockProductsByChannel { get; } = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

            public long TotalSalesRows { get; set; }

            public long TotalStockRows { get; set; }

            public long ValidSales { get; set; }

            public DateTimeOffset? Watermark { get; private set; }

            public void AddSale(string productKey, DateTimeOffset orderDate, string orderType, int quantity, decimal unitPrice)
            {
                string period = orderDate.UtcDateTime.ToString(PeriodFormat, CultureInfo.InvariantCulture);
                string key = period + AggregateSeparator + productKey;
                if (!Aggregates.TryGetValue(key, out SaleAggregate? aggregate))
                {
                    aggregate = new SaleAggregate();
                    Aggregates[key] = aggregate;
                }

                decimal amount = quantity * unitPrice;
                if (string.Equals(orderType, RefundType, StringComparison.Ordinal))
                {
                    aggregate.RefundUnits += quantity;
                    aggregate.Refunds += amount;
                }
                else
                {
                    aggregate.UnitsSold += quantity;
                    aggregate.Revenue += amount;
                }
            }

            public Dictionary<string, long> BuildCounts(int rollupRows, int stockRows, int flagRows, int quarantineRows)
            {
                long lowStockItems = 0;
                for (int index = 0; index < StockEntries.Count; index++)
                {
                    if (StockEntries[index].LowStock)
                    {
                        lowStockItems++;
                    }
                }

                long missingChannelFlags = 0;
                long stockDisagreementFlags = 0;
                for (int index = 0; index < Flags.Count; index++)
                {
                    if (string.Equals(Flags[index].FlagType, "missing-from-channel", StringComparison.Ordinal))
                    {
                        missingChannelFlags++;
                    }
                    else if (string.Equals(Flags[index].FlagType, "stock-disagreement", StringComparison.Ordinal))
                    {
                        stockDisagreementFlags++;
                    }
                }

                return new Dictionary<string, long>(StringComparer.Ordinal)
                {
                    ["totalSales"] = TotalSalesRows,
                    ["validSales"] = ValidSales,
                    ["invalidSales"] = InvalidSales,
                    ["duplicateOrders"] = DuplicateOrders,
                    ["skippedOutsideWindow"] = SkippedOutsideWindow,
                    ["totalStock"] = TotalStockRows,
                    ["invalidStock"] = InvalidStock,
                    ["duplicateStock"] = DuplicateStock,
                    ["rolledUpRows"] = rollupRows,
                    ["stockRows"] = stockRows,
                    ["lowStockItems"] = lowStockItems,
                    ["flagRows"] = flagRows,
                    ["missingChannelFlags"] = missingChannelFlags,
                    ["stockDisagreementFlags"] = stockDisagreementFlags,
                    ["quarantineRows"] = quarantineRows
                };
            }

            public List<IReadOnlyDictionary<string, object?>> BuildFlagRows(IReadOnlyList<string> columns)
            {
                List<FlagEntry> flags = new List<FlagEntry>(Flags);
                flags.Sort(CompareFlags);
                List<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>(flags.Count);
                for (int index = 0; index < flags.Count; index++)
                {
                    FlagEntry flag = flags[index];
                    Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                    {
                        ["flagType"] = flag.FlagType,
                        [PeriodColumn] = flag.Period,
                        [ProductKeyColumn] = flag.ProductKey,
                        [ChannelColumn] = flag.Channel,
                        ["detail"] = flag.Detail
                    };
                    rows.Add(RecipeSupport.CreateRow(columns, values));
                }

                return rows;
            }

            public void BuildFlags(List<string> channels)
            {
                AddMissingChannelFlags(channels);
                AddStockDisagreementFlags();
            }

            public List<IReadOnlyDictionary<string, object?>> BuildQuarantineRows(IReadOnlyList<string> columns)
            {
                List<QuarantineEntry> entries = new List<QuarantineEntry>(Quarantines);
                entries.Sort(CompareQuarantine);
                List<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>(entries.Count);
                for (int index = 0; index < entries.Count; index++)
                {
                    QuarantineEntry entry = entries[index];
                    Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                    {
                        ["rowNumber"] = entry.RowNumber.ToString(CultureInfo.InvariantCulture),
                        ["source"] = entry.Source,
                        ["reason"] = entry.Reason,
                        ["value"] = entry.Value
                    };
                    rows.Add(RecipeSupport.CreateRow(columns, values));
                }

                return rows;
            }

            public List<IReadOnlyDictionary<string, object?>> BuildRollupRows(IReadOnlyList<string> columns)
            {
                List<string> keys = new List<string>(Aggregates.Keys);
                keys.Sort(CompareAggregateKeys);
                List<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>(keys.Count);
                for (int index = 0; index < keys.Count; index++)
                {
                    string key = keys[index];
                    string[] parts = key.Split(AggregateSeparator);
                    SaleAggregate aggregate = Aggregates[key];
                    Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                    {
                        [PeriodColumn] = parts[0],
                        [ProductKeyColumn] = parts[1],
                        ["unitsSold"] = aggregate.UnitsSold.ToString(CultureInfo.InvariantCulture),
                        ["revenue"] = RecipeSupport.FormatMoney(aggregate.Revenue),
                        ["refundUnits"] = aggregate.RefundUnits.ToString(CultureInfo.InvariantCulture),
                        ["refunds"] = RecipeSupport.FormatMoney(aggregate.Refunds),
                        ["netRevenue"] = RecipeSupport.FormatMoney(aggregate.Revenue - aggregate.Refunds)
                    };
                    rows.Add(RecipeSupport.CreateRow(columns, values));
                }

                return rows;
            }

            public List<IReadOnlyDictionary<string, object?>> BuildStockRows(IReadOnlyList<string> columns)
            {
                List<StockEntry> entries = new List<StockEntry>(StockEntries);
                entries.Sort(CompareStockEntries);
                List<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>(entries.Count);
                for (int index = 0; index < entries.Count; index++)
                {
                    StockEntry entry = entries[index];
                    Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
                    {
                        [PeriodColumn] = entry.Period,
                        [ProductKeyColumn] = entry.ProductKey,
                        [ChannelColumn] = entry.Channel,
                        [InventoryColumn] = entry.OnHand.ToString(CultureInfo.InvariantCulture),
                        ["lowStock"] = entry.LowStock ? "true" : "false"
                    };
                    rows.Add(RecipeSupport.CreateRow(columns, values));
                }

                return rows;
            }

            public void LoadState(string json)
            {
                try
                {
                    JsonNode? node = JsonNode.Parse(json);
                    if (node == null)
                    {
                        throw new RecipeStateException("The saved recipe state is empty.");
                    }

                    JsonObject root = node.AsObject();
                    JsonNode? watermarkNode = root["watermark"];
                    string? watermarkText = null;
                    if (watermarkNode != null)
                    {
                        watermarkText = watermarkNode.GetValue<string>();
                    }
                    if (!string.IsNullOrWhiteSpace(watermarkText))
                    {
                        if (!DateTimeOffset.TryParse(watermarkText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTimeOffset watermark))
                        {
                            throw new RecipeStateException("The saved recipe state watermark is not a valid timestamp.");
                        }

                        Watermark = watermark;
                    }

                    JsonArray? aggregates = root["aggregates"] as JsonArray;
                    if (aggregates != null)
                    {
                        for (int index = 0; index < aggregates.Count; index++)
                        {
                            JsonObject item = aggregates[index]!.AsObject();
                            string period = ItemString(item, PeriodColumn);
                            string productKey = ItemString(item, "productKey");
                            SaleAggregate aggregate = new SaleAggregate
                            {
                                UnitsSold = long.Parse(ItemString(item, "unitsSold"), NumberStyles.Integer, CultureInfo.InvariantCulture),
                                Revenue = decimal.Parse(ItemString(item, "revenue"), NumberStyles.Number, CultureInfo.InvariantCulture),
                                RefundUnits = long.Parse(ItemString(item, "refundUnits"), NumberStyles.Integer, CultureInfo.InvariantCulture),
                                Refunds = decimal.Parse(ItemString(item, "refunds"), NumberStyles.Number, CultureInfo.InvariantCulture)
                            };
                            string key = period + AggregateSeparator + productKey;
                            if (Aggregates.ContainsKey(key))
                            {
                                throw new RecipeStateException("The saved recipe state repeats an aggregate for period '" + period + "' and product '" + productKey + "'.");
                            }

                            Aggregates[key] = aggregate;
                        }
                    }

                    LoadStringSet(root["seenOrders"], SeenOrders);
                    LoadStringSetMap(root["salesProducts"], SalesProductsByChannel);
                    LoadStringSetMap(root["stockProducts"], StockProductsByChannel);
                }
                catch (JsonException exception)
                {
                    LogMessage.Warning("ETL.Recipes.MonthlySalesInventoryRollupRecipe.LoadState: the saved recipe state is malformed.", exception, ("exceptionType", exception.GetType().Name));
                    throw new RecipeStateException("The saved recipe state is malformed: " + exception.Message, exception);
                }
                catch (FormatException exception)
                {
                    LogMessage.Warning("ETL.Recipes.MonthlySalesInventoryRollupRecipe.LoadState: the saved recipe state contains an invalid number.", exception, ("exceptionType", exception.GetType().Name));
                    throw new RecipeStateException("The saved recipe state contains an invalid number: " + exception.Message, exception);
                }
                catch (InvalidOperationException exception)
                {
                    LogMessage.Warning("ETL.Recipes.MonthlySalesInventoryRollupRecipe.LoadState: the saved recipe state is malformed.", exception, ("exceptionType", exception.GetType().Name));
                    throw new RecipeStateException("The saved recipe state is malformed: " + exception.Message, exception);
                }
            }

            public void ObserveDate(DateTimeOffset date)
            {
                if (!Watermark.HasValue || date > Watermark.Value)
                {
                    Watermark = date;
                }
            }

            public void RecordSalesProduct(string channel, string productKey)
            {
                AddProduct(SalesProductsByChannel, channel, productKey);
            }

            public void RecordStockProduct(string channel, string productKey)
            {
                AddProduct(StockProductsByChannel, channel, productKey);
            }

            public string ToJson(string watermark)
            {
                List<string> keys = new List<string>(Aggregates.Keys);
                keys.Sort(StringComparer.Ordinal);
                JsonArray aggregates = new JsonArray();
                for (int index = 0; index < keys.Count; index++)
                {
                    string[] parts = keys[index].Split(AggregateSeparator);
                    SaleAggregate aggregate = Aggregates[keys[index]];
                    JsonObject item = new JsonObject
                    {
                        [PeriodColumn] = parts[0],
                        ["productKey"] = parts[1],
                        ["unitsSold"] = aggregate.UnitsSold.ToString(CultureInfo.InvariantCulture),
                        ["revenue"] = RecipeSupport.FormatMoney(aggregate.Revenue),
                        ["refundUnits"] = aggregate.RefundUnits.ToString(CultureInfo.InvariantCulture),
                        ["refunds"] = RecipeSupport.FormatMoney(aggregate.Refunds)
                    };
                    aggregates.Add(item);
                }

                List<string> seen = new List<string>(SeenOrders);
                seen.Sort(StringComparer.Ordinal);
                JsonArray seenOrders = new JsonArray();
                for (int index = 0; index < seen.Count; index++)
                {
                    seenOrders.Add(seen[index]);
                }

                JsonObject root = new JsonObject
                {
                    ["watermark"] = watermark,
                    ["aggregates"] = aggregates,
                    ["seenOrders"] = seenOrders,
                    ["salesProducts"] = SetMapToJson(SalesProductsByChannel),
                    ["stockProducts"] = SetMapToJson(StockProductsByChannel)
                };
                return root.ToJsonString();
            }

            private void AddMissingChannelFlags(List<string> channels)
            {
                HashSet<string> products = new HashSet<string>(StringComparer.Ordinal);
                for (int index = 0; index < channels.Count; index++)
                {
                    string channel = channels[index];
                    if (SalesProductsByChannel.TryGetValue(channel, out HashSet<string>? salesProducts))
                    {
                        products.UnionWith(salesProducts);
                    }

                    if (StockProductsByChannel.TryGetValue(channel, out HashSet<string>? stockProducts))
                    {
                        products.UnionWith(stockProducts);
                    }
                }

                List<string> sortedProducts = new List<string>(products);
                sortedProducts.Sort(StringComparer.Ordinal);
                for (int productIndex = 0; productIndex < sortedProducts.Count; productIndex++)
                {
                    string productKey = sortedProducts[productIndex];
                    for (int channelIndex = 0; channelIndex < channels.Count; channelIndex++)
                    {
                        string channel = channels[channelIndex];
                        bool hasSales = SalesProductsByChannel.TryGetValue(channel, out HashSet<string>? salesProducts) && salesProducts.Contains(productKey);
                        bool hasStock = StockProductsByChannel.TryGetValue(channel, out HashSet<string>? stockProducts) && stockProducts.Contains(productKey);
                        if (!hasSales && !hasStock)
                        {
                            Flags.Add(new FlagEntry("missing-from-channel", PeriodAll, productKey, channel, "product has no sales or stock rows in this channel"));
                        }
                    }
                }
            }

            private static void AddProduct(Dictionary<string, HashSet<string>> sets, string channel, string productKey)
            {
                if (!sets.TryGetValue(channel, out HashSet<string>? products))
                {
                    products = new HashSet<string>(StringComparer.Ordinal);
                    sets[channel] = products;
                }

                products.Add(productKey);
            }

            private void AddStockDisagreementFlag(List<StockEntry> group)
            {
                if (group.Count < 2)
                {
                    return;
                }

                group.Sort(CompareStockEntries);
                HashSet<int> distinct = new HashSet<int>();
                StringBuilder detail = new StringBuilder();
                for (int entryIndex = 0; entryIndex < group.Count; entryIndex++)
                {
                    StockEntry entry = group[entryIndex];
                    distinct.Add(entry.OnHand);
                    if (detail.Length > 0)
                    {
                        detail.Append("; ");
                    }

                    detail.Append(entry.Channel).Append('=').Append(entry.OnHand.ToString(CultureInfo.InvariantCulture));
                }

                if (distinct.Count > 1)
                {
                    Flags.Add(new FlagEntry("stock-disagreement", group[0].Period, group[0].ProductKey, PeriodAll, "onHand: " + detail.ToString()));
                }
            }

            private void AddStockDisagreementFlags()
            {
                Dictionary<string, List<StockEntry>> byPeriodProduct = new Dictionary<string, List<StockEntry>>(StringComparer.Ordinal);
                for (int index = 0; index < StockEntries.Count; index++)
                {
                    StockEntry entry = StockEntries[index];
                    string key = entry.Period + AggregateSeparator + entry.ProductKey;
                    if (!byPeriodProduct.TryGetValue(key, out List<StockEntry>? group))
                    {
                        group = new List<StockEntry>();
                        byPeriodProduct[key] = group;
                    }

                    group.Add(entry);
                }

                List<string> groupKeys = new List<string>(byPeriodProduct.Keys);
                groupKeys.Sort(StringComparer.Ordinal);
                for (int groupIndex = 0; groupIndex < groupKeys.Count; groupIndex++)
                {
                    List<StockEntry> group = byPeriodProduct[groupKeys[groupIndex]];
                    AddStockDisagreementFlag(group);
                }
            }

            private static int CompareAggregateKeys(string? left, string? right)
            {
                return string.CompareOrdinal(left, right);
            }

            private static int CompareFlags(FlagEntry left, FlagEntry right)
            {
                int result = string.CompareOrdinal(left.FlagType, right.FlagType);
                if (result != 0)
                {
                    return result;
                }

                result = string.CompareOrdinal(left.Period, right.Period);
                if (result != 0)
                {
                    return result;
                }

                result = string.CompareOrdinal(left.ProductKey, right.ProductKey);
                if (result != 0)
                {
                    return result;
                }

                result = string.CompareOrdinal(left.Channel, right.Channel);
                if (result != 0)
                {
                    return result;
                }

                return string.CompareOrdinal(left.Detail, right.Detail);
            }

            private static int CompareQuarantine(QuarantineEntry left, QuarantineEntry right)
            {
                int result = string.CompareOrdinal(left.Source, right.Source);
                if (result != 0)
                {
                    return result;
                }

                result = left.RowNumber.CompareTo(right.RowNumber);
                if (result != 0)
                {
                    return result;
                }

                return string.CompareOrdinal(left.Reason, right.Reason);
            }

            private static int CompareStockEntries(StockEntry left, StockEntry right)
            {
                int result = string.CompareOrdinal(left.Period, right.Period);
                if (result != 0)
                {
                    return result;
                }

                result = string.CompareOrdinal(left.ProductKey, right.ProductKey);
                if (result != 0)
                {
                    return result;
                }

                result = string.CompareOrdinal(left.Channel, right.Channel);
                if (result != 0)
                {
                    return result;
                }

                return left.OnHand.CompareTo(right.OnHand);
            }

            private static string ItemString(JsonObject item, string name)
            {
                JsonNode? node = item[name];
                if (node == null)
                {
                    throw new RecipeStateException("The saved recipe state is missing '" + name + "'.");
                }

                string? value = node.GetValue<string>();
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new RecipeStateException("The saved recipe state is missing '" + name + "'.");
                }

                return value;
            }

            private static void LoadStringSet(JsonNode? node, HashSet<string> target)
            {
                JsonArray? array = node as JsonArray;
                if (array == null)
                {
                    return;
                }

                for (int index = 0; index < array.Count; index++)
                {
                    JsonNode? entryNode = array[index];
                    if (entryNode == null)
                    {
                        continue;
                    }

                    string? value = entryNode.GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        target.Add(value);
                    }
                }
            }

            private static void LoadStringSetMap(JsonNode? node, Dictionary<string, HashSet<string>> target)
            {
                JsonObject? root = node as JsonObject;
                if (root == null)
                {
                    return;
                }

                foreach (KeyValuePair<string, JsonNode?> entry in root)
                {
                    if (!target.TryGetValue(entry.Key, out HashSet<string>? set))
                    {
                        set = new HashSet<string>(StringComparer.Ordinal);
                        target[entry.Key] = set;
                    }

                    LoadStringSet(entry.Value, set);
                }
            }

            private static JsonObject SetMapToJson(Dictionary<string, HashSet<string>> sets)
            {
                JsonObject root = new JsonObject();
                List<string> keys = new List<string>(sets.Keys);
                keys.Sort(StringComparer.Ordinal);
                for (int index = 0; index < keys.Count; index++)
                {
                    string key = keys[index];
                    List<string> values = new List<string>(sets[key]);
                    values.Sort(StringComparer.Ordinal);
                    JsonArray array = new JsonArray();
                    for (int valueIndex = 0; valueIndex < values.Count; valueIndex++)
                    {
                        array.Add(values[valueIndex]);
                    }

                    root[key] = array;
                }

                return root;
            }
        }

        private sealed class SaleAggregate
        {

            public decimal Refunds { get; set; }

            public long RefundUnits { get; set; }

            public decimal Revenue { get; set; }

            public long UnitsSold { get; set; }
        }

        private sealed class StockEntry
        {
            public StockEntry(string period, string productKey, string channel, int onHand, bool lowStock)
            {
                Period = period;
                ProductKey = productKey;
                Channel = channel;
                OnHand = onHand;
                LowStock = lowStock;
            }

            public string Channel { get; }

            public bool LowStock { get; }

            public int OnHand { get; }

            public string Period { get; }

            public string ProductKey { get; }
        }
    }
}
