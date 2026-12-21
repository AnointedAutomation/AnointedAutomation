// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{
    /// <summary>
    /// A schema.org <c>Product</c> for merchant listing and product snippet rich results. The name and at least one
    /// offer are required and have no defaults.
    /// </summary>
    public sealed class JsonLdProduct : JsonLdNode
    {
        /// <summary>Creates a product.</summary>
        /// <param name="name">The product name. Not null or empty.</param>
        /// <param name="offers">At least one offer. Not null or empty.</param>
        /// <exception cref="ArgumentException">The name is null or empty, or no offer is supplied.</exception>
        public JsonLdProduct(string name, IEnumerable<JsonLdOffer> offers)
            : base("Product")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A product needs a name.", nameof(name));
            }
            if (offers == null)
            {
                throw new ArgumentException("A product needs offers.", nameof(offers));
            }
            List<JsonLdOffer> list = new List<JsonLdOffer>(offers);
            if (list.Count == 0)
            {
                throw new ArgumentException("A product needs at least one offer.", nameof(offers));
            }
            Name = name;
            Offers = list;
        }

        /// <summary>The product's aggregate rating.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
        public JsonLdAggregateRating? AggregateRating { get; init; }

        /// <summary>The brand name, written as a <c>Brand</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        public string? Brand { get; init; }

        /// <summary>The product description.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public string? Description { get; init; }

        /// <summary>The GTIN, GTIN-8, UPC, EAN or ISBN value.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        public string? Gtin { get; init; }

        /// <summary>The GTIN property to write the value under; <c>gtin13</c> when omitted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        public string? GtinType { get; init; }

        /// <summary>The product images; Google asks for at least one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public IReadOnlyList<string>? Images { get; init; }

        /// <summary>The product name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Name { get; }

        /// <summary>The product's offers, one per variant or seller.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public IReadOnlyList<JsonLdOffer> Offers { get; }

        /// <summary>The stock keeping unit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        public string? Sku { get; init; }

        /// <summary>The canonical product URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
        public string? Url { get; init; }

        /// <summary>Validates the product against the Google product snippet requirements.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            if (Images == null || Images.Count == 0)
            {
                report.Add(new SeoFinding("jsonld.product.image.missing", SeoSeverity.Warning, "Google asks for at least one product image.", Name));
            }
            else
            {
                JsonLdRules.CheckImageList(report, "jsonld.product.image.invalid", Images, "image");
            }
            if (string.IsNullOrWhiteSpace(Description))
            {
                report.Add(new SeoFinding("jsonld.product.description.missing", SeoSeverity.Warning, "Google recommends a product description.", Name));
            }
            if (string.IsNullOrWhiteSpace(Brand))
            {
                report.Add(new SeoFinding("jsonld.product.brand.missing", SeoSeverity.Warning, "Google recommends a brand.", Name));
            }
            if (string.IsNullOrWhiteSpace(Sku) && string.IsNullOrWhiteSpace(Gtin))
            {
                report.Add(new SeoFinding("jsonld.product.identifier.missing", SeoSeverity.Info, "Add a sku or a GTIN to help matching.", Name));
            }
            JsonLdRules.CheckUrl(report, "jsonld.product.url.invalid", Url, "url", SeoSeverity.Warning);
            ValidateOffers(report);
        }

        /// <summary>Writes the product's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["name"] = Name;
            JsonLdRules.Put(properties, "description", Description);
            JsonLdRules.PutList(properties, "image", Images);
            if (!string.IsNullOrWhiteSpace(Brand))
            {
                properties["brand"] = new JsonObject
                {
                    ["@type"] = "Brand",
                    ["name"] = Brand
                };
            }
            JsonLdRules.Put(properties, "sku", Sku);
            if (!string.IsNullOrWhiteSpace(Gtin))
            {
                properties[string.IsNullOrWhiteSpace(GtinType) ? "gtin13" : GtinType] = Gtin;
            }
            JsonLdRules.Put(properties, "url", Url);
            JsonArray offers = new JsonArray();
            for (int i = 0; i < Offers.Count; i++)
            {
                JsonObject offer = new JsonObject();
                Offers[i].WriteTo(offer);
                offers.Add(offer);
            }
            properties["offers"] = offers;
            if (AggregateRating != null)
            {
                JsonObject rating = new JsonObject();
                AggregateRating.WriteTo(rating);
                properties["aggregateRating"] = rating;
            }
        }

        private void ValidateOffers(SeoReport report)
        {
            for (int i = 0; i < Offers.Count; i++)
            {
                SeoReport offerReport = Offers[i].Validate();
                for (int j = 0; j < offerReport.Findings.Count; j++)
                {
                    report.Add(offerReport.Findings[j]);
                }
            }
            if (AggregateRating != null)
            {
                SeoReport ratingReport = AggregateRating.Validate();
                for (int j = 0; j < ratingReport.Findings.Count; j++)
                {
                    report.Add(ratingReport.Findings[j]);
                }
            }
        }
    }

    /// <summary>
    /// A schema.org <c>Organization</c> for logo and knowledge panel rich results. The name and URL are required and
    /// have no defaults.
    /// </summary>
    public sealed class JsonLdOrganization : JsonLdNode
    {
        /// <summary>Creates an organization.</summary>
        /// <param name="name">The organization name. Not null or empty.</param>
        /// <param name="url">The organization's site URL. Not null or empty.</param>
        /// <exception cref="ArgumentException">The name or URL is null or empty.</exception>
        public JsonLdOrganization(string name, string url)
            : base("Organization")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("An organization needs a name.", nameof(name));
            }
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("An organization needs a url.", nameof(url));
            }
            Name = name;
            Url = url;
        }

        /// <summary>A short description.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public string? Description { get; init; }

        /// <summary>The logo URL; Google requires one for the logo rich result.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public string? Logo { get; init; }

        /// <summary>The organization name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Name { get; }

        /// <summary>Profile URLs (social accounts, directories).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        public IReadOnlyList<string>? SameAs { get; init; }

        /// <summary>The organization's site URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public string Url { get; }

        /// <summary>Validates the URLs and the recommended logo.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            JsonLdRules.CheckUrl(report, "jsonld.organization.url.invalid", Url, "url", SeoSeverity.Error);
            if (string.IsNullOrWhiteSpace(Logo))
            {
                report.Add(new SeoFinding("jsonld.organization.logo.missing", SeoSeverity.Warning, "Google requires a logo for the organization logo rich result.", Name));
            }
            else
            {
                JsonLdRules.CheckUrl(report, "jsonld.organization.logo.invalid", Logo, "logo", SeoSeverity.Warning);
            }
            if (SameAs != null)
            {
                for (int i = 0; i < SameAs.Count; i++)
                {
                    JsonLdRules.CheckUrl(report, "jsonld.organization.sameAs.invalid", SameAs[i], "sameAs[" + i + "]", SeoSeverity.Warning);
                }
            }
        }

        /// <summary>Writes the organization's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["name"] = Name;
            properties["url"] = Url;
            JsonLdRules.Put(properties, "logo", Logo);
            JsonLdRules.Put(properties, "description", Description);
            JsonLdRules.PutList(properties, "sameAs", SameAs);
        }
    }

    /// <summary>
    /// A schema.org <c>WebSite</c> with the optional sitelinks search box. The name and URL are required and have no
    /// defaults.
    /// </summary>
    public sealed class JsonLdWebSite : JsonLdNode
    {
        /// <summary>Creates a web site.</summary>
        /// <param name="name">The site name. Not null or empty.</param>
        /// <param name="url">The site URL. Not null or empty.</param>
        /// <exception cref="ArgumentException">The name or URL is null or empty.</exception>
        public JsonLdWebSite(string name, string url)
            : base("WebSite")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A web site needs a name.", nameof(name));
            }
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A web site needs a url.", nameof(url));
            }
            Name = name;
            Url = url;
        }

        /// <summary>The site name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Name { get; }

        /// <summary>The sitelinks search box action.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public JsonLdSearchAction? SearchAction { get; init; }

        /// <summary>The site URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public string Url { get; }

        /// <summary>Validates the URL and the sitelinks action.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            JsonLdRules.CheckUrl(report, "jsonld.webSite.url.invalid", Url, "url", SeoSeverity.Error);
            if (SearchAction == null)
            {
                report.Add(new SeoFinding("jsonld.webSite.searchAction.missing", SeoSeverity.Warning, "Add a SearchAction to qualify for the sitelinks search box.", Name));
                return;
            }
            SeoReport actionReport = SearchAction.Validate();
            for (int i = 0; i < actionReport.Findings.Count; i++)
            {
                report.Add(actionReport.Findings[i]);
            }
        }

        /// <summary>Writes the site's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["name"] = Name;
            properties["url"] = Url;
            if (SearchAction != null)
            {
                JsonObject action = new JsonObject();
                SearchAction.WriteTo(action);
                properties["potentialAction"] = action;
            }
        }
    }

    /// <summary>
    /// A schema.org <c>BreadcrumbList</c>. At least one item is required and has no default; positions are assigned
    /// from the list order, starting at 1.
    /// </summary>
    public sealed class JsonLdBreadcrumbList : JsonLdNode
    {
        /// <summary>Creates a breadcrumb trail.</summary>
        /// <param name="items">The trail, from the root to the current page. Not null or empty.</param>
        /// <exception cref="ArgumentException">No item is supplied.</exception>
        public JsonLdBreadcrumbList(IEnumerable<JsonLdBreadcrumbItem> items)
            : base("BreadcrumbList")
        {
            if (items == null)
            {
                throw new ArgumentException("A breadcrumb list needs items.", nameof(items));
            }
            List<JsonLdBreadcrumbItem> list = new List<JsonLdBreadcrumbItem>(items);
            if (list.Count == 0)
            {
                throw new ArgumentException("A breadcrumb list needs at least one item.", nameof(items));
            }
            Items = list;
        }

        /// <summary>The trail, from the root to the current page.</summary>
        public IReadOnlyList<JsonLdBreadcrumbItem> Items { get; }

        /// <summary>Validates that every crumb but the last links to an absolute URL.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                bool isLast = i == Items.Count - 1;
                if (string.IsNullOrWhiteSpace(Items[i].Item))
                {
                    if (!isLast)
                    {
                        report.Add(new SeoFinding("jsonld.breadcrumb.item.missing", SeoSeverity.Error, "Every breadcrumb but the last needs a URL.", Items[i].Name));
                    }
                    continue;
                }
                JsonLdRules.CheckUrl(report, "jsonld.breadcrumb.item.invalid", Items[i].Item, "itemListElement[" + i + "].item", SeoSeverity.Warning);
            }
        }

        /// <summary>Writes the trail, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            JsonArray array = new JsonArray();
            for (int i = 0; i < Items.Count; i++)
            {
                JsonObject item = new JsonObject();
                Items[i].WriteTo(item, i + 1);
                array.Add(item);
            }
            properties["itemListElement"] = array;
        }
    }

    /// <summary>
    /// A schema.org <c>FAQPage</c>. At least one question is required and has no default.
    /// </summary>
    public sealed class JsonLdFaqPage : JsonLdNode
    {
        /// <summary>Creates an FAQ page.</summary>
        /// <param name="questions">The questions and answers. Not null or empty.</param>
        /// <exception cref="ArgumentException">No question is supplied.</exception>
        public JsonLdFaqPage(IEnumerable<JsonLdQuestion> questions)
            : base("FAQPage")
        {
            if (questions == null)
            {
                throw new ArgumentException("An FAQ page needs questions.", nameof(questions));
            }
            List<JsonLdQuestion> list = new List<JsonLdQuestion>(questions);
            if (list.Count == 0)
            {
                throw new ArgumentException("An FAQ page needs at least one question.", nameof(questions));
            }
            Questions = list;
        }

        /// <summary>The questions and answers.</summary>
        public IReadOnlyList<JsonLdQuestion> Questions { get; }

        /// <summary>Warns about duplicate questions.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Questions.Count; i++)
            {
                if (!seen.Add(Questions[i].Name.Trim()))
                {
                    report.Add(new SeoFinding("jsonld.faq.duplicate", SeoSeverity.Warning, "The same question appears more than once.", Questions[i].Name));
                }
            }
        }

        /// <summary>Writes the questions, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            JsonArray array = new JsonArray();
            for (int i = 0; i < Questions.Count; i++)
            {
                JsonObject question = new JsonObject();
                Questions[i].WriteTo(question);
                array.Add(question);
            }
            properties["mainEntity"] = array;
        }
    }

    /// <summary>
    /// A schema.org <c>Article</c>. Headline, author, publication date and image are required by Google and have no
    /// defaults.
    /// </summary>
    public sealed class JsonLdArticle : JsonLdNode
    {
        /// <summary>Creates an article.</summary>
        /// <param name="headline">The article headline. Not null or empty.</param>
        /// <param name="author">The author. Not null.</param>
        /// <param name="datePublished">When the article was published.</param>
        /// <param name="image">The lead image URL. Not null or empty.</param>
        /// <exception cref="ArgumentException">The headline or image is null or empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="author"/> is null.</exception>
        public JsonLdArticle(string headline, JsonLdPerson author, DateTimeOffset datePublished, string image)
            : base("Article")
        {
            if (string.IsNullOrWhiteSpace(headline))
            {
                throw new ArgumentException("An article needs a headline.", nameof(headline));
            }
            if (author == null)
            {
                throw new ArgumentNullException(nameof(author));
            }
            if (string.IsNullOrWhiteSpace(image))
            {
                throw new ArgumentException("An article needs an image.", nameof(image));
            }
            Headline = headline;
            Author = author;
            DatePublished = datePublished;
            Image = image;
        }

        /// <summary>The author.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public JsonLdPerson Author { get; }

        /// <summary>When the article was last modified.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        public DateTimeOffset? DateModified { get; init; }

        /// <summary>When the article was published.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public DateTimeOffset DatePublished { get; }

        /// <summary>The article description.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        public string? Description { get; init; }

        /// <summary>The article headline.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Headline { get; }

        /// <summary>The lead image URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public string Image { get; }

        /// <summary>The publisher; Google recommends one with a logo.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
        public JsonLdOrganization? Publisher { get; init; }

        /// <summary>The section or category.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        public string? Section { get; init; }

        /// <summary>The canonical article URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        public string? Url { get; init; }

        /// <summary>Validates the headline length, dates, URLs and the recommended publisher.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            if (Headline.Length > 110)
            {
                report.Add(new SeoFinding("jsonld.article.headline.tooLong", SeoSeverity.Warning, "Google renders roughly 110 characters of the headline.", Headline));
            }
            JsonLdRules.CheckIsoDate(report, "jsonld.article.datePublished.implausible", DatePublished, "datePublished");
            if (DateModified == null)
            {
                report.Add(new SeoFinding("jsonld.article.dateModified.missing", SeoSeverity.Info, "Add dateModified so agents can tell how fresh the article is.", Headline));
            }
            JsonLdRules.CheckUrl(report, "jsonld.article.image.invalid", Image, "image", SeoSeverity.Warning);
            JsonLdRules.CheckUrl(report, "jsonld.article.url.invalid", Url, "url", SeoSeverity.Warning);
            if (Publisher == null)
            {
                report.Add(new SeoFinding("jsonld.article.publisher.missing", SeoSeverity.Warning, "Google recommends a publisher with a logo.", Headline));
            }
            else
            {
                SeoReport publisherReport = Publisher.Validate();
                for (int i = 0; i < publisherReport.Findings.Count; i++)
                {
                    report.Add(publisherReport.Findings[i]);
                }
            }
            SeoReport authorReport = Author.Validate();
            for (int i = 0; i < authorReport.Findings.Count; i++)
            {
                report.Add(authorReport.Findings[i]);
            }
        }

        /// <summary>Writes the article's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["headline"] = Headline;
            JsonLdRules.Put(properties, "description", Description);
            properties["image"] = Image;
            properties["datePublished"] = DatePublished.ToString("yyyy-MM-ddTHH:mm:ssK", CultureInfo.InvariantCulture);
            if (DateModified != null)
            {
                properties["dateModified"] = DateModified.Value.ToString("yyyy-MM-ddTHH:mm:ssK", CultureInfo.InvariantCulture);
            }
            JsonObject author = new JsonObject();
            Author.WriteTo(author);
            properties["author"] = author;
            JsonLdRules.Put(properties, "url", Url);
            JsonLdRules.Put(properties, "articleSection", Section);
            if (Publisher != null)
            {
                JsonObject publisher = new JsonObject();
                Publisher.WriteNested(publisher);
                properties["publisher"] = publisher;
            }
        }
    }

    /// <summary>
    /// A schema.org <c>LocalBusiness</c>. The name and postal address are required and have no defaults.
    /// </summary>
    public sealed class JsonLdLocalBusiness : JsonLdNode
    {
        /// <summary>Creates a local business.</summary>
        /// <param name="name">The business name. Not null or empty.</param>
        /// <param name="address">The postal address. Not null.</param>
        /// <exception cref="ArgumentException">The name is null or empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="address"/> is null.</exception>
        public JsonLdLocalBusiness(string name, JsonLdPostalAddress address)
            : base("LocalBusiness")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A local business needs a name.", nameof(name));
            }
            if (address == null)
            {
                throw new ArgumentNullException(nameof(address));
            }
            Name = name;
            Address = address;
        }

        /// <summary>The postal address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public JsonLdPostalAddress Address { get; }

        /// <summary>The business coordinates.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        public JsonLdGeo? Geo { get; init; }

        /// <summary>The business image URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        public string? Image { get; init; }

        /// <summary>The business name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Name { get; }

        /// <summary>Opening hours in schema.org short form, for example <c>Mo-Fr 09:00-17:00</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        public IReadOnlyList<string>? OpeningHours { get; init; }

        /// <summary>A price range hint, for example <c>$$</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public string? PriceRange { get; init; }

        /// <summary>The phone number, preferably in international form.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public string? Telephone { get; init; }

        /// <summary>The business site URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        public string? Url { get; init; }

        /// <summary>Validates the address, URLs and the recommended contact and hours properties.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            SeoReport addressReport = Address.Validate();
            for (int i = 0; i < addressReport.Findings.Count; i++)
            {
                report.Add(addressReport.Findings[i]);
            }
            JsonLdRules.CheckUrl(report, "jsonld.localBusiness.url.invalid", Url, "url", SeoSeverity.Warning);
            JsonLdRules.CheckUrl(report, "jsonld.localBusiness.image.invalid", Image, "image", SeoSeverity.Warning);
            if (string.IsNullOrWhiteSpace(Telephone))
            {
                report.Add(new SeoFinding("jsonld.localBusiness.telephone.missing", SeoSeverity.Warning, "Google recommends a telephone number.", Name));
            }
            if (OpeningHours == null || OpeningHours.Count == 0)
            {
                report.Add(new SeoFinding("jsonld.localBusiness.hours.missing", SeoSeverity.Info, "Add openingHours so agents can answer 'are they open'.", Name));
            }
        }

        /// <summary>Writes the business's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["name"] = Name;
            JsonObject address = new JsonObject();
            Address.WriteTo(address);
            properties["address"] = address;
            JsonLdRules.Put(properties, "telephone", Telephone);
            JsonLdRules.Put(properties, "priceRange", PriceRange);
            JsonLdRules.Put(properties, "url", Url);
            JsonLdRules.Put(properties, "image", Image);
            JsonLdRules.PutList(properties, "openingHours", OpeningHours);
            if (Geo != null)
            {
                JsonObject geo = new JsonObject();
                Geo.WriteTo(geo);
                properties["geo"] = geo;
            }
        }
    }
}
