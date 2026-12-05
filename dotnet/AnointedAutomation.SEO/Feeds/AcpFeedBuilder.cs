// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.SEO.Feeds
{
    /// <summary>
    /// Renders the catalog to the OpenAI Agentic Commerce Protocol product feed: one JSON object per line (JSONL) or
    /// the same columns as TSV. One row per variant; variants that share an item group id stay on separate rows.
    /// </summary>
    public static class AcpFeedBuilder
    {
        /// <summary>The TSV columns, in feed order.</summary>
        public static readonly IReadOnlyList<string> Columns = new string[]
        {
            "id",
            "title",
            "description",
            "link",
            "image_link",
            "brand",
            "gtin",
            "mpn",
            "condition",
            "availability",
            "price",
            "sale_price",
            "item_group_id",
            "variant"
        };

        private static readonly JsonSerializerOptions RowOptions = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>Renders one JSON object per variant, newline separated, ending with a newline.</summary>
        /// <param name="products">The variants to render. Must not be null.</param>
        /// <returns>The JSONL document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="products"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The catalog has validation errors.</exception>
        public static string ToJsonLines(IReadOnlyList<FeedProduct> products)
        {
            EnsurePublishable(products);
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < products.Count; i++)
            {
                builder.Append(JsonSerializer.Serialize(ToRow(products[i]), RowOptions));
                builder.Append('\n');
            }
            return builder.ToString();
        }

        /// <summary>Renders the catalog as TSV with a header row.</summary>
        /// <param name="products">The variants to render. Must not be null.</param>
        /// <returns>The TSV document, newline separated, ending with a newline.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="products"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The catalog has validation errors.</exception>
        public static string ToTsv(IReadOnlyList<FeedProduct> products)
        {
            EnsurePublishable(products);
            StringBuilder builder = new StringBuilder();
            builder.Append(string.Join("\t", Columns));
            builder.Append('\n');
            for (int i = 0; i < products.Count; i++)
            {
                Dictionary<string, object?> row = ToRow(products[i]);
                for (int c = 0; c < Columns.Count; c++)
                {
                    if (c > 0)
                    {
                        builder.Append('\t');
                    }
                    builder.Append(TsvCell(row[Columns[c]]));
                }
                builder.Append('\n');
            }
            return builder.ToString();
        }

        /// <summary>Renders <see cref="ToJsonLines"/> and gzips it.</summary>
        /// <param name="products">The variants to render.</param>
        /// <returns>The gzip bytes.</returns>
        public static byte[] ToGzippedJsonLines(IReadOnlyList<FeedProduct> products)
        {
            return Gzip(Encoding.UTF8.GetBytes(ToJsonLines(products)));
        }

        /// <summary>Renders <see cref="ToTsv"/> and gzips it.</summary>
        /// <param name="products">The variants to render.</param>
        /// <returns>The gzip bytes.</returns>
        public static byte[] ToGzippedTsv(IReadOnlyList<FeedProduct> products)
        {
            return Gzip(Encoding.UTF8.GetBytes(ToTsv(products)));
        }

        /// <summary>Maps one variant to its feed row, without null columns.</summary>
        /// <param name="product">The variant. Must not be null.</param>
        /// <returns>Ordered columns for one row.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="product"/> is null.</exception>
        public static Dictionary<string, object?> ToRow(FeedProduct product)
        {
            if (product is null)
            {
                throw new ArgumentNullException(nameof(product));
            }

            Dictionary<string, object?> row = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["id"] = product.Id,
                ["title"] = product.Title,
                ["description"] = product.Description,
                ["link"] = product.Link,
                ["image_link"] = product.ImageLink,
                ["brand"] = Blank(product.Brand) ? null : product.Brand,
                ["gtin"] = Blank(product.Gtin) ? null : product.Gtin,
                ["mpn"] = Blank(product.Mpn) ? null : product.Mpn,
                ["condition"] = ConditionText(product.condition),
                ["availability"] = AvailabilityText(product.availability),
                ["price"] = PriceText(product.priceAmount, product.Currency),
                ["sale_price"] = PriceText(product.salePriceAmount, product.Currency),
                ["item_group_id"] = Blank(product.ItemGroupId) ? null : product.ItemGroupId,
                ["variant"] = product.VariantAttributes is null || product.VariantAttributes.Count == 0 ? null : product.VariantAttributes
            };
            return row;
        }

        /// <summary>The feed word for a condition, or null for <see cref="ProductCondition.None"/>.</summary>
        /// <param name="condition">The condition.</param>
        /// <returns><c>new</c>, <c>refurbished</c>, <c>used</c> or null.</returns>
        public static string? ConditionText(ProductCondition condition)
        {
            switch (condition)
            {
                case ProductCondition.New:
                    return "new";
                case ProductCondition.Refurbished:
                    return "refurbished";
                case ProductCondition.Used:
                    return "used";
                default:
                    return null;
            }
        }

        /// <summary>The feed word for an availability, or null for <see cref="ProductAvailability.None"/>.</summary>
        /// <param name="availability">The availability.</param>
        /// <returns><c>in_stock</c>, <c>out_of_stock</c>, <c>preorder</c>, <c>backorder</c> or null.</returns>
        public static string? AvailabilityText(ProductAvailability availability)
        {
            switch (availability)
            {
                case ProductAvailability.InStock:
                    return "in_stock";
                case ProductAvailability.OutOfStock:
                    return "out_of_stock";
                case ProductAvailability.Preorder:
                    return "preorder";
                case ProductAvailability.Backorder:
                    return "backorder";
                default:
                    return null;
            }
        }

        private static string? PriceText(decimal? amount, string? currency)
        {
            if (!amount.HasValue)
            {
                return null;
            }
            string value = amount.Value.ToString("0.00", CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(currency) ? value : value + " " + currency;
        }

        private static string TsvCell(object? value)
        {
            if (value is null)
            {
                return string.Empty;
            }
            string text = value is IReadOnlyDictionary<string, string> attributes
                ? JsonSerializer.Serialize(attributes)
                : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            return text.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        private static bool Blank(string? value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        private static void EnsurePublishable(IReadOnlyList<FeedProduct>? products)
        {
            if (products is null)
            {
                throw new ArgumentNullException(nameof(products));
            }
            SeoReport report = FeedValidator.Validate(products);
            if (!report.Passed)
            {
                throw new InvalidOperationException("The catalog has " + report.ErrorCount.ToString(CultureInfo.InvariantCulture) + " validation error(s): " + report.Findings[0]);
            }
        }

        private static byte[] Gzip(byte[] bytes)
        {
            using (MemoryStream output = new MemoryStream())
            {
                using (GZipStream gzip = new GZipStream(output, CompressionLevel.Optimal, true))
                {
                    gzip.Write(bytes, 0, bytes.Length);
                }
                return output.ToArray();
            }
        }
    }
}
