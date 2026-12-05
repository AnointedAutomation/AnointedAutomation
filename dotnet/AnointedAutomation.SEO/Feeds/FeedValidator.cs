// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.SEO.Feeds
{
    /// <summary>
    /// Checks a neutral product catalog before it is rendered to either feed target. Findings are machine readable so
    /// the audit CLI and a build script can fail on the same rules.
    /// </summary>
    public static class FeedValidator
    {
        /// <summary>Validates every variant in a catalog.</summary>
        /// <param name="products">The variants. Null or empty is an error: an empty feed is not publishable.</param>
        /// <returns>A report with one finding per problem.</returns>
        public static SeoReport Validate(IEnumerable<FeedProduct>? products)
        {
            SeoReport report = new SeoReport();
            if (products is null)
            {
                report.Add(new SeoFinding("feed.catalog.missing", SeoSeverity.Error, "The product catalog is null."));
                return report;
            }

            List<FeedProduct> items = new List<FeedProduct>(products);
            if (items.Count == 0)
            {
                report.Add(new SeoFinding("feed.catalog.empty", SeoSeverity.Error, "The product catalog has no variants."));
                return report;
            }

            Dictionary<string, int> ids = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < items.Count; i++)
            {
                FeedProduct product = items[i];
                string page = product.Id;

                if (ids.TryGetValue(product.Id, out int firstIndex))
                {
                    report.Add(new SeoFinding(
                        "feed.id.duplicate",
                        SeoSeverity.Error,
                        "Variant id repeats the one at index " + firstIndex.ToString(CultureInfo.InvariantCulture) + ".",
                        page));
                }
                else
                {
                    ids.Add(product.Id, i);
                }

                ValidateUrl(report, product.Link, "feed.link", page, "Product link");
                ValidateUrl(report, product.ImageLink, "feed.image_link", page, "Image link");

                if (product.priceAmount.HasValue)
                {
                    if (product.priceAmount.Value < 0m)
                    {
                        report.Add(new SeoFinding("feed.price.negative", SeoSeverity.Error, "Price cannot be negative.", page));
                    }
                    if (string.IsNullOrWhiteSpace(product.Currency))
                    {
                        report.Add(new SeoFinding("feed.currency.missing", SeoSeverity.Error, "A price needs an ISO 4217 currency.", page));
                    }
                }
                else
                {
                    report.Add(new SeoFinding("feed.price.missing", SeoSeverity.Error, "A price is required; agents cannot compare the offer without one.", page));
                }

                if (product.salePriceAmount.HasValue)
                {
                    if (!product.priceAmount.HasValue)
                    {
                        report.Add(new SeoFinding("feed.sale_price.without_price", SeoSeverity.Error, "A sale price needs a regular price.", page));
                    }
                    else if (product.salePriceAmount.Value >= product.priceAmount.Value)
                    {
                        report.Add(new SeoFinding("feed.sale_price.not_lower", SeoSeverity.Warning, "Sale price is not below the regular price.", page));
                    }
                }

                if (!string.IsNullOrWhiteSpace(product.Currency) && !IsCurrencyCode(product.Currency!))
                {
                    report.Add(new SeoFinding("feed.currency.invalid", SeoSeverity.Error, "Currency must be three uppercase ISO 4217 letters.", page));
                }

                if (!string.IsNullOrWhiteSpace(product.Gtin) && !IsGtin(product.Gtin!))
                {
                    report.Add(new SeoFinding("feed.gtin.invalid", SeoSeverity.Error, "GTIN must be 8, 12, 13 or 14 digits.", page));
                }

                if (product.availability == ProductAvailability.None)
                {
                    report.Add(new SeoFinding("feed.availability.missing", SeoSeverity.Error, "Availability is required for both the ACP and Google Merchant feeds.", page));
                }

                if (product.condition == ProductCondition.None)
                {
                    report.Add(new SeoFinding("feed.condition.missing", SeoSeverity.Info, "Condition is not set; the feed says new by default.", page));
                }

                if (product.Description.Length < 50)
                {
                    report.Add(new SeoFinding("feed.description.short", SeoSeverity.Info, "Description is under 50 characters; agents have little to read.", page));
                }

                if (!string.IsNullOrWhiteSpace(product.ItemGroupId) && string.Equals(product.ItemGroupId, product.Id, StringComparison.Ordinal))
                {
                    report.Add(new SeoFinding("feed.item_group.same_as_id", SeoSeverity.Info, "Item group id equals the variant id; variants should share a different group id.", page));
                }
            }

            return report;
        }

        /// <summary>True when the catalog validates with no errors.</summary>
        /// <param name="products">The variants to check.</param>
        /// <returns>True when no finding has <see cref="SeoSeverity.Error"/>.</returns>
        public static bool IsPublishable(IEnumerable<FeedProduct>? products)
        {
            return Validate(products).Passed;
        }

        private static void ValidateUrl(SeoReport report, string value, string code, string page, string label)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                report.Add(new SeoFinding(code, SeoSeverity.Error, label + " must be an absolute http or https URL.", page));
            }
        }

        private static bool IsCurrencyCode(string value)
        {
            if (value.Length != 3)
            {
                return false;
            }
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] < 'A' || value[i] > 'Z')
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsGtin(string value)
        {
            if (value.Length != 8 && value.Length != 12 && value.Length != 13 && value.Length != 14)
            {
                return false;
            }
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] < '0' || value[i] > '9')
                {
                    return false;
                }
            }
            return true;
        }
    }
}
