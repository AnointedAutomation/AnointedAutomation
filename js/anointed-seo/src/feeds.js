// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Fixed: toRow cyclomatic 21-><=10, cognitive 20-><=15; pushVariantAxes cyclomatic 11-><=10.

import { gzipSync } from "node:zlib";
import { SeoFinding, SeoReport, SeoSeverity } from "./severity.js";
import { isAbsoluteHttpUrl as isHttpUrl } from "./url.js";

/** Product condition values, matching AnointedAutomation.SEO.Feeds.ProductCondition. */
export const ProductCondition = Object.freeze({
  None: "none",
  New: "new",
  Refurbished: "refurbished",
  Used: "used",
});

/** Availability values, matching AnointedAutomation.SEO.Feeds.ProductAvailability. */
export const ProductAvailability = Object.freeze({
  None: "none",
  InStock: "in_stock",
  OutOfStock: "out_of_stock",
  Preorder: "pre_order",
  Backorder: "backorder",
  Unknown: "unknown",
});

/** Which feed target's required fields the validator checks. */
export const FeedTarget = Object.freeze({
  OpenAi: "openai",
  Merchant: "merchant",
  All: "all",
});

const CONDITIONS = new Set([ProductCondition.New, ProductCondition.Refurbished, ProductCondition.Used]);
const AVAILABILITIES = new Set([
  ProductAvailability.InStock,
  ProductAvailability.OutOfStock,
  ProductAvailability.Preorder,
  ProductAvailability.Backorder,
  ProductAvailability.Unknown,
]);

/** The TSV columns, in feed order. Matches AcpFeedBuilder.Columns. */
export const ACP_COLUMNS = Object.freeze([
  "item_id",
  "title",
  "description",
  "url",
  "image_url",
  "brand",
  "seller_name",
  "availability",
  "price",
  "target_countries",
  "store_country",
  "condition",
  "sale_price",
  "group_id",
  "listing_has_variations",
  "variant_dict",
  "offer_id",
  "gtin",
  "mpn",
  "seller_url",
  "is_eligible_search",
]);

/**
 * One neutral product variant. One instance is one variant: variants of the same product share itemGroupId and
 * differ in variantAttributes.
 */
export class FeedProduct {
  /**
   * @param {string} id Stable offer id, unique in the feed.
   * @param {string} title Product title.
   * @param {string} description Product description.
   * @param {string} link Absolute product page URL.
   * @param {string} imageLink Absolute image URL.
   */
  constructor(id, title, description, link, imageLink) {
    this.id = requireText(id, "id");
    this.title = requireText(title, "title");
    this.description = requireText(description, "description");
    this.link = requireText(link, "link");
    this.imageLink = requireText(imageLink, "imageLink");
    this.brand = undefined;
    this.sellerName = undefined;
    this.sellerUrl = undefined;
    this.offerId = undefined;
    this.targetCountries = undefined;
    this.storeCountry = undefined;
    this.isEligibleSearch = undefined;
    this.gtin = undefined;
    this.mpn = undefined;
    this.itemGroupId = undefined;
    this.condition = ProductCondition.New;
    this.availability = ProductAvailability.InStock;
    this.priceAmount = undefined;
    this.currency = undefined;
    this.salePriceAmount = undefined;
    this.variantAttributes = undefined;
  }
}

function requireText(value, name) {
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError(`A feed product needs a ${name}.`);
  }
  return value;
}

/**
 * Validates a catalog before it is rendered to either target.
 *
 * @param {Iterable<FeedProduct>} products
 * @param {string} [target] One of FeedTarget; the default checks the strict union of both targets.
 * @returns {SeoReport}
 */
