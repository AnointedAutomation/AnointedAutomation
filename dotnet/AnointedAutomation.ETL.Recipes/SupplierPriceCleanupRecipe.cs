// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataQuality;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Cleans supplier price rows: normalizes keys and units, quarantines invalid rows, and compares each
    /// priced SKU with the catalog using an inclusive percentage tolerance.
    /// </summary>
    public sealed class SupplierPriceCleanupRecipe : IRecipe
    {
        private const string CatalogRowPrefix = "Catalog row ";
        private const string ChangePercentColumn = "changePercent";
        private const string InvalidPriceReason = "invalid-price";
        private const string NameColumn = "name";
        private const string PriceColumn = "price";
        private const string ReasonColumn = "reason";
        private const string ReferencePriceColumn = "referencePrice";
        private const string UnitColumn = "unit";

        private readonly RecipeSpec spec;

        /// <summary>
        /// Creates a supplier price cleanup recipe.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        public SupplierPriceCleanupRecipe(RecipeSpec spec)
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
            Table supplier = RecipeSupport.RequireInput(context, "supplier");
            Table catalog = RecipeSupport.RequireInput(context, "catalog");
            RecipeSupport.RequireColumns(supplier, "supplier", RecipeSupport.SkuColumn, NameColumn, UnitColumn, RecipeSupport.CurrencyColumn, PriceColumn);
            RecipeSupport.RequireColumns(catalog, "catalog", RecipeSupport.SkuColumn, ReferencePriceColumn, RecipeSupport.CurrencyColumn);
            RecipeOutput cleanOutput = RecipeSupport.RequireOutput(context, "clean");
            RecipeOutput discrepancyOutput = RecipeSupport.RequireOutput(context, "discrepancies");
            RecipeOutput quarantineOutput = RecipeSupport.RequireOutput(context, "quarantine");
            Dictionary<int, string> findingsByRow = FindSupplierFindings(supplier.Rows);
            CleanupState state = new CleanupState(
                cleanOutput,
                discrepancyOutput,
                quarantineOutput,
                ParseCurrencies(context.Parameters.GetString("allowedCurrencies")),
                ReadCatalog(catalog, cancellationToken),
                context.Parameters.GetDecimal("priceTolerancePercent"),
                findingsByRow);
            for (int index = 0; index < supplier.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                state.Total++;
                ProcessRow(supplier.Rows[index], index, state);
            }

            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["clean"] = state.CleanRows.Count,
                ["discrepancy"] = state.DiscrepancyRows.Count,
                ["duplicateSku"] = state.DuplicateSku,
                ["invalidPrice"] = state.InvalidPrice,
                ["missingSku"] = state.MissingSku,
                ["newSku"] = state.NewSku,
                ["priceChanged"] = state.PriceChanged,
                ["quarantine"] = state.QuarantineRows.Count,
                ["total"] = state.Total,
                ["unknownCurrency"] = state.UnknownCurrency,
                ["withinTolerance"] = state.WithinTolerance,
                ["currencyMismatch"] = state.CurrencyMismatch
            };
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
            {
                [cleanOutput.Id] = state.CleanRows,
                [discrepancyOutput.Id] = state.DiscrepancyRows,
                [quarantineOutput.Id] = state.QuarantineRows
            };
            return Task.FromResult(new RecipeExecutionResult(outputs, counts, null));
        }

        private static void ApplyCatalog(SupplierRow parsed, CleanupState state)
        {
            if (!state.CatalogRows.TryGetValue(parsed.Sku, out CatalogEntry? entry))
            {
                state.NewSku++;
                state.DiscrepancyRows.Add(PriceRow(
                    state.DiscrepancyOutput,
                    parsed.Sku,
                    parsed.Name,
                    parsed.Unit,
                    parsed.Currency,
                    parsed.Price,
                    null,
                    string.Empty,
                    "new-sku"));
                return;
            }

            if (!string.Equals(parsed.Currency, entry.Currency, StringComparison.Ordinal))
            {
                state.CurrencyMismatch++;
                state.DiscrepancyRows.Add(PriceRow(
                    state.DiscrepancyOutput,
                    parsed.Sku,
                    parsed.Name,
                    parsed.Unit,
                    parsed.Currency,
                    parsed.Price,
                    entry.ReferencePrice,
                    string.Empty,
                    "currency-mismatch"));
                return;
            }

            decimal percent = PercentChange(parsed.Price, entry.ReferencePrice);
            if (parsed.Price != entry.ReferencePrice)
            {
                state.PriceChanged++;
            }

            string changePercent = RecipeSupport.FormatMoney(percent);
            if (Math.Abs(percent) <= state.TolerancePercent)
            {
                state.WithinTolerance++;
                state.CleanRows.Add(PriceRow(
                    state.CleanOutput,
                    parsed.Sku,
                    parsed.Name,
                    parsed.Unit,
                    parsed.Currency,
                    parsed.Price,
                    entry.ReferencePrice,
                    changePercent,
                    string.Empty));
                return;
            }

            state.DiscrepancyRows.Add(PriceRow(
                state.DiscrepancyOutput,
                parsed.Sku,
                parsed.Name,
                parsed.Unit,
                parsed.Currency,
                parsed.Price,
                entry.ReferencePrice,
                changePercent,
                "price-outside-tolerance"));
        }

        private static Dictionary<int, string> FindSupplierFindings(IReadOnlyList<IReadOnlyDictionary<string, string?>> rows)
        {
            IReadOnlyList<QualityFinding> findings = DataQualityEngine.Check(
                NormalizeRows(rows),
                new IFieldCheck[]
                {
                    new RequiredCheck(RecipeSupport.SkuColumn),
                    new DecimalRangeCheck(PriceColumn, 0m, decimal.MaxValue),
                    new RegexCheck(RecipeSupport.CurrencyColumn, "^[A-Z]{3}$")
                });
            Dictionary<int, string> reasons = new Dictionary<int, string>();
            foreach (QualityFinding finding in findings)
            {
                if (reasons.ContainsKey(finding.Row))
                {
                    continue;
                }

                string reason = finding.Field switch
                {
                    "sku" => "missing-sku",
                    "price" => InvalidPriceReason,
                    _ => "unknown-currency"
                };
                reasons[finding.Row] = reason;
            }

            return reasons;
        }

        private static void IncrementQuarantine(CleanupState state, string reason)
        {
            switch (reason)
            {
                case "missing-sku":
                    state.MissingSku++;
                    break;
                case InvalidPriceReason:
                    state.InvalidPrice++;
                    break;
                case "unknown-currency":
                    state.UnknownCurrency++;
                    break;
                case "duplicate-sku":
                    state.DuplicateSku++;
                    break;
            }
        }

        private static List<IReadOnlyDictionary<string, string?>> NormalizeRows(IReadOnlyList<IReadOnlyDictionary<string, string?>> rows)
        {
            List<IReadOnlyDictionary<string, string?>> normalized = new List<IReadOnlyDictionary<string, string?>>(rows.Count);
            foreach (IReadOnlyDictionary<string, string?> row in rows)
            {
                Dictionary<string, string?> values = new Dictionary<string, string?>(row.Count, StringComparer.Ordinal);
                foreach (KeyValuePair<string, string?> entry in row)
                {
                    string? value = entry.Value;
                    if (string.Equals(entry.Key, RecipeSupport.SkuColumn, StringComparison.Ordinal) || string.Equals(entry.Key, RecipeSupport.CurrencyColumn, StringComparison.Ordinal))
                    {
                        value = RecipeSupport.NormalizeKey(value);
                    }
                    else if (value != null)
                    {
                        value = value.Trim();
                    }

                    values[entry.Key] = value;
                }

                normalized.Add(new ReadOnlyDictionary<string, string?>(values));
            }

            return normalized;
        }

        private static HashSet<string> ParseCurrencies(string raw)
        {
            HashSet<string> currencies = new HashSet<string>(StringComparer.Ordinal);
            string[] parts = raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int index = 0; index < parts.Length; index++)
            {
                string value = RecipeSupport.NormalizeKey(parts[index]);
                if (value.Length > 0)
                {
                    currencies.Add(value);
                }
            }

            if (currencies.Count == 0)
            {
                throw new RecipeInputException("The parameter 'allowedCurrencies' must list at least one currency.");
            }

            return currencies;
        }

        private static decimal PercentChange(decimal price, decimal referencePrice)
        {
            decimal difference = price - referencePrice;
            if (referencePrice == 0m)
            {
                return difference == 0m ? 0m : 100m;
            }

            return (difference / referencePrice) * 100m;
        }

        private static IReadOnlyDictionary<string, object?> PriceRow(
            RecipeOutput output,
            string sku,
            string name,
            string unit,
            string currency,
            decimal price,
            decimal? referencePrice,
            string changePercent,
            string reason)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [RecipeSupport.SkuColumn] = sku,
                [NameColumn] = name,
                [UnitColumn] = unit,
                [RecipeSupport.CurrencyColumn] = currency,
                [PriceColumn] = RecipeSupport.FormatDecimal(price),
                [ReferencePriceColumn] = referencePrice.HasValue ? RecipeSupport.FormatDecimal(referencePrice.Value) : string.Empty,
                [ChangePercentColumn] = changePercent,
                [ReasonColumn] = reason
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static void ProcessRow(IReadOnlyDictionary<string, string?> row, int rowIndex, CleanupState state)
        {
            if (TryParseRow(row, rowIndex, state, out SupplierRow parsed, out string reason))
            {
                ApplyCatalog(parsed, state);
                return;
            }

            state.QuarantineRows.Add(QuarantineRow(state.QuarantineOutput, parsed.Sku, parsed.Currency, parsed.PriceText, reason));
            IncrementQuarantine(state, reason);
        }

        private static IReadOnlyDictionary<string, object?> QuarantineRow(
            RecipeOutput output,
            string sku,
            string currency,
            string price,
            string reason)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [RecipeSupport.SkuColumn] = sku,
                [RecipeSupport.CurrencyColumn] = currency,
                [PriceColumn] = price,
                [ReasonColumn] = reason
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static Dictionary<string, CatalogEntry> ReadCatalog(Table catalog, CancellationToken cancellationToken)
        {
            Dictionary<string, CatalogEntry> rows = new Dictionary<string, CatalogEntry>(StringComparer.Ordinal);
            for (int index = 0; index < catalog.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IReadOnlyDictionary<string, string?> row = catalog.Rows[index];
                string sku = RecipeSupport.NormalizeKey(Table.Get(row, RecipeSupport.SkuColumn));
                if (sku.Length == 0)
                {
                    throw new RecipeDataException(CatalogRowPrefix + (index + 1) + " has a blank sku.");
                }

                if (rows.ContainsKey(sku))
                {
                    throw new RecipeDataException(CatalogRowPrefix + (index + 1) + " duplicates sku '" + sku + "'.");
                }

                string priceText = Trim(Table.Get(row, ReferencePriceColumn));
                if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal referencePrice))
                {
                    throw new RecipeDataException(CatalogRowPrefix + (index + 1) + " has an invalid reference price: '" + priceText + "'.");
                }

                if (referencePrice < 0m)
                {
                    throw new RecipeDataException(CatalogRowPrefix + (index + 1) + " has a negative reference price: '" + priceText + "'.");
                }

                string currency = RecipeSupport.NormalizeKey(Table.Get(row, RecipeSupport.CurrencyColumn));
                if (!RecipeSupport.IsCurrency(currency))
                {
                    throw new RecipeDataException(CatalogRowPrefix + (index + 1) + " has an invalid currency: '" + Table.Get(row, RecipeSupport.CurrencyColumn) + "'.");
                }

                rows[sku] = new CatalogEntry(referencePrice, currency);
            }

            return rows;
        }

        private static string Trim(string? value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return value.Trim();
        }

        private static bool TryParseRow(
            IReadOnlyDictionary<string, string?> row,
            int rowIndex,
            CleanupState state,
            out SupplierRow parsed,
            out string reason)
        {
            string sku = RecipeSupport.NormalizeKey(Table.Get(row, RecipeSupport.SkuColumn));
            string name = Trim(Table.Get(row, NameColumn));
            string unit = Trim(Table.Get(row, UnitColumn)).ToLowerInvariant();
            string currency = RecipeSupport.NormalizeKey(Table.Get(row, RecipeSupport.CurrencyColumn));
            string priceText = Trim(Table.Get(row, PriceColumn));
            decimal price = 0m;
            parsed = new SupplierRow(sku, name, unit, currency, priceText, price);
            if (state.FindingsByRow.TryGetValue(rowIndex, out string? findingReason))
            {
                reason = findingReason;
                return false;
            }

            if (sku.Length == 0)
            {
                reason = "missing-sku";
                return false;
            }

            if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
            {
                reason = InvalidPriceReason;
                return false;
            }

            if (price < 0m)
            {
                reason = InvalidPriceReason;
                return false;
            }

            if (!state.AllowedCurrencies.Contains(currency))
            {
                reason = "unknown-currency";
                return false;
            }

            if (!state.SeenSkus.Add(sku))
            {
                reason = "duplicate-sku";
                return false;
            }

            reason = string.Empty;
            parsed = new SupplierRow(sku, name, unit, currency, priceText, price);
            return true;
        }

        private sealed class CatalogEntry
        {
            public CatalogEntry(decimal referencePrice, string currency)
            {
                ReferencePrice = referencePrice;
                Currency = currency;
            }

            public string Currency { get; }

            public decimal ReferencePrice { get; }
        }

        private sealed class CleanupState
        {
            public CleanupState(
                RecipeOutput cleanOutput,
                RecipeOutput discrepancyOutput,
                RecipeOutput quarantineOutput,
                HashSet<string> allowedCurrencies,
                Dictionary<string, CatalogEntry> catalogRows,
                decimal tolerancePercent,
                IReadOnlyDictionary<int, string> findingsByRow)
            {
                CleanOutput = cleanOutput;
                DiscrepancyOutput = discrepancyOutput;
                QuarantineOutput = quarantineOutput;
                AllowedCurrencies = allowedCurrencies;
                CatalogRows = catalogRows;
                TolerancePercent = tolerancePercent;
                FindingsByRow = findingsByRow;
            }

            public HashSet<string> AllowedCurrencies { get; }

            public Dictionary<string, CatalogEntry> CatalogRows { get; }

            public RecipeOutput CleanOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> CleanRows { get; } = new List<IReadOnlyDictionary<string, object?>>();

            public long CurrencyMismatch { get; set; }

            public RecipeOutput DiscrepancyOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> DiscrepancyRows { get; } = new List<IReadOnlyDictionary<string, object?>>();

            public long DuplicateSku { get; set; }

            public IReadOnlyDictionary<int, string> FindingsByRow { get; }

            public long InvalidPrice { get; set; }

            public long MissingSku { get; set; }

            public long NewSku { get; set; }

            public long PriceChanged { get; set; }

            public RecipeOutput QuarantineOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> QuarantineRows { get; } = new List<IReadOnlyDictionary<string, object?>>();

            public HashSet<string> SeenSkus { get; } = new HashSet<string>(StringComparer.Ordinal);

            public decimal TolerancePercent { get; }

            public long Total { get; set; }

            public long UnknownCurrency { get; set; }

            public long WithinTolerance { get; set; }
        }

        private sealed class SupplierRow
        {
            public SupplierRow(
                string sku,
                string name,
                string unit,
                string currency,
                string priceText,
                decimal price)
            {
                Sku = sku;
                Name = name;
                Unit = unit;
                Currency = currency;
                PriceText = priceText;
                Price = price;
            }

            public string Currency { get; }

            public string Name { get; }

            public decimal Price { get; }

            public string PriceText { get; }

            public string Sku { get; }

            public string Unit { get; }
        }
    }
}
