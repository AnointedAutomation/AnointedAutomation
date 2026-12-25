// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { gunzipSync } from "node:zlib";
import {
  ACP_COLUMNS,
  FeedProduct,
  FeedTarget,
  ProductAvailability,
  ProductCondition,
  toAcpJsonLines,
  toAcpTsv,
  toGzippedJsonLines,
  toGzippedMerchantXml,
  toGzippedTsv,
  toMerchantXml,
  validateFeed,
} from "../src/feeds.js";

function catalog() {
  const first = new FeedProduct(
    "sku-1",
    "Desk lamp",
    "A warm dimmable desk lamp with a brass arm, sold in two colours for the shop catalog.",
    "https://shop.example/lamp?color=red",
    "https://shop.example/lamp-red.png",
  );
  first.brand = "Anointed Home";
  first.sellerName = "Anointed Home";
  first.targetCountries = ["US"];
  first.storeCountry = "US";
  first.gtin = "0123456789012";
  first.mpn = "LAMP-RED";
  first.itemGroupId = "group-1";
  first.condition = ProductCondition.New;
  first.availability = ProductAvailability.InStock;
  first.priceAmount = 29.99;
  first.currency = "USD";
  first.salePriceAmount = 24.99;
  first.variantAttributes = { color: "Red", size: "Small" };

  const second = new FeedProduct(
    "sku-2",
    "Desk lamp",
    "A warm dimmable desk lamp with a brass arm, sold in two colours for the shop catalog.",
    "https://shop.example/lamp?color=blue",
    "https://shop.example/lamp-blue.png",
  );
  second.brand = "Anointed Home";
  second.sellerName = "Anointed Home";
  second.targetCountries = ["US"];
  second.storeCountry = "US";
  second.gtin = "0123456789029";
  second.mpn = "LAMP-BLUE";
  second.itemGroupId = "group-1";
  second.availability = ProductAvailability.Preorder;
  second.priceAmount = 29.99;
  second.currency = "USD";
  second.variantAttributes = { color: "Blue", size: "Small" };

  return [first, second];
}

test("ACP JSONL has one object per variant with nested axes", () => {
  const lines = toAcpJsonLines(catalog()).trimEnd().split("\n");
  assert.equal(lines.length, 2);

  const first = JSON.parse(lines[0]);
  assert.equal(first.item_id, "sku-1");
  assert.equal(first.url, "https://shop.example/lamp?color=red");
  assert.equal(first.image_url, "https://shop.example/lamp-red.png");
  assert.equal(first.seller_name, "Anointed Home");
  assert.deepEqual(first.target_countries, ["US"]);
  assert.equal(first.store_country, "US");
  assert.equal(first.price, "29.99 USD");
  assert.equal(first.availability, "in_stock");
  assert.equal(first.variant_dict.color, "Red");
  assert.equal(first.group_id, "group-1");
  assert.equal(first.listing_has_variations, true);
  assert.equal(first.id, undefined);

  const second = JSON.parse(lines[1]);
  assert.equal(second.item_id, "sku-2");
  assert.equal(second.variant_dict.color, "Blue");
  assert.equal(second.availability, "pre_order");
});

test("ACP TSV has the documented header and escapes cells", () => {
  const products = catalog();
  products[0] = new FeedProduct(
    "sku-1",
    "Lamp\twith\ttabs\nand newline",
    "A warm dimmable desk lamp with a brass arm, sold in two colours for the shop catalog.",
    "https://shop.example/lamp?color=red",
    "https://shop.example/lamp-red.png",
  );
  products[0].brand = "Anointed Home";
  products[0].sellerName = "Anointed Home";
  products[0].targetCountries = ["US"];
  products[0].storeCountry = "US";
  products[0].priceAmount = 29.99;
  products[0].currency = "USD";

  const lines = toAcpTsv(products).trimEnd().split("\n");
  assert.equal(lines.length, 3);
  assert.equal(lines[0], ACP_COLUMNS.join("\t"));
  assert.equal(lines[1].split("\t").length, ACP_COLUMNS.length);
  assert.ok(lines[1].includes("Lamp with tabs and newline"));
  assert.ok(!lines[1].includes("\twith"));
});

test("gzipped JSONL round-trips", () => {
  const products = catalog();
  assert.equal(gunzipSync(toGzippedJsonLines(products)).toString("utf8"), toAcpJsonLines(products));
});

test("gzipped TSV round-trips", () => {
  const products = catalog();
  assert.equal(gunzipSync(toGzippedTsv(products)).toString("utf8"), toAcpTsv(products));
});

test("Merchant XML is RSS 2.0 with the Google namespace and escaped text", () => {
  const products = catalog();
  products[0].brand = "Lamp & Co";

  const xml = toMerchantXml(products, { link: "https://shop.example", title: "Shop", description: "The shop feed" });

  assert.ok(xml.startsWith('<?xml version="1.0" encoding="UTF-8"?>'));
  assert.ok(xml.includes('<rss version="2.0" xmlns:g="http://base.google.com/ns/1.0">'));
  assert.ok(xml.includes("<g:id>sku-1</g:id>"));
  assert.ok(xml.includes("<g:price>29.99 USD</g:price>"));
  assert.ok(xml.includes("Lamp &amp; Co"));
  assert.equal((xml.match(/<item>/g) || []).length, 2);
});