export function validateFeed(products, target = FeedTarget.All) {
  const report = new SeoReport();
  if (products == null) {
    report.add(new SeoFinding("feed.catalog.missing", SeoSeverity.Error, "The product catalog is null."));
    return report;
  }
  const items = Array.from(products);
  if (items.length === 0) {
    report.add(new SeoFinding("feed.catalog.empty", SeoSeverity.Error, "The product catalog has no variants."));
    return report;
  }

  const requireOpenAiFields = target !== FeedTarget.Merchant;
  const ids = new Map();
  items.forEach((product, index) => {
    const page = product.id;

    if (ids.has(product.id)) {
      report.add(
        new SeoFinding("feed.id.duplicate", SeoSeverity.Error, `Variant id repeats the one at index ${ids.get(product.id)}.`, page),
      );
    } else {
      ids.set(product.id, index);
    }

    if (!isHttpUrl(product.link)) {
      report.add(new SeoFinding("feed.link", SeoSeverity.Error, "Product link must be an absolute http or https URL.", page));
    }
    if (!isHttpUrl(product.imageLink)) {
      report.add(new SeoFinding("feed.image_link", SeoSeverity.Error, "Image link must be an absolute http or https URL.", page));
    }

    if (requireOpenAiFields && blank(product.brand)) {
      report.add(new SeoFinding("feed.brand.missing", SeoSeverity.Error, "A brand is required; the OpenAI product feed will reject a row without one.", page));
    }
    if (requireOpenAiFields && blank(product.sellerName)) {
      report.add(new SeoFinding("feed.seller_name.missing", SeoSeverity.Error, "A seller name is required; the OpenAI product feed will reject a row without one.", page));
    }
    if (!blank(product.sellerUrl) && !isHttpUrl(product.sellerUrl)) {
      report.add(new SeoFinding("feed.seller_url", SeoSeverity.Error, "Seller URL must be an absolute http or https URL.", page));
    }

    if (requireOpenAiFields && (!Array.isArray(product.targetCountries) || product.targetCountries.length === 0)) {
      report.add(new SeoFinding("feed.target_countries.missing", SeoSeverity.Error, "At least one target country is required for the OpenAI product feed.", page));
    } else if (requireOpenAiFields && !product.targetCountries.every(isCountryCode)) {
      report.add(new SeoFinding("feed.target_countries.invalid", SeoSeverity.Error, "Target countries must be uppercase ISO 3166-1 alpha-2 codes.", page));
    }
    if (requireOpenAiFields && !isCountryCode(product.storeCountry)) {
      report.add(new SeoFinding("feed.store_country.missing", SeoSeverity.Error, "A store country (uppercase ISO 3166-1 alpha-2) is required for the OpenAI product feed.", page));
    }

    if (typeof product.priceAmount === "number") {
      if (product.priceAmount < 0) {
        report.add(new SeoFinding("feed.price.negative", SeoSeverity.Error, "Price cannot be negative.", page));
      }
      if (!product.currency) {
        report.add(new SeoFinding("feed.currency.missing", SeoSeverity.Error, "A price needs an ISO 4217 currency.", page));
      }
    } else {
      report.add(new SeoFinding("feed.price.missing", SeoSeverity.Error, "A price is required; agents cannot compare the offer without one.", page));
    }

    if (typeof product.salePriceAmount === "number") {
      if (typeof product.priceAmount !== "number") {
        report.add(new SeoFinding("feed.sale_price.without_price", SeoSeverity.Error, "A sale price needs a regular price.", page));
      } else if (product.salePriceAmount >= product.priceAmount) {
        report.add(new SeoFinding("feed.sale_price.not_lower", SeoSeverity.Warning, "Sale price is not below the regular price.", page));
      }
    }

    if (product.currency && !/^[A-Z]{3}$/.test(product.currency)) {
      report.add(new SeoFinding("feed.currency.invalid", SeoSeverity.Error, "Currency must be three uppercase ISO 4217 letters.", page));
    }
    if (product.gtin && !/^\d{8}$|^\d{12}$|^\d{13}$|^\d{14}$/.test(product.gtin)) {
      report.add(new SeoFinding("feed.gtin.invalid", SeoSeverity.Error, "GTIN must be 8, 12, 13 or 14 digits.", page));
    }
    if (!AVAILABILITIES.has(product.availability)) {
      report.add(new SeoFinding("feed.availability.missing", SeoSeverity.Error, "Availability is required for both the ACP and Google Merchant feeds.", page));
    }
    if (!CONDITIONS.has(product.condition)) {
      report.add(new SeoFinding("feed.condition.missing", SeoSeverity.Info, "Condition is not set; the feed says new by default.", page));
    }
    if (product.description.length < 50) {
      report.add(new SeoFinding("feed.description.short", SeoSeverity.Info, "Description is under 50 characters; agents have little to read.", page));
    }
    const hasVariants = product.variantAttributes && Object.keys(product.variantAttributes).length > 0;
    const hasGroup = !blank(product.itemGroupId);
    if (hasVariants && !hasGroup) {
      report.add(new SeoFinding("feed.group_id.missing", SeoSeverity.Error, "Variant attributes need a group id so agents can keep the variants together.", page));
    } else if (hasGroup && !hasVariants) {
      report.add(new SeoFinding("feed.variant_dict.missing", SeoSeverity.Info, "A group id without variant attributes is a group of one; add the selected options.", page));
    }
    if (hasGroup && product.itemGroupId === product.id) {
      report.add(new SeoFinding("feed.item_group.same_as_id", SeoSeverity.Error, "The group id must differ from the variant id.", page));
    }
  });

  return report;
}

