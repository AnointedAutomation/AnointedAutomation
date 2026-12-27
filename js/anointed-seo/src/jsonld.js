// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Fixed: validateCore cyclomatic 13-><=10.

import { SeoFinding, SeoReport, SeoSeverity } from "./severity.js";

const ABSOLUTE_HTTP = /^https?:\/\/\S+$/i;

/** True for an absolute http(s) URL. */
function isAbsoluteHttpUrl(value) {
  return typeof value === "string" && ABSOLUTE_HTTP.test(value);
}

function checkUrl(report, code, value, property, severity) {
  if (typeof value !== "string" || value.trim() === "" || isAbsoluteHttpUrl(value)) return;
  report.add(new SeoFinding(code, severity, `${property} should be an absolute http(s) URL.`, value));
}

function checkImageList(report, code, values, property) {
  if (!Array.isArray(values)) return;
  values.forEach((value, index) => checkUrl(report, code, value, `${property}[${index}]`, SeoSeverity.Warning));
}

function put(target, name, value) {
  if (typeof value === "string" && value.trim() !== "") target[name] = value;
}

function putList(target, name, values) {
  if (Array.isArray(values) && values.length > 0) target[name] = values.slice();
}

/**
 * Base class for a schema.org JSON-LD node: writes @context and @type, renders raw JSON or a script tag, and
 * validates against the Google rich result requirements for its type.
 */
export class JsonLdNode {
  /** @param {string} type The schema.org type name, for example "Product". */
  constructor(type) {
    if (typeof type !== "string" || type.trim() === "") {
      throw new TypeError("A JSON-LD node needs a schema.org type.");
    }
    this.type = type;
  }

  /** The node's members, without @context and @type. Subclasses implement this. */
  writeProperties() {
    return {};
  }

  /** Renders the node as raw JSON, including @context and @type. */
  toJson() {
    return JSON.stringify({ "@context": "https://schema.org", "@type": this.type, ...this.writeProperties() });
  }

  /** Renders the node inside a script tag. "<" is escaped so a value can never close the tag early. */
  toScriptTag() {
    const json = this.toJson().replace(/</g, "\\u003c");
    return `<script type="application/ld+json">\n${json}\n</script>`;
  }

  /** Validates the node against the Google rich result requirements for its type. */
  validate() {
    const report = new SeoReport();
    this.validateCore(report);
    return report;
  }

  /** Adds the type's findings to a report. Subclasses override this. */
  validateCore() {}
}

/** The schema.org availability values Google accepts on an offer. */
export const JsonLdAvailability = Object.freeze({
  InStock: "https://schema.org/InStock",
  OutOfStock: "https://schema.org/OutOfStock",
  PreOrder: "https://schema.org/PreOrder",
  BackOrder: "https://schema.org/BackOrder",
  SoldOut: "https://schema.org/SoldOut",
  OnlineOnly: "https://schema.org/OnlineOnly",
  InStoreOnly: "https://schema.org/InStoreOnly",
  LimitedAvailability: "https://schema.org/LimitedAvailability",
});

/** The schema.org itemCondition values Google accepts on an offer. */
export const JsonLdItemCondition = Object.freeze({
  NewCondition: "https://schema.org/NewCondition",
  UsedCondition: "https://schema.org/UsedCondition",
  RefurbishedCondition: "https://schema.org/RefurbishedCondition",
  DamagedCondition: "https://schema.org/DamagedCondition",
});

/** A schema.org Offer. Price and currency are required. */
export class JsonLdOffer {
  /**
   * @param {string} price Decimal price string, for example "9.99".
   * @param {string} priceCurrency Three-letter ISO 4217 currency.
   * @param {object} [options] availability, url, priceValidUntil, itemCondition, sellerName.
   */
  constructor(price, priceCurrency, options = {}) {
    if (typeof price !== "string" || price.trim() === "") {
      throw new TypeError("An offer needs a price.");
    }
    if (typeof priceCurrency !== "string" || priceCurrency.trim() === "") {
      throw new TypeError("An offer needs a price currency.");
    }
    this.price = price;
    this.priceCurrency = priceCurrency;
    this.availability = options.availability;
    this.url = options.url;
    this.priceValidUntil = options.priceValidUntil;
    this.itemCondition = options.itemCondition;
    this.sellerName = options.sellerName;
  }

