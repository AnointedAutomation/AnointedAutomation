// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.SEO;
using AnointedAutomation.SEO.JsonLd;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    public class JsonLdTests
    {
        private static JsonLdProduct ValidProduct()
        {
            return new JsonLdProduct("Widget", new[] { new JsonLdOffer("9.99", "USD") })
            {
                Description = "A widget.",
                Images = new[] { "https://example.com/widget.png" },
                Brand = "Anointed",
                Sku = "W-1",
                Url = "https://example.com/widget"
            };
        }

        [Fact]
        public void ProductRequiresNameAndAtLeastOneOffer()
        {
            Assert.Throws<ArgumentException>(() => new JsonLdProduct(" ", new[] { new JsonLdOffer("9.99", "USD") }));
            Assert.Throws<ArgumentException>(() => new JsonLdProduct("Widget", Array.Empty<JsonLdOffer>()));
        }

        [Fact]
        public void ProductRendersSchemaOrgShape()
        {
            using JsonDocument document = JsonDocument.Parse(ValidProduct().ToJson());
            JsonElement root = document.RootElement;

            Assert.Equal("https://schema.org", root.GetProperty("@context").GetString());
            Assert.Equal("Product", root.GetProperty("@type").GetString());
            Assert.Equal("Widget", root.GetProperty("name").GetString());
            Assert.Equal("https://example.com/widget.png", root.GetProperty("image")[0].GetString());
            Assert.Equal("Brand", root.GetProperty("brand").GetProperty("@type").GetString());
            Assert.Equal("Anointed", root.GetProperty("brand").GetProperty("name").GetString());
            Assert.Equal("9.99", root.GetProperty("offers")[0].GetProperty("price").GetString());
            Assert.Equal("USD", root.GetProperty("offers")[0].GetProperty("priceCurrency").GetString());
            Assert.Equal("Offer", root.GetProperty("offers")[0].GetProperty("@type").GetString());
        }

        [Fact]
        public void GtinUsesTheGtinTypeOrDefaultsToGtin13()
        {
            JsonLdProduct product = new JsonLdProduct("Widget", new[] { new JsonLdOffer("9.99", "USD") })
            {
                Gtin = "0123456789012"
            };
            JsonLdProduct upc = new JsonLdProduct("Widget", new[] { new JsonLdOffer("9.99", "USD") })
            {
                Gtin = "012345678905",
                GtinType = "gtin12"
            };

            using JsonDocument document = JsonDocument.Parse(product.ToJson());
            using JsonDocument upcDocument = JsonDocument.Parse(upc.ToJson());

            Assert.Equal("0123456789012", document.RootElement.GetProperty("gtin13").GetString());
            Assert.Equal("012345678905", upcDocument.RootElement.GetProperty("gtin12").GetString());
        }

        [Fact]
        public void ScriptTagCannotBeClosedByAValue()
        {
            JsonLdProduct hostile = new JsonLdProduct("</script><script>alert(1)</script>", new[] { new JsonLdOffer("1.00", "USD") });
            string tag = hostile.ToScriptTag();

            Assert.StartsWith("<script type=\"application/ld+json\">", tag);
            Assert.Equal(tag.Length - "</script>".Length, tag.IndexOf("</script>", StringComparison.Ordinal));
            Assert.Contains("\\u003C/script", tag);
        }

        [Fact]
        public void ValidProductHasNoFindingsAndMissingRecommendationsWarn()
        {
            Assert.Empty(ValidProduct().Validate().Findings);

            SeoReport bare = new JsonLdProduct("Widget", new[] { new JsonLdOffer("9.99", "USD") }).Validate();
            Assert.True(bare.Passed);
            Assert.Contains(bare.Findings, finding => string.Equals(finding.Code, "jsonld.product.image.missing", StringComparison.Ordinal));
            Assert.Contains(bare.Findings, finding => string.Equals(finding.Code, "jsonld.product.description.missing", StringComparison.Ordinal));
            Assert.Contains(bare.Findings, finding => string.Equals(finding.Code, "jsonld.product.brand.missing", StringComparison.Ordinal));
            Assert.Contains(bare.Findings, finding => string.Equals(finding.Code, "jsonld.product.identifier.missing", StringComparison.Ordinal));
        }

        [Fact]
        public void OfferRejectsMissingPriceAndCurrency()
        {
            Assert.Throws<ArgumentException>(() => new JsonLdOffer(" ", "USD"));
            Assert.Throws<ArgumentException>(() => new JsonLdOffer("9.99", " "));

            SeoReport report = new JsonLdOffer("-1", "usd").Validate();
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.offer.price.invalid", StringComparison.Ordinal));
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.offer.currency.invalid", StringComparison.Ordinal));
        }

        [Fact]
        public void OfferWritesAvailabilityAndSeller()
        {
            JsonLdOffer offer = new JsonLdOffer("9.99", "USD")
            {
                Availability = JsonLdAvailability.InStock,
                SellerName = "Anointed"
            };
            JsonObject node = new JsonObject();
            offer.WriteTo(node);

            JsonNode? availability = node["availability"];
            Assert.NotNull(availability);
            Assert.Equal("https://schema.org/InStock", availability.GetValue<string>());
            JsonNode? seller = node["seller"];
            Assert.NotNull(seller);
            JsonNode? sellerType = seller["@type"];
            Assert.NotNull(sellerType);
            Assert.Equal("Organization", sellerType.GetValue<string>());
            JsonNode? sellerName = seller["name"];
            Assert.NotNull(sellerName);
            Assert.Equal("Anointed", sellerName.GetValue<string>());
        }

        [Fact]
        public void AggregateRatingRequiresACountAndAValidScale()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new JsonLdAggregateRating(4.5, 0, 5, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new JsonLdAggregateRating(4.5, 2, 1, 5));

            SeoReport report = new JsonLdAggregateRating(9, 3, 5, 1).Validate();
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.rating.value.outOfRange", StringComparison.Ordinal));
        }

        [Fact]
        public void SearchActionWritesTheGoogleTemplateAndValidatesIt()
        {
            JsonLdSearchAction action = new JsonLdSearchAction("https://example.com/search?q={search_term_string}");
            JsonObject node = new JsonObject();
            action.WriteTo(node);

            JsonNode? type = node["@type"];
            Assert.NotNull(type);
            Assert.Equal("SearchAction", type.GetValue<string>());
            JsonNode? queryInput = node["query-input"];
            Assert.NotNull(queryInput);
            Assert.Equal("required name=search_term_string", queryInput.GetValue<string>());
            JsonNode? target = node["target"];
            Assert.NotNull(target);
            JsonNode? urlTemplate = target["urlTemplate"];
            Assert.NotNull(urlTemplate);
            Assert.Equal("https://example.com/search?q={search_term_string}", urlTemplate.GetValue<string>());
            Assert.True(action.Validate().Passed);

            SeoReport broken = new JsonLdSearchAction("https://example.com/search").Validate();
            Assert.Contains(broken.Findings, finding => string.Equals(finding.Code, "jsonld.searchAction.template.invalid", StringComparison.Ordinal));
        }

        [Fact]
        public void OrganizationWarnsWithoutALogo()
        {
            SeoReport report = new JsonLdOrganization("Anointed", "https://example.com").Validate();
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.organization.logo.missing", StringComparison.Ordinal));

            SeoReport withLogo = new JsonLdOrganization("Anointed", "https://example.com")
            {
                Logo = "https://example.com/logo.png"
            }.Validate();
            Assert.DoesNotContain(withLogo.Findings, finding => string.Equals(finding.Code, "jsonld.organization.logo.missing", StringComparison.Ordinal));
        }

        [Fact]
        public void WebSiteWarnsWithoutASearchAction()
        {
            SeoReport report = new JsonLdWebSite("Anointed", "https://example.com").Validate();
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.webSite.searchAction.missing", StringComparison.Ordinal));

            SeoReport withAction = new JsonLdWebSite("Anointed", "https://example.com")
            {
                SearchAction = new JsonLdSearchAction("https://example.com/search?q={search_term_string}")
            }.Validate();
            Assert.DoesNotContain(withAction.Findings, finding => string.Equals(finding.Code, "jsonld.webSite.searchAction.missing", StringComparison.Ordinal));
        }

        [Fact]
        public void BreadcrumbPositionsAreAssignedFromTheOrder()
        {
            JsonLdBreadcrumbList trail = new JsonLdBreadcrumbList(new[]
            {
                new JsonLdBreadcrumbItem("Home", "https://example.com/"),
                new JsonLdBreadcrumbItem("Docs", "https://example.com/docs"),
                new JsonLdBreadcrumbItem("Page")
            });

            using JsonDocument document = JsonDocument.Parse(trail.ToJson());
            JsonElement items = document.RootElement.GetProperty("itemListElement");

            Assert.Equal(3, items.GetArrayLength());
            Assert.Equal(1, items[0].GetProperty("position").GetInt32());
            Assert.Equal(3, items[2].GetProperty("position").GetInt32());
            Assert.False(items[2].TryGetProperty("item", out _));
            Assert.True(trail.Validate().Passed);
        }

        [Fact]
        public void BreadcrumbRequiresAUrlOnEveryCrumbButTheLast()
        {
            SeoReport report = new JsonLdBreadcrumbList(new[]
            {
                new JsonLdBreadcrumbItem("Home"),
                new JsonLdBreadcrumbItem("Page")
            }).Validate();

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.breadcrumb.item.missing", StringComparison.Ordinal));
            Assert.False(report.Passed);
        }

        [Fact]
        public void FaqWarnsAboutDuplicateQuestions()
        {
            SeoReport report = new JsonLdFaqPage(new[]
            {
                new JsonLdQuestion("Is it free?", "Yes."),
                new JsonLdQuestion("is it FREE?", "Yes.")
            }).Validate();

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.faq.duplicate", StringComparison.Ordinal));
        }

        [Fact]
        public void ArticleRequiresAnImageAndWarnsAboutMissingRecommendations()
        {
            Assert.Throws<ArgumentException>(() =>
                new JsonLdArticle("Headline", new JsonLdPerson("Alexander"), DateTimeOffset.UtcNow, " "));

            JsonLdArticle article = new JsonLdArticle(
                new string('x', 120),
                new JsonLdPerson("Alexander"),
                new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
                "https://example.com/article.png");

            SeoReport report = article.Validate();
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.article.headline.tooLong", StringComparison.Ordinal));
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.article.publisher.missing", StringComparison.Ordinal));
            Assert.Contains("2026-01-02T00:00:00", article.ToJson());
        }

        [Fact]
        public void ArticleWritesThePublisherAsANestedOrganization()
        {
            JsonLdArticle article = new JsonLdArticle(
                "Headline",
                new JsonLdPerson("Alexander"),
                new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
                "https://example.com/article.png")
            {
                Publisher = new JsonLdOrganization("Anointed", "https://example.com")
                {
                    Logo = "https://example.com/logo.png"
                }
            };

            using JsonDocument document = JsonDocument.Parse(article.ToJson());
            JsonElement publisher = document.RootElement.GetProperty("publisher");

            Assert.Equal("Organization", publisher.GetProperty("@type").GetString());
            Assert.Equal("Anointed", publisher.GetProperty("name").GetString());
        }

        [Fact]
        public void LocalBusinessRequiresAnAddressAndWarnsWithoutContactDetails()
        {
            Assert.Throws<ArgumentException>(() => new JsonLdLocalBusiness(" ", new JsonLdPostalAddress("1 Main St", "Town", "12345", "US")));
            Assert.Throws<ArgumentNullException>(() => new JsonLdLocalBusiness("Shop", null!));

            SeoReport report = new JsonLdLocalBusiness("Shop", new JsonLdPostalAddress("1 Main St", "Town", "12345", "US")).Validate();
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "jsonld.localBusiness.telephone.missing", StringComparison.Ordinal));
            Assert.True(report.Passed);
        }

        [Fact]
        public void AddressWritesItsParts()
        {
            JsonLdPostalAddress address = new JsonLdPostalAddress("1 Main St", "Town", "12345", "US")
            {
                AddressRegion = "CA"
            };
            JsonObject node = new JsonObject();
            address.WriteTo(node);

            JsonNode? type = node["@type"];
            Assert.NotNull(type);
            Assert.Equal("PostalAddress", type.GetValue<string>());
            JsonNode? street = node["streetAddress"];
            Assert.NotNull(street);
            Assert.Equal("1 Main St", street.GetValue<string>());
            JsonNode? region = node["addressRegion"];
            Assert.NotNull(region);
            Assert.Equal("CA", region.GetValue<string>());
            JsonNode? country = node["addressCountry"];
            Assert.NotNull(country);
            Assert.Equal("US", country.GetValue<string>());
        }
    }
}
