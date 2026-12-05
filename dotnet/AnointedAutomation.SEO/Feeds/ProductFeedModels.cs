// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Feeds
{
    /// <summary>
    /// Physical condition of a product, as both the OpenAI Agentic Commerce Protocol and Google Merchant Center
    /// define it. <see cref="None"/> is the undetermined value (the enum convention for value 0).
    /// </summary>
    public enum ProductCondition
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A brand new product.</summary>
        New = 1,

        /// <summary>Professionally restored to working order.</summary>
        Refurbished = 2,

        /// <summary>Previously used and sold as is.</summary>
        Used = 3
    }

    /// <summary>
    /// Availability of a product. <see cref="None"/> is the undetermined value (the enum convention for value 0).
    /// </summary>
    public enum ProductAvailability
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Available to ship now.</summary>
        InStock = 1,

        /// <summary>Not available.</summary>
        OutOfStock = 2,

        /// <summary>Can be ordered before release.</summary>
        Preorder = 3,

        /// <summary>Can be ordered, ships later.</summary>
        Backorder = 4,

        /// <summary>Stock status is not known; the feed says <c>unknown</c>.</summary>
        Unknown = 5
    }

    /// <summary>
    /// One neutral product variant. The same instance renders to the OpenAI Agentic Commerce Protocol feed and to the
    /// Google Merchant Center feed, so a site describes its catalog once. One instance is one variant: variants of the
    /// same product share <see cref="ItemGroupId"/> and differ in <see cref="VariantAttributes"/>.
    /// </summary>
    public sealed class FeedProduct
    {
        /// <summary>Creates a variant. The five required fields are enforced here and cannot be blank.</summary>
        /// <param name="id">Stable offer id, unique in the feed. Not null or blank.</param>
        /// <param name="title">Product title. Not null or blank.</param>
        /// <param name="description">Product description. Not null or blank.</param>
        /// <param name="link">Absolute product page URL. Not null or blank.</param>
        /// <param name="imageLink">Absolute image URL. Not null or blank.</param>
        /// <exception cref="ArgumentException">A required field is null, blank or whitespace.</exception>
        public FeedProduct(string id, string title, string description, string link, string imageLink)
        {
            Id = Require(id, nameof(id));
            Title = Require(title, nameof(title));
            Description = Require(description, nameof(description));
            Link = Require(link, nameof(link));
            ImageLink = Require(imageLink, nameof(imageLink));
            condition = ProductCondition.New;
            availability = ProductAvailability.InStock;
        }

        /// <summary>Stable offer id, unique in the feed.</summary>
        public string Id { get; }

        /// <summary>Product title.</summary>
        public string Title { get; }

        /// <summary>Product description.</summary>
        public string Description { get; }

        /// <summary>Absolute product page URL.</summary>
        public string Link { get; }

        /// <summary>Absolute image URL.</summary>
        public string ImageLink { get; }

        /// <summary>Brand name. Required by the OpenAI product feed.</summary>
        public string? Brand { get; set; }

        /// <summary>Seller or merchant of record for this variant. Required by the OpenAI product feed.</summary>
        public string? SellerName { get; set; }

        /// <summary>Seller storefront or profile URL, when the seller publishes one.</summary>
        public string? SellerUrl { get; set; }

        /// <summary>Stable offer id, when offers share a product URL.</summary>
        public string? OfferId { get; set; }

        /// <summary>Destination countries as uppercase ISO 3166-1 alpha-2 codes. Required by the OpenAI feed.</summary>
        public IReadOnlyList<string>? TargetCountries { get; set; }

        /// <summary>Country of the seller's store as an uppercase ISO 3166-1 alpha-2 code. Required by the OpenAI feed.</summary>
        public string? StoreCountry { get; set; }

        /// <summary>Whether ChatGPT search may show the item; null omits the field.</summary>
        public bool? IsEligibleSearch { get; set; }

        /// <summary>GTIN-8, GTIN-12 (UPC), GTIN-13 (EAN) or GTIN-14, digits only.</summary>
        public string? Gtin { get; set; }

        /// <summary>Manufacturer part number.</summary>
        public string? Mpn { get; set; }

        /// <summary>Groups the variants of one product; every variant keeps its own <see cref="Id"/>.</summary>
        public string? ItemGroupId { get; set; }

        /// <summary>Physical condition. Defaults to <see cref="ProductCondition.New"/>.</summary>
        public ProductCondition condition { get; set; }

        /// <summary>Availability. Defaults to <see cref="ProductAvailability.InStock"/>.</summary>
        public ProductAvailability availability { get; set; }

        /// <summary>Regular price amount, without a currency symbol. Required for a priced offer.</summary>
        public decimal? priceAmount { get; set; }

        /// <summary>ISO 4217 currency of <see cref="priceAmount"/> and <see cref="salePriceAmount"/>.</summary>
        public string? Currency { get; set; }

        /// <summary>Discounted price amount, when the product is on sale.</summary>
        public decimal? salePriceAmount { get; set; }

        /// <summary>Variant axes such as colour and size. Omitted from the feed when null or empty.</summary>
        public IReadOnlyDictionary<string, string>? VariantAttributes { get; set; }

        private static string Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("A feed product needs this field.", name);
            }
            return value;
        }
    }
}