/** True when the catalog validates with no errors. */
export function isPublishable(products, target = FeedTarget.All) {
  return validateFeed(products, target).passed;
}

function optionalText(value) {
  return blank(value) ? undefined : value;
}

function optionalCountries(value) {
  if (!Array.isArray(value) || value.length === 0) {
    return undefined;
  }
  return value;
}

function optionalBoolean(value) {
  return typeof value === "boolean" ? value : undefined;
}

function hasVariantAttributes(product) {
  return !blank(product.itemGroupId) && !!product.variantAttributes && Object.keys(product.variantAttributes).length > 0;
}

function removeUndefined(row) {
  for (const key of Object.keys(row)) {
    if (row[key] === undefined) {
      delete row[key];
    }
  }
  return row;
}

/**
 * Maps one variant to its feed row, without empty columns. The variant axes stay an object here; TSV serializes them.
 *
 * @param {FeedProduct} product
 * @returns {Record<string, unknown>}
 */
export function toRow(product) {
  if (!product) {
    throw new TypeError("toRow() takes a FeedProduct.");
  }
  const hasVariants = hasVariantAttributes(product);
  return removeUndefined({
    item_id: product.id,
    title: product.title,
    description: product.description,
    url: product.link,
    image_url: product.imageLink,
    brand: optionalText(product.brand),
    seller_name: optionalText(product.sellerName),
    availability: optionalText(product.availability),
    price: priceText(product.priceAmount, product.currency),
    target_countries: optionalCountries(product.targetCountries),
    store_country: optionalText(product.storeCountry),
    condition: optionalText(product.condition),
    sale_price: priceText(product.salePriceAmount, product.currency),
    group_id: optionalText(product.itemGroupId),
    listing_has_variations: hasVariants ? true : undefined,
    variant_dict: hasVariants ? product.variantAttributes : undefined,
    offer_id: optionalText(product.offerId),
    gtin: optionalText(product.gtin),
    mpn: optionalText(product.mpn),
    seller_url: optionalText(product.sellerUrl),
    is_eligible_search: optionalBoolean(product.isEligibleSearch),
  });
}

/**
 * Renders the flat OpenAI ChatGPT product-upload feed: one JSON object per variant, newline separated, ending with a
 * newline. This is not the nested ACP Product feed resource.
 */
export function toAcpJsonLines(products) {
  const items = assertPublishable(products, FeedTarget.OpenAi);
  return items.map((product) => JSON.stringify(toRow(product))).join("\n") + "\n";
}

/** Renders the same flat OpenAI feed as TSV with a header row. */
export function toAcpTsv(products) {
  const items = assertPublishable(products, FeedTarget.OpenAi);
  const lines = [ACP_COLUMNS.join("\t")];
  for (const product of items) {
    const row = toRow(product);
    lines.push(ACP_COLUMNS.map((column) => tsvCell(row[column])).join("\t"));
  }
  return lines.join("\n") + "\n";
}

/** Renders JSONL and gzips it. */
export function toGzippedJsonLines(products) {
  return gzipSync(Buffer.from(toAcpJsonLines(products), "utf8"));
}

/** Renders TSV and gzips it. */
export function toGzippedTsv(products) {
  return gzipSync(Buffer.from(toAcpTsv(products), "utf8"));
}

