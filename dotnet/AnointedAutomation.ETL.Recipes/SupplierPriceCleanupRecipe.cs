// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// A recipe that performs supplier price cleanup.
    /// </summary>
    public sealed class SupplierPriceCleanupRecipe : IRecipe
    {
        private readonly RecipeSpec _spec;

        /// <summary>
        /// Creates the recipe.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        public SupplierPriceCleanupRecipe(RecipeSpec spec)
        {
            _spec = spec;
        }

        /// <summary>
        /// Gets the spec this implementation serves.
        /// </summary>
        public RecipeSpec Spec => _spec;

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

            Table supplierTable = ResolveInput(context, "supplier");
            Table catalogTable = ResolveInput(context, "catalog");

            decimal tolerance = ResolveDecimalParameter(context, new[] { "priceTolerancePercent", "tolerancePercent", "priceTolerance", "tolerance" }, 5m);
            HashSet<string> knownCurrencies = ResolveCurrencies(context);

            Dictionary<string, Table> catalogBySku = new Dictionary<string, Table>(StringComparer.Ordinal);
            // catalog rows grouped by sku (last wins deterministically is not ideal; keep first)
            Dictionary<string, IReadOnlyDictionary<string, string?>> catalogRows = new Dictionary<string, IReadOnlyDictionary<string, string?>>(StringComparer.Ordinal);
            foreach (IReadOnlyDictionary<string, string?> row in catalogTable.Rows)
            {
                string sku = NormalizeSku(Get(row, "sku"));
                if (string.IsNullOrWhiteSpace(sku))
                {
                    continue;
                }

                if (!catalogRows.ContainsKey(sku))
                {
                    catalogRows[sku] = row;
                }
            }

            List<Dictionary<string, object?>> cleanRows = new List<Dictionary<string, object?>>();
            List<Dictionary<string, object?>> discrepancyRows = new List<Dictionary<string, object?>>();
            List<Dictionary<string, object?>> quarantineRows = new List<Dictionary<string, object?>>();

            HashSet<string> seenSkus = new HashSet<string>(StringComparer.Ordinal);
            int total = 0;
            int cleanCount = 0;
            int discrepancyCount = 0;
            int quarantineCount = 0;
            int newCount = 0;
            int missingCount = 0;
            int priceChangedCount = 0;
            int duplicateCount = 0;
            int unknownCurrencyCount = 0;
            int missingSkuCount = 0;
            int invalidPriceCount = 0;

            foreach (IReadOnlyDictionary<string, string?> row in supplierTable.Rows)
            {
                total++;

                string sku = NormalizeSku(Get(row, "sku"));
                string unit = NormalizeUnit(Get(row, "unit"));
                string currency = NormalizeCurrency(Get(row, "currency"));
                string priceText = (Get(row, "price") ?? string.Empty).Trim();

                Dictionary<string, object?> fields = new Dictionary<string, object?>(StringComparer.Ordinal);
                fields["sku"] = sku;
                fields["unit"] = unit;
                fields["currency"] = currency;
                fields["price"] = priceText;
                fields["rawSku"] = Get(row, "sku");
                fields["rawUnit"] = Get(row, "unit");
                fields["rawCurrency"] = Get(row, "currency");
                fields["rawPrice"] = Get(row, "price");

                if (string.IsNullOrWhiteSpace(sku))
                {
                    missingSkuCount++;
                    fields["reason"] = "missing SKU";
                    fields["discrepancyType"] = "rejected";
                    quarantineRows.Add(Clone(fields));
                    quarantineCount++;
                    continue;
                }

                if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price))
                {
                    invalidPriceCount++;
                    fields["reason"] = "invalid price";
                    fields["discrepancyType"] = "rejected";
                    quarantineRows.Add(Clone(fields));
                    quarantineCount++;
                    continue;
                }

                fields["price"] = price;

                if (!knownCurrencies.Contains(currency))
                {
                    unknownCurrencyCount++;
                    fields["reason"] = "unknown currency";
                    fields["discrepancyType"] = "rejected";
                    quarantineRows.Add(Clone(fields));
                    quarantineCount++;
                    continue;
                }

                if (!seenSkus.Add(sku))
                {
                    duplicateCount++;
                    fields["reason"] = "duplicate SKU";
                    fields["discrepancyType"] = "rejected";
                    quarantineRows.Add(Clone(fields));
                    quarantineCount++;
                    continue;
                }

                catalogRows.TryGetValue(sku, out IReadOnlyDictionary<string, string?>? catalogRow);
                if (catalogRow == null)
                {
                    newCount++;
                    fields["discrepancyType"] = "new";
                    fields["reason"] = "new SKU";
                    discrepancyRows.Add(Clone(fields));
                    discrepancyCount++;
                    cleanRows.Add(Clone(fields));
                    cleanCount++;
                    continue;
                }

                string catalogPriceText = (Get(catalogRow, "price") ?? string.Empty).Trim();
                decimal catalogPrice = 0m;
                bool hasCatalogPrice = decimal.TryParse(catalogPriceText, NumberStyles.Number, CultureInfo.InvariantCulture, out catalogPrice);

                fields["catalogPrice"] = hasCatalogPrice ? (object?)catalogPrice : null;
                fields["catalogUnit"] = Get(catalogRow, "unit");
                fields["catalogCurrency"] = Get(catalogRow, "currency");

                if (hasCatalogPrice && catalogPrice != 0m)
                {
                    decimal percentChange = Math.Abs((price - catalogPrice) / catalogPrice) * 100m;
                    if (percentChange > tolerance)
                    {
                        priceChangedCount++;
                        fields["discrepancyType"] = "price changed";
                        fields["reason"] = "price outside tolerance";
                        discrepancyRows.Add(Clone(fields));
                        discrepancyCount++;
                        quarantineRows.Add(Clone(fields));
                        quarantineCount++;
                        continue;
                    }
                }

                fields["discrepancyType"] = "matched";
                fields["reason"] = string.Empty;
                cleanRows.Add(Clone(fields));
                cleanCount++;
            }

            // missing catalog items
            HashSet<string> supplierSkus = new HashSet<string>(seenSkus, StringComparer.Ordinal);
            foreach (KeyValuePair<string, IReadOnlyDictionary<string, string?>> entry in catalogRows)
            {
                if (!supplierSkus.Contains(entry.Key))
                {
                    missingCount++;
                    Dictionary<string, object?> fields = new Dictionary<string, object?>(StringComparer.Ordinal);
                    fields["sku"] = entry.Key;
                    fields["unit"] = Get(entry.Value, "unit");
                    fields["currency"] = Get(entry.Value, "currency");
                    fields["price"] = Get(entry.Value, "price");
                    fields["catalogPrice"] = Get(entry.Value, "price");
                    fields["discrepancyType"] = "missing";
                    fields["reason"] = "missing from supplier list";
                    discrepancyRows.Add(fields);
                    discrepancyCount++;
                }
            }

            Dictionary<string, List<Dictionary<string, object?>>> buckets = new Dictionary<string, List<Dictionary<string, object?>>>(StringComparer.Ordinal);
            buckets["clean"] = cleanRows;
            buckets["discrepancy"] = discrepancyRows;
            buckets["quarantine"] = quarantineRows;

            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal);
            foreach (RecipeOutput output in _spec.Outputs)
            {
                string role = ClassifyOutput(output.Id);
                List<Dictionary<string, object?>> source = role == "clean" ? cleanRows : role == "discrepancy" ? discrepancyRows : role == "quarantine" ? quarantineRows : new List<Dictionary<string, object?>>();
                List<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>();
                foreach (Dictionary<string, object?> sourceRow in source)
                {
                    Dictionary<string, object?> row = new Dictionary<string, object?>(StringComparer.Ordinal);
                    foreach (string column in output.Columns)
                    {
                        if (sourceRow.TryGetValue(column, out object? value))
                        {
                            row[column] = value;
                        }
                        else
                        {
                            // case-insensitive lookup
                            KeyValuePair<string, object?> match = sourceRow.FirstOrDefault(kv => string.Equals(kv.Key, column, StringComparison.OrdinalIgnoreCase));
                            row[column] = match.Key == null ? null : match.Value;
                        }
                    }

                    rows.Add(new ReadOnlyDictionary<string, object?>(row));
                }

                outputs[output.Id] = rows;
            }

            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal);
            counts["total"] = total;
            counts["clean"] = cleanCount;
            counts["cleanUpdates"] = cleanCount;
            counts["discrepancies"] = discrepancyCount;
            counts["quarantined"] = quarantineCount;
            counts["rejected"] = quarantineCount;
            counts["new"] = newCount;
            counts["missing"] = missingCount;
            counts["priceChanged"] = priceChangedCount;
            counts["duplicateSku"] = duplicateCount;
            counts["unknownCurrency"] = unknownCurrencyCount;
            counts["missingSku"] = missingSkuCount;
            counts["invalidPrice"] = invalidPriceCount;

            return Task.FromResult(new RecipeExecutionResult(outputs, counts, null));
        }

        private static Table ResolveInput(RecipeExecutionContext context, string preferred)
        {
            if (context.Inputs.TryGetValue(preferred, out Table? table))
            {
                return table;
            }

            foreach (KeyValuePair<string, Table> entry in context.Inputs)
            {
                if (entry.Key.IndexOf(preferred, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return entry.Value;
                }
            }

            if (context.Inputs.Count > 0)
            {
                return context.Inputs.Values.First();
            }

            throw new RecipeInputException("No input table was supplied.");
        }

        private static string? Get(IReadOnlyDictionary<string, string?> row, string column)
        {
            foreach (KeyValuePair<string, string?> entry in row)
            {
                if (string.Equals(entry.Key, column, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.Value;
                }
            }

            return null;
        }

        private static string NormalizeSku(string? value)
        {
            return (value ?? string.Empty).Trim().ToUpperInvariant();
        }

        private static string NormalizeUnit(string? value)
        {
            return (value ?? string.Empty).Trim().ToLowerInvariant();
        }

        private static string NormalizeCurrency(string? value)
        {
            return (value ?? string.Empty).Trim().ToUpperInvariant();
        }

        private static HashSet<string> ResolveCurrencies(RecipeExecutionContext context)
        {
            string raw = string.Empty;
            foreach (string key in new[] { "knownCurrencies", "currencies", "allowedCurrencies" })
            {
                if (context.Parameters.Values.TryGetValue(key, out string? value))
                {
                    raw = value;
                    break;
                }
            }

            HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
            foreach (string part in raw.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                set.Add(part.Trim().ToUpperInvariant());
            }

            if (set.Count == 0)
            {
                set.Add("USD");
                set.Add("EUR");
                set.Add("GBP");
            }

            return set;
        }

        private static decimal ResolveDecimalParameter(RecipeExecutionContext context, string[] keys, decimal fallback)
        {
            foreach (string key in keys)
            {
                if (context.Parameters.Values.TryGetValue(key, out string? value) && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
                {
                    return parsed;
                }
            }

            return fallback;
        }

        private static string ClassifyOutput(string id)
        {
            string lower = id.ToLowerInvariant();
            if (lower.Contains("clean") || lower.Contains("update"))
            {
                return "clean";
            }

            if (lower.Contains("quarantine") || lower.Contains("rejected"))
            {
                return "quarantine";
            }

            if (lower.Contains("discrepan") || lower.Contains("report") || lower.Contains("change"))
            {
                return "discrepancy";
            }

            return "discrepancy";
        }

        private static Dictionary<string, object?> Clone(Dictionary<string, object?> source)
        {
            return new Dictionary<string, object?>(source, StringComparer.Ordinal);
        }
    }
}
