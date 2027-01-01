// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Cleans supplier price rows: normalizes keys and units, quarantines invalid rows, and compares each
    /// priced SKU with the catalog using an inclusive percentage tolerance.
    /// </summary>
    public sealed class SupplierPriceCleanupRecipe : IRecipe
    {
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
            RecipeSupport.RequireColumns(supplier, "supplier", "sku", "name", "unit", "currency", "price");
            RecipeSupport.RequireColumns(catalog, "catalog", "sku", "referencePrice");
            RecipeOutput cleanOutput = RecipeSupport.RequireOutput(context, "clean");
            RecipeOutput discrepancyOutput = RecipeSupport.RequireOutput(context, "discrepancies");
            RecipeOutput quarantineOutput = RecipeSupport.RequireOutput(context, "quarantine");
            CleanupState state = new CleanupState(
                cleanOutput,
                discrepancyOutput,
                quarantineOutput,
                ParseCurrencies(context.Parameters.GetString("allowedCurrencies")),
                ReadCatalog(catalog),
                context.Parameters.GetDecimal("priceTolerancePercent"));
            for (int index = 0; index < supplier.Count; index++)
            {
                state.Total++;
                ProcessRow(supplier.Rows[index], state);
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
                ["withinTolerance"] = state.WithinTolerance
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

        private static void IncrementQuarantine(CleanupState state, string reason)
        {
            switch (reason)
            {
                case "missing-sku":
                    state.MissingSku++;
                    break;
                case "invalid-price":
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
                ["sku"] = sku,
                ["name"] = name,
                ["unit"] = unit,
                ["currency"] = currency,
                ["price"] = RecipeSupport.FormatMoney(price),
                ["referencePrice"] = referencePrice.HasValue ? RecipeSupport.FormatMoney(referencePrice.Value) : string.Empty,
                ["changePercent"] = changePercent,
                ["reason"] = reason
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static void ProcessRow(IReadOnlyDictionary<string, string?> row, CleanupState state)
        {
            if (TryParseRow(row, state, out SupplierRow parsed, out string reason))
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
                ["sku"] = sku,
                ["currency"] = currency,
                ["price"] = price,
                ["reason"] = reason
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static Dictionary<string, CatalogEntry> ReadCatalog(Table catalog)
        {
            Dictionary<string, CatalogEntry> rows = new Dictionary<string, CatalogEntry>(StringComparer.Ordinal);
            for (int index = 0; index < catalog.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = catalog.Rows[index];
                string sku = RecipeSupport.NormalizeKey(Table.Get(row, "sku"));
                if (sku.Length == 0 || rows.ContainsKey(sku))
                {
                    continue;
                }

                string priceText = Trim(Table.Get(row, "referencePrice"));
                if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal referencePrice))
                {
                    throw new RecipeDataException("Catalog row " + (index + 1) + " has an invalid reference price: '" + priceText + "'.");
                }

                rows[sku] = new CatalogEntry(referencePrice);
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
            CleanupState state,
            out SupplierRow parsed,
            out string reason)
        {
            string sku = RecipeSupport.NormalizeKey(Table.Get(row, "sku"));
            string name = Trim(Table.Get(row, "name"));
            string unit = Trim(Table.Get(row, "unit")).ToLowerInvariant();
            string currency = RecipeSupport.NormalizeKey(Table.Get(row, "currency"));
            string priceText = Trim(Table.Get(row, "price"));
            decimal price = 0m;
            parsed = new SupplierRow(sku, name, unit, currency, priceText, price);
            if (sku.Length == 0)
            {
                reason = "missing-sku";
                return false;
            }

            if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
            {
                reason = "invalid-price";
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
            public CatalogEntry(decimal referencePrice)
            {
                ReferencePrice = referencePrice;
            }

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
                decimal tolerancePercent)
            {
                CleanOutput = cleanOutput;
                DiscrepancyOutput = discrepancyOutput;
                QuarantineOutput = quarantineOutput;
                AllowedCurrencies = allowedCurrencies;
                CatalogRows = catalogRows;
                TolerancePercent = tolerancePercent;
            }

            public HashSet<string> AllowedCurrencies { get; }

            public Dictionary<string, CatalogEntry> CatalogRows { get; }

            public RecipeOutput CleanOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> CleanRows { get; } = new List<IReadOnlyDictionary<string, object?>>();

            public RecipeOutput DiscrepancyOutput { get; }

            public List<IReadOnlyDictionary<string, object?>> DiscrepancyRows { get; } = new List<IReadOnlyDictionary<string, object?>>();

            public long DuplicateSku { get; set; }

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