  writeTo(target) {
    target["@type"] = "Offer";
    target.price = this.price;
    target.priceCurrency = this.priceCurrency;
    put(target, "availability", this.availability);
    put(target, "url", this.url);
    if (this.priceValidUntil instanceof Date) {
      const date = this.priceValidUntil.toISOString().slice(0, 10);
      target.priceValidUntil = date;
    }
    put(target, "itemCondition", this.itemCondition);
    if (typeof this.sellerName === "string" && this.sellerName.trim() !== "") {
      target.seller = { "@type": "Organization", name: this.sellerName };
    }
  }

  validate() {
    const report = new SeoReport();
    const amount = Number(this.price);
    if (this.price.trim() === "" || !Number.isFinite(amount) || amount < 0) {
      report.add(new SeoFinding("jsonld.offer.price.invalid", SeoSeverity.Error, "The price must be a non-negative decimal written with a dot.", this.price));
    }
    if (!/^[A-Z]{3}$/.test(this.priceCurrency)) {
      report.add(new SeoFinding("jsonld.offer.currency.invalid", SeoSeverity.Warning, "The price currency should be a three-letter uppercase ISO 4217 code, for example USD.", this.priceCurrency));
    }
    checkUrl(report, "jsonld.offer.url.invalid", this.url, "url", SeoSeverity.Warning);
    checkUrl(report, "jsonld.offer.availability.invalid", this.availability, "availability", SeoSeverity.Warning);
    checkUrl(report, "jsonld.offer.condition.invalid", this.itemCondition, "itemCondition", SeoSeverity.Warning);
    return report;
  }
}

/** A schema.org AggregateRating. Rating value, count and the rating scale are required and have no defaults. */
export class JsonLdAggregateRating {
  /**
   * @param {number} ratingValue The average rating.
   * @param {number} ratingCount How many ratings it covers (at least 1).
   * @param {{bestRating: number, worstRating: number}} options The scale. Both values are required; there are no defaults.
   */
  constructor(ratingValue, ratingCount, options) {
    if (!Number.isInteger(ratingCount) || ratingCount < 1) {
      throw new RangeError("An aggregate rating needs at least one rating.");
    }
    if (!options || typeof options !== "object" || typeof options.bestRating !== "number" || typeof options.worstRating !== "number") {
      throw new TypeError("An aggregate rating needs bestRating and worstRating; there are no defaults.");
    }
    const bestRating = options.bestRating;
    const worstRating = options.worstRating;
    if (bestRating <= worstRating) {
      throw new RangeError("bestRating must be greater than worstRating.");
    }
    this.ratingValue = ratingValue;
    this.ratingCount = ratingCount;
    this.bestRating = bestRating;
    this.worstRating = worstRating;
  }

  writeTo(target) {
    target["@type"] = "AggregateRating";
    target.ratingValue = this.ratingValue;
    target.ratingCount = this.ratingCount;
    target.bestRating = this.bestRating;
    target.worstRating = this.worstRating;
  }

  validate() {
    const report = new SeoReport();
    if (this.ratingValue < this.worstRating || this.ratingValue > this.bestRating) {
      report.add(new SeoFinding("jsonld.rating.value.outOfRange", SeoSeverity.Error, "The rating value must sit between worstRating and bestRating.", String(this.ratingValue)));
    }
    return report;
  }
}

/** A schema.org SearchAction for the sitelinks search box. */
export class JsonLdSearchAction {
  /** @param {string} target Search URL template containing {search_term_string}. */
  constructor(target) {
    if (typeof target !== "string" || target.trim() === "") {
      throw new TypeError("A search action needs a target URL template.");
    }
    this.target = target;
  }

  writeTo(target) {
    target["@type"] = "SearchAction";
    target.target = { "@type": "EntryPoint", urlTemplate: this.target };
    target["query-input"] = "required name=search_term_string";
  }