/** Renders the catalog as a Google Merchant Center RSS 2.0 document. */
export function toMerchantXml(products, options = {}) {
  const items = assertPublishable(products, FeedTarget.Merchant);
  const link = options.link;
  if (typeof link !== "string" || link.trim() === "") {
    throw new TypeError("A Merchant feed needs a channel link.");
  }
  const title = options.title || "Product feed";
  const description = options.description || "Product feed generated by AnointedAutomation.SEO.";

  const lines = [
    '<?xml version="1.0" encoding="UTF-8"?>',
    '<rss version="2.0" xmlns:g="http://base.google.com/ns/1.0">',
    "  <channel>",
    element("title", title, 4),
    element("link", link, 4),
    element("description", description, 4),
  ];

  for (const product of items) {
    lines.push("    <item>");
    lines.push(element("g:id", product.id, 6));
    lines.push(element("title", product.title, 6));
    lines.push(element("description", product.description, 6));
    lines.push(element("link", product.link, 6));
    lines.push(element("g:image_link", product.imageLink, 6));
    pushOptional(lines, "g:brand", product.brand);
    pushOptional(lines, "g:gtin", product.gtin);
    pushOptional(lines, "g:mpn", product.mpn);
    pushOptional(lines, "g:condition", blank(product.condition) ? undefined : product.condition);
    pushOptional(lines, "g:availability", merchantAvailability(product.availability));
    pushOptional(lines, "g:price", priceText(product.priceAmount, product.currency));
    pushOptional(lines, "g:sale_price", priceText(product.salePriceAmount, product.currency));
    pushOptional(lines, "g:item_group_id", product.itemGroupId);
    pushVariantAxes(lines, product.variantAttributes);
    lines.push("    </item>");
  }

  lines.push("  </channel>");
  lines.push("</rss>");
  return lines.join("\n") + "\n";
}

/** Renders the Merchant feed and gzips it. */
export function toGzippedMerchantXml(products, options = {}) {
  return gzipSync(Buffer.from(toMerchantXml(products, options), "utf8"));
}

function variantAxisElement(name) {
  if (name === "color" || name === "colour") {
    return "g:color";
  }
  if (name === "size") {
    return "g:size";
  }
  if (name === "gender") {
    return "g:gender";
  }
  if (name === "age_group" || name === "agegroup") {
    return "g:age_group";
  }
  return null;
}

function pushVariantAxis(lines, rawName, value) {
  const name = String(rawName).trim().toLowerCase();
  if (!value) {
    return;
  }
  const elementName = variantAxisElement(name);
  if (elementName) {
    pushOptional(lines, elementName, value);
    return;
  }
  if (rawName.trim()) {
    pushOptional(lines, "g:custom_label_0", `${rawName}: ${value}`);
  }
}

function pushVariantAxes(lines, attributes) {
  if (!attributes) {
    return;
  }
  for (const [rawName, value] of Object.entries(attributes)) {
    pushVariantAxis(lines, rawName, value);
  }
}

function pushOptional(lines, name, value) {
  if (blank(value)) {
    return;
  }
  lines.push(element(name, String(value), 6));
}

function element(name, value, indent) {
  return `${" ".repeat(indent)}<${name}>${escapeXml(value)}</${name}>`;
}

function escapeXml(value) {
  return String(value)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&apos;");
}

function merchantAvailability(availability) {
  if (availability === ProductAvailability.Preorder) {
    return "preorder";
  }
  if (availability === ProductAvailability.Unknown) {
    return undefined;
  }
  return blank(availability) ? undefined : availability;
}

function isCountryCode(value) {
  return typeof value === "string" && /^[A-Z]{2}$/.test(value);
}

function priceText(amount, currency) {
  if (typeof amount !== "number") {
    return undefined;
  }
  const value = amount.toFixed(2);
  return blank(currency) ? value : `${value} ${currency}`;
}

function tsvCell(value) {
  if (value === undefined || value === null) {
    return "";
  }
  const text = typeof value === "object" ? JSON.stringify(value) : String(value);
  return text.replace(/[\t\r\n]/g, " ").trim();
}

function blank(value) {
  return value === undefined || value === null || (typeof value === "string" && value.trim() === "");
}

function assertPublishable(products, target) {
  if (products == null) {
    throw new TypeError("A catalog is required.");
  }
  const items = Array.from(products);
  const report = validateFeed(items, target);
  if (!report.passed) {
    throw new Error(`The catalog has ${report.errorCount} validation error(s): ${report.findings[0]}`);
  }
  return items;
}
