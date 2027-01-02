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

            decimal tolerancePercent = context.Parameters.GetDecimal("priceTolerancePercent");
            HashSet<string> allowedCurrencies = ParseCurrencies(context.Parameters.GetString("allowedCurrencies"));
            Dictionary<string, CatalogEntry> catalogRows = ReadCatalog(catalog);
            HashSet<string> seenSkus = new HashSet<string>(StringComparer.Ordinal);
            List<IReadOnlyDictionary<string, object?>> cleanRows = new List<IReadOnlyDictionary<string, object?>>();
            List<IReadOnlyDictionary<string, object?>> discrepancyRows = new List<IReadOnlyDictionary<string, object?>>();
            List<IReadOnlyDictionary<string, object?>> quarantineRows = new List<IReadOnlyDictionary<string, object?>>();
            long total = 0;
            long duplicateSku = 0;
            long invalidPrice = 0;
            long missingSku = 0;
            long newSku = 0;
            long priceChanged = 0;
            long unknownCurrency = 0;
            long withinTolerance = 0;

            for (int index = 0; index < supplier.Count; index++)
            {
                IReadOnlyDictionary<string, string?> row = supplier.Rows[index];
                total++;
                string sku = RecipeSupport.NormalizeKey(Table.Get(row, "sku"));
                string name = Trim(Table.Get(row, "name"));
                string unit = Trim(Table.Get(row, "unit")).ToLowerInvariant();
                string currency = RecipeSupport.NormalizeKey(Table.Get(row, "currency"));
                string priceText = Trim(Table.Get(row, "price"));

                if (sku.Length == 0)
                {
                    missingSku++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, sku, currency, priceText, "missing-sku"));
                    continue;
                }

                if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price))
                {
                    invalidPrice++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, sku, currency, priceText, "invalid-price"));
                    continue;
                }

                if (!allowedCurrencies.Contains(currency))
                {
                    unknownCurrency++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, sku, currency, priceText, "unknown-currency"));
                    continue;
                }

                if (!seenSkus.Add(sku))
                {
                    duplicateSku++;
                    quarantineRows.Add(QuarantineRow(quarantineOutput, sku, currency, priceText, "duplicate-sku"));
                    continue;
                }

                if (!catalogRows.TryGetValue(sku, out CatalogEntry? entry))
                {
                    newSku++;
                    discrepancyRows.Add(PriceRow(discrepancyOutput, sku, name, unit, currency, price, null, string.Empty, "new-sku"));
                    continue;
                }

                decimal difference = price - entry.ReferencePrice;
                decimal percent = entry.ReferencePrice == 0m
                    ? (difference == 0m ? 0m : 100m)
                    : (difference / entry.ReferencePrice) * 100m;
                bool changed = price != entry.ReferencePrice;
                if (changed)
                {
                    priceChanged++;
                }

                decimal absolutePercent = Math.Abs(percent);
                string changeText = RecipeSupport.FormatMoney(percent);
                if (absolutePercent <= tolerancePercent)
                {
                    withinTolerance++;
                    cleanRows.Add(PriceRow(cleanOutput, sku, name, unit, currency, price, entry.ReferencePrice, changeText, string.Empty));
                }
                else
                {
                    discrepancyRows.Add(PriceRow(discrepancyOutput, sku, name, unit, currency, price, entry.ReferencePrice, changeText, "price-outside-tolerance"));
                }
            }

            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["clean"] = cleanRows.Count,
                ["discrepancy"] = discrepancyRows.Count,
                ["duplicateSku"] = duplicateSku,
                ["invalidPrice"] = invalidPrice,
                ["missingSku"] = missingSku,
                ["newSku"] = newSku,
                ["priceChanged"] = priceChanged,
                ["quarantine"] = quarantineRows.Count,
                ["total"] = total,
                ["unknownCurrency"] = unknownCurrency,
                ["withinTolerance"] = withinTolerance
            };
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
            {
                [cleanOutput.Id] = cleanRows,
                [discrepancyOutput.Id] = discrepancyRows,
                [quarantineOutput.Id] = quarantineRows
            };
            return Task.FromResult(new RecipeExecutionResult(outputs, counts, null));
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

        private sealed class CatalogEntry
        {
            public CatalogEntry(decimal referencePrice)
            {
                ReferencePrice = referencePrice;
            }

            public decimal ReferencePrice { get; }
        }
    }
}
