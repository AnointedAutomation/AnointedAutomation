// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using AnointedAutomation.SEO;
using AnointedAutomation.SEO.Feeds;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Covers the neutral product model and both feed targets of issue #700.</summary>
    public sealed class FeedTests
    {
        /// <summary>JSONL has one object per variant, including the variant axes.</summary>
        [Fact]
        public void AcpJsonLinesRendersOneRowPerVariant()
        {
            IReadOnlyList<FeedProduct> products = Catalog();

            string jsonl = AcpFeedBuilder.ToJsonLines(products);
            string[] lines = jsonl.TrimEnd('\n').Split('\n');

            Assert.Equal(2, lines.Length);
            using (JsonDocument first = JsonDocument.Parse(lines[0]))
            {
                Assert.Equal("sku-1", first.RootElement.GetProperty("item_id").GetString());
                Assert.Equal("https://shop.example/lamp?color=red", first.RootElement.GetProperty("url").GetString());
                Assert.Equal("https://shop.example/lamp-red.png", first.RootElement.GetProperty("image_url").GetString());
                Assert.Equal("Anointed Home", first.RootElement.GetProperty("seller_name").GetString());
                Assert.Equal("US", first.RootElement.GetProperty("store_country").GetString());
                Assert.Equal("US", first.RootElement.GetProperty("target_countries")[0].GetString());
                Assert.Equal("29.99 USD", first.RootElement.GetProperty("price").GetString());
                Assert.Equal("in_stock", first.RootElement.GetProperty("availability").GetString());
                Assert.Equal("Red", first.RootElement.GetProperty("variant_dict").GetProperty("color").GetString());
                Assert.Equal("group-1", first.RootElement.GetProperty("group_id").GetString());
                Assert.True(first.RootElement.GetProperty("listing_has_variations").GetBoolean());
                Assert.False(first.RootElement.TryGetProperty("id", out _));
            }
            using (JsonDocument second = JsonDocument.Parse(lines[1]))
            {
                Assert.Equal("sku-2", second.RootElement.GetProperty("item_id").GetString());
                Assert.Equal("Blue", second.RootElement.GetProperty("variant_dict").GetProperty("color").GetString());
                Assert.Equal("pre_order", second.RootElement.GetProperty("availability").GetString());
            }
        }

        /// <summary>TSV has the documented header and one escaped row per variant.</summary>
        [Fact]
        public void AcpTsvHasHeaderAndEscapedRows()
        {
            List<FeedProduct> products = new List<FeedProduct>(Catalog());
            products[0] = new FeedProduct(
                "sku-1",
                "Lamp\twith\ttabs\nand newline",
                "A warm dimmable desk lamp with a brass arm, sold in two colours for the shop catalog.",
                "https://shop.example/lamp?color=red",
                "https://shop.example/lamp-red.png")
            {
                Brand = "Anointed Home",
                SellerName = "Anointed Home",
                TargetCountries = new string[] { "US" },
                StoreCountry = "US",
                priceAmount = 29.99m,
                Currency = "USD"
            };

            string tsv = AcpFeedBuilder.ToTsv(products);
            string[] lines = tsv.TrimEnd('\n').Split('\n');

            Assert.Equal(3, lines.Length);
            Assert.Equal(string.Join("\t", AcpFeedBuilder.Columns), lines[0]);
            Assert.Contains("Lamp with tabs and newline", lines[1], StringComparison.Ordinal);
            Assert.Equal(AcpFeedBuilder.Columns.Count, lines[1].Split('\t').Length);
        }

        /// <summary>Gzipped JSONL round-trips to the plain document.</summary>
        [Fact]
        public void GzippedJsonLinesRoundTrips()
        {
            IReadOnlyList<FeedProduct> products = Catalog();

            byte[] gzip = AcpFeedBuilder.ToGzippedJsonLines(products);

            Assert.Equal(AcpFeedBuilder.ToJsonLines(products), Unzip(gzip));
        }

        /// <summary>The Merchant feed is RSS 2.0 with the Google namespace and escaped text.</summary>
        [Fact]
        public void MerchantXmlIsRssWithGoogleNamespace()
        {
            List<FeedProduct> products = new List<FeedProduct>(Catalog());
            products[0].Brand = "Lamp & Co";

            string xml = MerchantFeedBuilder.ToXml(products, "https://shop.example", "Shop", "The shop feed");

            Assert.Contains("<?xml version=\"1.0\" encoding=\"UTF-8\"?>", xml, StringComparison.Ordinal);
            Assert.Contains("<rss version=\"2.0\" xmlns:g=\"http://base.google.com/ns/1.0\">", xml, StringComparison.Ordinal);
            Assert.Contains("<g:id>sku-1</g:id>", xml, StringComparison.Ordinal);
            Assert.Contains("<g:price>29.99 USD</g:price>", xml, StringComparison.Ordinal);
            Assert.Contains("Lamp &amp; Co", xml, StringComparison.Ordinal);
            Assert.Equal(2, CountOccurrences(xml, "<item>"));
        }

        /// <summary>The gzipped Merchant feed round-trips.</summary>
        [Fact]
        public void GzippedMerchantXmlRoundTrips()
        {
            IReadOnlyList<FeedProduct> products = Catalog();

            Assert.Equal(MerchantFeedBuilder.ToXml(products, "https://shop.example"), Unzip(MerchantFeedBuilder.ToGzippedXml(products, "https://shop.example")));
        }

        /// <summary>A price without a currency is an error and a required missing price is an error.</summary>
        [Fact]
        public void ValidatorReportsPriceAndCurrencyProblems()
        {
            FeedProduct noCurrency = new FeedProduct("sku-3", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/3", "https://shop.example/3.png")
            {
                priceAmount = 10m
            };
            FeedProduct noPrice = new FeedProduct("sku-4", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/4", "https://shop.example/4.png");

            SeoReport report = FeedValidator.Validate(new FeedProduct[] { noCurrency, noPrice });

            Assert.False(report.Passed);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "feed.currency.missing", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "feed.price.missing", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
        }

        /// <summary>An unset availability is an error; the default is InStock.</summary>
        [Fact]
        public void ValidatorRequiresAvailability()
        {
            FeedProduct product = new FeedProduct("sku-5", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/5", "https://shop.example/5.png")
            {
                priceAmount = 10m,
                Currency = "USD",
                availability = ProductAvailability.None
            };

            SeoReport report = FeedValidator.Validate(new FeedProduct[] { product });

            Assert.False(report.Passed);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "feed.availability.missing", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
        }

        /// <summary>Gzipped TSV round-trips to the plain document.</summary>
        [Fact]
        public void GzippedTsvRoundTrips()
        {
            IReadOnlyList<FeedProduct> products = Catalog();

            Assert.Equal(AcpFeedBuilder.ToTsv(products), Unzip(AcpFeedBuilder.ToGzippedTsv(products)));
        }

        /// <summary>Duplicate variant ids and relative links are errors.</summary>
        [Fact]
        public void ValidatorReportsDuplicateIdsAndRelativeLinks()
        {
            FeedProduct first = new FeedProduct("sku-1", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/1", "https://shop.example/1.png");
            FeedProduct second = new FeedProduct("sku-1", "Shade", "A shade that is described for long enough to be useful to an agent.", "/shade", "https://shop.example/2.png");

            SeoReport report = FeedValidator.Validate(new FeedProduct[] { first, second });

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "feed.id.duplicate", StringComparison.Ordinal));
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "feed.link", StringComparison.Ordinal));
        }

        /// <summary>A catalog with errors cannot be rendered.</summary>
        [Fact]
        public void RendererRejectsAnInvalidCatalog()
        {
            FeedProduct product = new FeedProduct("sku-9", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/9", "https://shop.example/9.png")
            {
                priceAmount = 5m,
                Currency = "usd"
            };

            Assert.Throws<InvalidOperationException>(() => AcpFeedBuilder.ToJsonLines(new FeedProduct[] { product }));
            Assert.Throws<InvalidOperationException>(() => MerchantFeedBuilder.ToXml(new FeedProduct[] { product }, "https://shop.example"));
        }

        /// <summary>The OpenAI feed's required brand, seller and country fields fail closed.</summary>
        [Fact]
        public void AcpRequiresSellerAndCountryFields()
        {
            FeedProduct product = new FeedProduct("sku-6", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/6", "https://shop.example/6.png")
            {
                priceAmount = 10m,
                Currency = "USD"
            };

            SeoReport report = FeedValidator.Validate(new FeedProduct[] { product });

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "feed.brand.missing", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "feed.seller_name.missing", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "feed.target_countries.missing", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "feed.store_country.missing", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
        }

        /// <summary>Merchant validation does not demand the OpenAI-only brand, seller and country fields.</summary>
        [Fact]
        public void MerchantValidationUsesTheTargetsOwnRequiredFields()
        {
            FeedProduct product = new FeedProduct("sku-7", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/7", "https://shop.example/7.png")
            {
                priceAmount = 10m,
                Currency = "USD"
            };

            SeoReport merchant = FeedValidator.Validate(new FeedProduct[] { product }, FeedTarget.Merchant);
            SeoReport openai = FeedValidator.Validate(new FeedProduct[] { product }, FeedTarget.OpenAi);

            Assert.DoesNotContain(merchant.Findings, finding => finding.Code.StartsWith("feed.brand", StringComparison.Ordinal));
            Assert.DoesNotContain(merchant.Findings, finding => finding.Code.StartsWith("feed.seller_name", StringComparison.Ordinal));
            Assert.DoesNotContain(merchant.Findings, finding => finding.Code.StartsWith("feed.target_countries", StringComparison.Ordinal));
            Assert.DoesNotContain(merchant.Findings, finding => finding.Code.StartsWith("feed.store_country", StringComparison.Ordinal));
            Assert.Contains(openai.Findings, finding => string.Equals(finding.Code, "feed.brand.missing", StringComparison.Ordinal));
            Assert.Contains(openai.Findings, finding => string.Equals(finding.Code, "feed.seller_name.missing", StringComparison.Ordinal));
            Assert.Contains("<title>Lamp</title>", MerchantFeedBuilder.ToXml(new FeedProduct[] { product }, "https://shop.example"), StringComparison.Ordinal);
        }

        /// <summary>A variant needs its five required fields at construction.</summary>
        [Fact]
        public void ProductRequiresItsFiveFields()
        {
            Assert.Throws<ArgumentException>(() => new FeedProduct("", "Lamp", "Description", "https://shop.example", "https://shop.example/a.png"));
            Assert.Throws<ArgumentException>(() => new FeedProduct("sku", "", "Description", "https://shop.example", "https://shop.example/a.png"));
            Assert.Throws<ArgumentException>(() => new FeedProduct("sku", "Lamp", "", "https://shop.example", "https://shop.example/a.png"));
            Assert.Throws<ArgumentException>(() => new FeedProduct("sku", "Lamp", "Description", "", "https://shop.example/a.png"));
            Assert.Throws<ArgumentException>(() => new FeedProduct("sku", "Lamp", "Description", "https://shop.example", " "));
        }

        private static IReadOnlyList<FeedProduct> Catalog()
        {
            FeedProduct first = new FeedProduct(
                "sku-1",
                "Desk lamp",
                "A warm dimmable desk lamp with a brass arm, sold in two colours for the shop catalog.",
                "https://shop.example/lamp?color=red",
                "https://shop.example/lamp-red.png")
            {
                Brand = "Anointed Home",
                SellerName = "Anointed Home",
                TargetCountries = new string[] { "US" },
                StoreCountry = "US",
                Gtin = "0123456789012",
                Mpn = "LAMP-RED",
                ItemGroupId = "group-1",
                condition = ProductCondition.New,
                availability = ProductAvailability.InStock,
                priceAmount = 29.99m,
                Currency = "USD",
                salePriceAmount = 24.99m,
                VariantAttributes = new Dictionary<string, string> { ["color"] = "Red", ["size"] = "Small" }
            };
            FeedProduct second = new FeedProduct(
                "sku-2",
                "Desk lamp",
                "A warm dimmable desk lamp with a brass arm, sold in two colours for the shop catalog.",
                "https://shop.example/lamp?color=blue",
                "https://shop.example/lamp-blue.png")
            {
                Brand = "Anointed Home",
                SellerName = "Anointed Home",
                TargetCountries = new string[] { "US" },
                StoreCountry = "US",
                Gtin = "0123456789029",
                Mpn = "LAMP-BLUE",
                ItemGroupId = "group-1",
                condition = ProductCondition.New,
                availability = ProductAvailability.Preorder,
                priceAmount = 29.99m,
                Currency = "USD",
                VariantAttributes = new Dictionary<string, string> { ["color"] = "Blue", ["size"] = "Small" }
            };
            return new FeedProduct[] { first, second };
        }

        private static string Unzip(byte[] bytes)
        {
            using (GZipStream gzip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress))
            using (StreamReader reader = new StreamReader(gzip, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }
    }
}