  validate() {
    const report = new SeoReport();
    if (!this.target.includes("{search_term_string}")) {
      report.add(new SeoFinding("jsonld.searchAction.template.invalid", SeoSeverity.Error, "The search target must contain the {search_term_string} placeholder.", this.target));
    }
    if (!isAbsoluteHttpUrl(this.target.replace("{search_term_string}", "test"))) {
      report.add(new SeoFinding("jsonld.searchAction.target.invalid", SeoSeverity.Warning, "The search target should be an absolute http(s) URL.", this.target));
    }
    return report;
  }
}

/** A schema.org PostalAddress. Street, locality, postal code and country are required. */
export class JsonLdPostalAddress {
  constructor(streetAddress, addressLocality, postalCode, addressCountry, options = {}) {
    const parts = { streetAddress, addressLocality, postalCode, addressCountry };
    for (const [key, value] of Object.entries(parts)) {
      if (typeof value !== "string" || value.trim() === "") {
        throw new TypeError(`An address needs ${key}.`);
      }
    }
    Object.assign(this, parts);
    this.addressRegion = options.addressRegion;
  }

  writeTo(target) {
    target["@type"] = "PostalAddress";
    target.streetAddress = this.streetAddress;
    target.addressLocality = this.addressLocality;
    put(target, "addressRegion", this.addressRegion);
    target.postalCode = this.postalCode;
    target.addressCountry = this.addressCountry;
  }

  validate() {
    const report = new SeoReport();
    if (this.addressCountry.length > 3) {
      report.add(new SeoFinding("jsonld.address.country.loose", SeoSeverity.Warning, "Prefer the two-letter ISO 3166-1 country code.", this.addressCountry));
    }
    return report;
  }
}

/** A schema.org GeoCoordinates pair. */
export class JsonLdGeo {
  constructor(latitude, longitude) {
    if (latitude < -90 || latitude > 90) throw new RangeError("Latitude must be between -90 and 90.");
    if (longitude < -180 || longitude > 180) throw new RangeError("Longitude must be between -180 and 180.");
    this.latitude = latitude;
    this.longitude = longitude;
  }

  writeTo(target) {
    target["@type"] = "GeoCoordinates";
    target.latitude = this.latitude;
    target.longitude = this.longitude;
  }
}

/** A schema.org Person, used for article authors. */
export class JsonLdPerson {
  constructor(name, options = {}) {
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A person needs a name.");
    }
    this.name = name;
    this.url = options.url;
  }

  writeTo(target) {
    target["@type"] = "Person";
    target.name = this.name;
    put(target, "url", this.url);
  }

  validate() {
    const report = new SeoReport();
    checkUrl(report, "jsonld.person.url.invalid", this.url, "url", SeoSeverity.Warning);
    return report;
  }
}

/** One ListItem of a BreadcrumbList. */
export class JsonLdBreadcrumbItem {
  constructor(name, item) {
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A breadcrumb item needs a name.");
    }
    this.name = name;
    this.item = item;
  }

  writeTo(target, position) {
    target["@type"] = "ListItem";
    target.position = position;
    target.name = this.name;
    put(target, "item", this.item);
  }
}

/** One question and answer in an FAQPage. */
export class JsonLdQuestion {
  constructor(name, answerText) {
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A question needs text.");
    }
    if (typeof answerText !== "string" || answerText.trim() === "") {
      throw new TypeError("A question needs an answer.");
    }
    this.name = name;
    this.answerText = answerText;
  }

  writeTo(target) {
    target["@type"] = "Question";
    target.name = this.name;
    target.acceptedAnswer = { "@type": "Answer", text: this.answerText };
  }
}