test("a variant attribute named after an Object.prototype member becomes a custom label", () => {
  const product = new FeedProduct(
    "sku-proto",
    "Lamp",
    "A lamp that is described for long enough to be useful to an agent.",
    "https://shop.example/proto",
    "https://shop.example/proto.png",
  );
  product.priceAmount = 10;
  product.currency = "USD";
  product.itemGroupId = "group-proto";
  product.variantAttributes = JSON.parse('{"constructor": "X", "toString": "Y", "__proto__": "Z"}');

  const xml = toMerchantXml([product], { link: "https://shop.example" });

  assert.ok(xml.includes("g:custom_label_0"));
  assert.ok(xml.includes("constructor: X"));
});

test("gzipped Merchant XML round-trips", () => {
  const products = catalog();
  const options = { link: "https://shop.example" };
  assert.equal(gunzipSync(toGzippedMerchantXml(products, options)).toString("utf8"), toMerchantXml(products, options));
});

test("validation reports price and currency problems", () => {
  const noCurrency = new FeedProduct("sku-3", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/3", "https://shop.example/3.png");
  noCurrency.priceAmount = 10;
  const noPrice = new FeedProduct("sku-4", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/4", "https://shop.example/4.png");

  const report = validateFeed([noCurrency, noPrice]);

  assert.equal(report.passed, false);
  assert.ok(report.findings.some((finding) => finding.code === "feed.currency.missing" && finding.severity === "error"));
  assert.ok(report.findings.some((finding) => finding.code === "feed.price.missing" && finding.severity === "error"));
});

test("validation requires the OpenAI brand, seller and country fields", () => {
  const product = new FeedProduct("sku-6", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/6", "https://shop.example/6.png");
  product.priceAmount = 10;
  product.currency = "USD";

  const report = validateFeed([product]);

  assert.equal(report.passed, false);
  for (const code of ["feed.brand.missing", "feed.seller_name.missing", "feed.target_countries.missing", "feed.store_country.missing"]) {
    assert.ok(report.findings.some((finding) => finding.code === code && finding.severity === "error"), code);
  }
});

test("Merchant validation does not require the OpenAI-only fields", () => {
  const product = new FeedProduct("sku-7", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/7", "https://shop.example/7.png");
  product.priceAmount = 10;
  product.currency = "USD";

  const merchant = validateFeed([product], FeedTarget.Merchant);
  const openai = validateFeed([product], FeedTarget.OpenAi);

  assert.equal(merchant.findings.some((finding) => finding.code.startsWith("feed.brand")), false);
  assert.equal(merchant.findings.some((finding) => finding.code.startsWith("feed.seller_name")), false);
  assert.equal(merchant.findings.some((finding) => finding.code.startsWith("feed.target_countries")), false);
  assert.equal(merchant.findings.some((finding) => finding.code.startsWith("feed.store_country")), false);
  assert.ok(openai.findings.some((finding) => finding.code === "feed.brand.missing"));
  assert.ok(openai.findings.some((finding) => finding.code === "feed.seller_name.missing"));
  assert.match(toMerchantXml([product], { link: "https://shop.example" }), /<title>Lamp<\/title>/);
});

test("validation requires availability", () => {
  const product = new FeedProduct("sku-5", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/5", "https://shop.example/5.png");
  product.priceAmount = 10;
  product.currency = "USD";
  product.availability = ProductAvailability.None;

  const report = validateFeed([product]);

  assert.equal(report.passed, false);
  assert.ok(report.findings.some((finding) => finding.code === "feed.availability.missing" && finding.severity === "error"));
});

test("validation reports duplicate ids and relative links", () => {
  const first = new FeedProduct("sku-1", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/1", "https://shop.example/1.png");
  const second = new FeedProduct("sku-1", "Shade", "A shade that is described for long enough to be useful to an agent.", "/shade", "https://shop.example/2.png");

  const report = validateFeed([first, second]);

  assert.ok(report.findings.some((finding) => finding.code === "feed.id.duplicate"));
  assert.ok(report.findings.some((finding) => finding.code === "feed.link"));
});

test("an invalid catalog cannot be rendered", () => {
  const product = new FeedProduct("sku-9", "Lamp", "A lamp that is described for long enough to be useful to an agent.", "https://shop.example/9", "https://shop.example/9.png");
  product.priceAmount = 5;
  product.currency = "usd";

  assert.throws(() => toAcpJsonLines([product]), /validation error/);
  assert.throws(() => toMerchantXml([product], { link: "https://shop.example" }), /validation error/);
});

test("a variant needs its five required fields", () => {
  assert.throws(() => new FeedProduct("", "Lamp", "Description", "https://shop.example", "https://shop.example/a.png"), TypeError);
  assert.throws(() => new FeedProduct("sku", "", "Description", "https://shop.example", "https://shop.example/a.png"), TypeError);
  assert.throws(() => new FeedProduct("sku", "Lamp", "", "https://shop.example", "https://shop.example/a.png"), TypeError);
  assert.throws(() => new FeedProduct("sku", "Lamp", "Description", "", "https://shop.example/a.png"), TypeError);
  assert.throws(() => new FeedProduct("sku", "Lamp", "Description", "https://shop.example", " "), TypeError);
});
