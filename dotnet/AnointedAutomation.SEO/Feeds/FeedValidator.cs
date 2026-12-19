// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.SEO.Feeds
{
    /// <summary>Which feed target's required fields the validator checks.</summary>
    public enum FeedTarget
    {
        /// <summary>OpenAI's flat product upload, which requires brand, seller and country fields.</summary>
        OpenAi,

        /// <summary>Google Merchant Center RSS 2.0, which uses the common offer fields only.</summary>
        Merchant,

        /// <summary>Both targets: the strict union, so one catalog can be published to either.</summary>
        All
    }

    /// <summary>
    /// Checks a neutral product catalog before it is rendered to either feed target. Findings are machine readable so
    /// the audit CLI and a build script can fail on the same rules.
    /// </summary>
    public static class FeedValidator
    {

        /// <summary>True when the catalog validates with no errors.</summary>
        /// <param name="products">The variants to check.</param>
        /// <param name="target">The target whose required fields to check; the default checks the strict union.</param>
        /// <returns>True when no finding has <see cref="SeoSeverity.Error"/>.</returns>
        public static bool IsPublishable(IEnumerable<FeedProduct>? products, FeedTarget target = FeedTarget.All)
        {
            return Validate(products, target).Passed;
        }
        /// <summary>Validates every variant in a catalog.</summary>
        /// <param name="products">The variants. Null or empty is an error: an empty feed is not publishable.</param>
        /// <param name="target">The target whose required fields to check; the default checks the strict union.</param>
        /// <returns>A report with one finding per problem.</returns>
        public static SeoReport Validate(IEnumerable<FeedProduct>? products, FeedTarget target = FeedTarget.All)
        {
            SeoReport report = new SeoReport();
            if (products == null)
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

            bool requireOpenAiFields = target != FeedTarget.Merchant;
            Dictionary<string, int> ids = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < items.Count; i++)
            {
                FeedProduct product = items[i];
                ValidateDuplicateId(report, ids, product, i);
                ValidateProduct(report, product, requireOpenAiFields);
            }

            return report;
        }

        private static bool IsCountryCode(string? value)
        {
            if (value == null || value.Length != 2)
            {
                return false;
            }
            return value[0] >= 'A' && value[0] <= 'Z' && value[1] >= 'A' && value[1] <= 'Z';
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

        private static void ValidateBaseLinks(SeoReport report, FeedProduct product)
        {
            ValidateUrl(report, product.Link, "feed.link", product.Id, "Product link");
            ValidateUrl(report, product.ImageLink, "feed.image_link", product.Id, "Image link");
        }

        private static void ValidateClassification(SeoReport report, FeedProduct product)
        {
            string page = product.Id;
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
        }

        private static void ValidateCodes(SeoReport report, FeedProduct product)
        {
            string page = product.Id;
            if (!string.IsNullOrWhiteSpace(product.Currency) && !IsCurrencyCode(product.Currency))
            {
                report.Add(new SeoFinding("feed.currency.invalid", SeoSeverity.Error, "Currency must be three uppercase ISO 4217 letters.", page));
            }
            if (!string.IsNullOrWhiteSpace(product.Gtin) && !IsGtin(product.Gtin))
            {
                report.Add(new SeoFinding("feed.gtin.invalid", SeoSeverity.Error, "GTIN must be 8, 12, 13 or 14 digits.", page));
            }
        }

        private static void ValidateCountryCodes(SeoReport report, string page, IReadOnlyList<string> targetCountries)
        {
            for (int countryIndex = 0; countryIndex < targetCountries.Count; countryIndex++)
            {
                if (!IsCountryCode(targetCountries[countryIndex]))
                {
                    report.Add(new SeoFinding("feed.target_countries.invalid", SeoSeverity.Error, "Target countries must be uppercase ISO 3166-1 alpha-2 codes.", page));
                    break;
                }
            }
        }

        private static void ValidateDuplicateId(SeoReport report, Dictionary<string, int> ids, FeedProduct product, int index)
        {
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
                ids.Add(product.Id, index);
            }
        }

        private static void ValidateGrouping(SeoReport report, FeedProduct product)
        {
            string page = product.Id;
            bool hasVariants = product.VariantAttributes != null && product.VariantAttributes.Count > 0;
            bool hasGroup = !string.IsNullOrWhiteSpace(product.ItemGroupId);
            if (hasVariants && !hasGroup)
            {
                report.Add(new SeoFinding("feed.group_id.missing", SeoSeverity.Error, "Variant attributes need a group id so agents can keep the variants together.", page));
            }
            else if (hasGroup && !hasVariants)
            {
                report.Add(new SeoFinding("feed.variant_dict.missing", SeoSeverity.Info, "A group id without variant attributes is a group of one; add the selected options.", page));
            }
            if (hasGroup && string.Equals(product.ItemGroupId, product.Id, StringComparison.Ordinal))
            {
                report.Add(new SeoFinding("feed.item_group.same_as_id", SeoSeverity.Error, "The group id must differ from the variant id.", page));
            }
        }

        private static void ValidateOpenAiRequired(SeoReport report, FeedProduct product, bool requireOpenAiFields)
        {
            string page = product.Id;
            if (requireOpenAiFields && string.IsNullOrWhiteSpace(product.Brand))
            {
                report.Add(new SeoFinding("feed.brand.missing", SeoSeverity.Error, "A brand is required; the OpenAI product feed will reject a row without one.", page));
            }
            if (requireOpenAiFields && string.IsNullOrWhiteSpace(product.SellerName))
            {
                report.Add(new SeoFinding("feed.seller_name.missing", SeoSeverity.Error, "A seller name is required; the OpenAI product feed will reject a row without one.", page));
            }
        }

        private static void ValidatePricing(SeoReport report, FeedProduct product)
        {
            string page = product.Id;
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
        }

        private static void ValidateProduct(SeoReport report, FeedProduct product, bool requireOpenAiFields)
        {
            ValidateBaseLinks(report, product);
            ValidateOpenAiRequired(report, product, requireOpenAiFields);
            ValidateSellerUrl(report, product);
            ValidateTargetCountries(report, product, requireOpenAiFields);
            ValidateStoreCountry(report, product, requireOpenAiFields);
            ValidatePricing(report, product);
            ValidateCodes(report, product);
            ValidateClassification(report, product);
            ValidateGrouping(report, product);
        }

        private static void ValidateSellerUrl(SeoReport report, FeedProduct product)
        {
            if (!string.IsNullOrWhiteSpace(product.SellerUrl))
            {
                ValidateUrl(report, product.SellerUrl, "feed.seller_url", product.Id, "Seller URL");
            }
        }

        private static void ValidateStoreCountry(SeoReport report, FeedProduct product, bool requireOpenAiFields)
        {
            if (requireOpenAiFields && !IsCountryCode(product.StoreCountry))
            {
                report.Add(new SeoFinding("feed.store_country.missing", SeoSeverity.Error, "A store country (uppercase ISO 3166-1 alpha-2) is required for the OpenAI product feed.", product.Id));
            }
        }

        private static void ValidateTargetCountries(SeoReport report, FeedProduct product, bool requireOpenAiFields)
        {
            string page = product.Id;
            IReadOnlyList<string>? targetCountries = product.TargetCountries;
            if (requireOpenAiFields && (targetCountries == null || targetCountries.Count == 0))
            {
                report.Add(new SeoFinding("feed.target_countries.missing", SeoSeverity.Error, "At least one target country is required for the OpenAI product feed.", page));
            }
            else if (requireOpenAiFields && targetCountries != null)
            {
                ValidateCountryCodes(report, page, targetCountries);
            }
        }

        private static void ValidateUrl(SeoReport report, string value, string code, string page, string label)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                || (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal) && !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)))
            {
                report.Add(new SeoFinding(code, SeoSeverity.Error, label + " must be an absolute http or https URL.", page));
            }
        }
    }
}