/** A schema.org Product. Name and at least one offer are required. */
export class JsonLdProduct extends JsonLdNode {
  constructor(name, offers, options = {}) {
    super("Product");
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A product needs a name.");
    }
    if (!Array.isArray(offers) || offers.length === 0) {
      throw new TypeError("A product needs at least one offer.");
    }
    if (!offers.every((offer) => offer instanceof JsonLdOffer)) {
      throw new TypeError("Product offers must be JsonLdOffer instances.");
    }
    this.name = name;
    this.offers = offers.slice();
    this.description = options.description;
    this.images = options.images;
    this.brand = options.brand;
    this.sku = options.sku;
    this.gtin = options.gtin;
    this.gtinType = options.gtinType;
    this.url = options.url;
    this.aggregateRating = options.aggregateRating;
  }

  writeProperties() {
    const properties = {};
    properties.name = this.name;
    put(properties, "description", this.description);
    putList(properties, "image", this.images);
    if (typeof this.brand === "string" && this.brand.trim() !== "") {
      properties.brand = { "@type": "Brand", name: this.brand };
    }
    put(properties, "sku", this.sku);
    if (typeof this.gtin === "string" && this.gtin.trim() !== "") {
      properties[this.gtinType || "gtin13"] = this.gtin;
    }
    put(properties, "url", this.url);
    properties.offers = this.offers.map((offer) => {
      const node = {};
      offer.writeTo(node);
      return node;
    });
    if (this.aggregateRating) {
      const node = {};
      this.aggregateRating.writeTo(node);
      properties.aggregateRating = node;
    }
    return properties;
  }

  validateCoreImages(report) {
    if (!Array.isArray(this.images) || this.images.length === 0) {
      report.add(new SeoFinding("jsonld.product.image.missing", SeoSeverity.Warning, "Google asks for at least one product image.", this.name));
      return;
    }
    checkImageList(report, "jsonld.product.image.invalid", this.images, "image");
  }

  validateCoreDescription(report) {
    if (typeof this.description !== "string" || this.description.trim() === "") {
      report.add(new SeoFinding("jsonld.product.description.missing", SeoSeverity.Warning, "Google recommends a product description.", this.name));
    }
  }

  validateCoreBrand(report) {
    if (typeof this.brand !== "string" || this.brand.trim() === "") {
      report.add(new SeoFinding("jsonld.product.brand.missing", SeoSeverity.Warning, "Google recommends a brand.", this.name));
    }
  }

  validateCoreIdentifier(report) {
    const hasSku = typeof this.sku === "string" && this.sku.trim() !== "";
    const hasGtin = typeof this.gtin === "string" && this.gtin.trim() !== "";
    if (!hasSku && !hasGtin) {
      report.add(new SeoFinding("jsonld.product.identifier.missing", SeoSeverity.Info, "Add a sku or a GTIN to help matching.", this.name));
    }
  }

  validateCoreOffers(report) {
    for (const offer of this.offers) {
      report.addRange(offer.validate());
    }
  }

  validateCoreRating(report) {
    if (this.aggregateRating) {
      report.addRange(this.aggregateRating.validate());
    }
  }

  validateCore(report) {
    this.validateCoreImages(report);
    this.validateCoreDescription(report);
    this.validateCoreBrand(report);
    this.validateCoreIdentifier(report);
    checkUrl(report, "jsonld.product.url.invalid", this.url, "url", SeoSeverity.Warning);
    this.validateCoreOffers(report);
    this.validateCoreRating(report);
  }
}

/** A schema.org Organization. Name and URL are required. */
export class JsonLdOrganization extends JsonLdNode {
  constructor(name, url, options = {}) {
    super("Organization");
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("An organization needs a name.");
    }
    if (typeof url !== "string" || url.trim() === "") {
      throw new TypeError("An organization needs a url.");
    }
    this.name = name;
    this.url = url;
    this.logo = options.logo;
    this.description = options.description;
    this.sameAs = options.sameAs;
  }

  writeProperties() {
    const properties = { name: this.name, url: this.url };
    put(properties, "logo", this.logo);
    put(properties, "description", this.description);
    putList(properties, "sameAs", this.sameAs);
    return properties;
  }

  validateCore(report) {
    checkUrl(report, "jsonld.organization.url.invalid", this.url, "url", SeoSeverity.Error);
    if (typeof this.logo !== "string" || this.logo.trim() === "") {
      report.add(new SeoFinding("jsonld.organization.logo.missing", SeoSeverity.Warning, "Google requires a logo for the organization logo rich result.", this.name));
    } else {
      checkUrl(report, "jsonld.organization.logo.invalid", this.logo, "logo", SeoSeverity.Warning);
    }
    if (Array.isArray(this.sameAs)) {
      this.sameAs.forEach((value, index) => checkUrl(report, "jsonld.organization.sameAs.invalid", value, `sameAs[${index}]`, SeoSeverity.Warning));
    }
  }
}

/** A schema.org WebSite with the optional sitelinks search box. Name and URL are required. */
export class JsonLdWebSite extends JsonLdNode {
  constructor(name, url, options = {}) {
    super("WebSite");
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A web site needs a name.");
    }
    if (typeof url !== "string" || url.trim() === "") {
      throw new TypeError("A web site needs a url.");
    }
    this.name = name;
    this.url = url;
    this.searchAction = options.searchAction;
  }

  writeProperties() {
    const properties = { name: this.name, url: this.url };
    if (this.searchAction) {
      const action = {};
      this.searchAction.writeTo(action);
      properties.potentialAction = action;
    }
    return properties;
  }

  validateCore(report) {
    checkUrl(report, "jsonld.webSite.url.invalid", this.url, "url", SeoSeverity.Error);
    if (!this.searchAction) {
      report.add(new SeoFinding("jsonld.webSite.searchAction.missing", SeoSeverity.Warning, "Add a SearchAction to qualify for the sitelinks search box.", this.name));
      return;
    }
    report.addRange(this.searchAction.validate());
  }
}

/** A schema.org BreadcrumbList. At least one item is required; positions start at 1. */
export class JsonLdBreadcrumbList extends JsonLdNode {
  constructor(items) {
    super("BreadcrumbList");
    if (!Array.isArray(items) || items.length === 0) {
      throw new TypeError("A breadcrumb list needs at least one item.");
    }
    if (!items.every((item) => item instanceof JsonLdBreadcrumbItem)) {
      throw new TypeError("Breadcrumb items must be JsonLdBreadcrumbItem instances.");
    }
    this.items = items.slice();
  }

  writeProperties() {
    return {
      itemListElement: this.items.map((item, index) => {
        const node = {};
        item.writeTo(node, index + 1);
        return node;
      }),
    };
  }

  validateCore(report) {
    this.items.forEach((item, index) => {
      const isLast = index === this.items.length - 1;
      if (typeof item.item !== "string" || item.item.trim() === "") {
        if (!isLast) {
          report.add(new SeoFinding("jsonld.breadcrumb.item.missing", SeoSeverity.Error, "Every breadcrumb but the last needs a URL.", item.name));
        }
        return;
      }
      checkUrl(report, "jsonld.breadcrumb.item.invalid", item.item, `itemListElement[${index}].item`, SeoSeverity.Warning);
    });
  }
}

/** A schema.org FAQPage. At least one question is required. */
export class JsonLdFaqPage extends JsonLdNode {
  constructor(questions) {
    super("FAQPage");
    if (!Array.isArray(questions) || questions.length === 0) {
      throw new TypeError("An FAQ page needs at least one question.");
    }
    if (!questions.every((question) => question instanceof JsonLdQuestion)) {
      throw new TypeError("FAQ questions must be JsonLdQuestion instances.");
    }
    this.questions = questions.slice();
  }

  writeProperties() {
    return {
      mainEntity: this.questions.map((question) => {
        const node = {};
        question.writeTo(node);
        return node;
      }),
    };
  }

  validateCore(report) {
    const seen = new Set();
    for (const question of this.questions) {
      const key = question.name.trim().toLowerCase();
      if (seen.has(key)) {
        report.add(new SeoFinding("jsonld.faq.duplicate", SeoSeverity.Warning, "The same question appears more than once.", question.name));
      }
      seen.add(key);
    }
  }
}

/** A schema.org Article. Headline, author, publication date and image are required. */
export class JsonLdArticle extends JsonLdNode {
  constructor(headline, author, datePublished, image, options = {}) {
    super("Article");
    if (typeof headline !== "string" || headline.trim() === "") {
      throw new TypeError("An article needs a headline.");
    }
    if (!(author instanceof JsonLdPerson)) {
      throw new TypeError("An article needs a JsonLdPerson author.");
    }
    if (!(datePublished instanceof Date) || Number.isNaN(datePublished.getTime())) {
      throw new TypeError("An article needs a publication date.");
    }
    if (typeof image !== "string" || image.trim() === "") {
      throw new TypeError("An article needs an image.");
    }
    this.headline = headline;
    this.author = author;
    this.datePublished = datePublished;
    this.image = image;
    this.dateModified = options.dateModified;
    this.description = options.description;
    this.url = options.url;
    this.section = options.section;
    this.publisher = options.publisher;
  }

  writeProperties() {
    const properties = {
      headline: this.headline,
      image: this.image,
      datePublished: this.datePublished.toISOString(),
    };
    put(properties, "description", this.description);
    if (this.dateModified instanceof Date) {
      properties.dateModified = this.dateModified.toISOString();
    }
    const author = {};
    this.author.writeTo(author);
    properties.author = author;
    put(properties, "url", this.url);
    if (typeof this.section === "string" && this.section.trim() !== "") {
      properties.articleSection = this.section;
    }
    if (this.publisher) {
      properties.publisher = { ...this.publisher.writeProperties() };
      properties.publisher["@type"] = this.publisher.type;
    }
    return properties;
  }

  validateCore(report) {
    if (this.headline.length > 110) {
      report.add(new SeoFinding("jsonld.article.headline.tooLong", SeoSeverity.Warning, "Google renders roughly 110 characters of the headline.", this.headline));
    }
    if (!(this.dateModified instanceof Date)) {
      report.add(new SeoFinding("jsonld.article.dateModified.missing", SeoSeverity.Info, "Add dateModified so agents can tell how fresh the article is.", this.headline));
    }
    checkUrl(report, "jsonld.article.image.invalid", this.image, "image", SeoSeverity.Warning);
    checkUrl(report, "jsonld.article.url.invalid", this.url, "url", SeoSeverity.Warning);
    if (!this.publisher) {
      report.add(new SeoFinding("jsonld.article.publisher.missing", SeoSeverity.Warning, "Google recommends a publisher with a logo.", this.headline));
    } else {
      report.addRange(this.publisher.validate());
    }
    report.addRange(this.author.validate());
  }
}

/** A schema.org LocalBusiness. Name and postal address are required. */
export class JsonLdLocalBusiness extends JsonLdNode {
  constructor(name, address, options = {}) {
    super("LocalBusiness");
    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A local business needs a name.");
    }
    if (!(address instanceof JsonLdPostalAddress)) {
      throw new TypeError("A local business needs a JsonLdPostalAddress.");
    }
    this.name = name;
    this.address = address;
    this.telephone = options.telephone;
    this.priceRange = options.priceRange;
    this.url = options.url;
    this.image = options.image;
    this.openingHours = options.openingHours;
    this.geo = options.geo;
  }

  writeProperties() {
    const properties = { name: this.name };
    const address = {};
    this.address.writeTo(address);
    properties.address = address;
    put(properties, "telephone", this.telephone);
    put(properties, "priceRange", this.priceRange);
    put(properties, "url", this.url);
    put(properties, "image", this.image);
    putList(properties, "openingHours", this.openingHours);
    if (this.geo) {
      const geo = {};
      this.geo.writeTo(geo);
      properties.geo = geo;
    }
    return properties;
  }

  validateCore(report) {
    report.addRange(this.address.validate());
    checkUrl(report, "jsonld.localBusiness.url.invalid", this.url, "url", SeoSeverity.Warning);
    checkUrl(report, "jsonld.localBusiness.image.invalid", this.image, "image", SeoSeverity.Warning);
    if (typeof this.telephone !== "string" || this.telephone.trim() === "") {
      report.add(new SeoFinding("jsonld.localBusiness.telephone.missing", SeoSeverity.Warning, "Google recommends a telephone number.", this.name));
    }
    if (!Array.isArray(this.openingHours) || this.openingHours.length === 0) {
      report.add(new SeoFinding("jsonld.localBusiness.hours.missing", SeoSeverity.Info, "Add openingHours so agents can answer 'are they open'.", this.name));
    }
  }
}
