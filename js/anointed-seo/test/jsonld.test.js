// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { test } from "node:test";
import assert from "node:assert/strict";
import {
  JsonLdAggregateRating,
  JsonLdArticle,
  JsonLdAvailability,
  JsonLdBreadcrumbItem,
  JsonLdBreadcrumbList,
  JsonLdFaqPage,
  JsonLdGeo,
  JsonLdLocalBusiness,
  JsonLdOffer,
  JsonLdOrganization,
  JsonLdPerson,
  JsonLdPostalAddress,
  JsonLdProduct,
  JsonLdQuestion,
  JsonLdSearchAction,
  JsonLdWebSite,
} from "../src/jsonld.js";

function validProduct() {
  return new JsonLdProduct("Widget", [new JsonLdOffer("9.99", "USD")], {
    description: "A widget.",
    images: ["https://example.com/widget.png"],
    brand: "Anointed",
    sku: "W-1",
    url: "https://example.com/widget",
  });
}

test("product requires a name and at least one offer", () => {
  assert.throws(() => new JsonLdProduct(" ", [new JsonLdOffer("9.99", "USD")]), TypeError);
  assert.throws(() => new JsonLdProduct("Widget", []), TypeError);
  assert.throws(() => new JsonLdProduct("Widget", ["nope"]), TypeError);
});

test("product renders the schema.org shape", () => {
  const root = JSON.parse(validProduct().toJson());
  assert.equal(root["@context"], "https://schema.org");
  assert.equal(root["@type"], "Product");
  assert.equal(root.name, "Widget");
  assert.deepEqual(root.image, ["https://example.com/widget.png"]);
  assert.deepEqual(root.brand, { "@type": "Brand", name: "Anointed" });
  assert.equal(root.offers.length, 1);
  assert.deepEqual(root.offers[0], { "@type": "Offer", price: "9.99", priceCurrency: "USD" });
});

test("gtin uses gtinType or defaults to gtin13", () => {
  const product = new JsonLdProduct("Widget", [new JsonLdOffer("9.99", "USD")], { gtin: "0123456789012" });
  const upc = new JsonLdProduct("Widget", [new JsonLdOffer("9.99", "USD")], {
    gtin: "012345678905",
    gtinType: "gtin12",
  });
  assert.equal(JSON.parse(product.toJson()).gtin13, "0123456789012");
  assert.equal(JSON.parse(upc.toJson()).gtin12, "012345678905");
});

test("a value cannot close the script tag early", () => {
  const hostile = new JsonLdProduct("</script><script>alert(1)</script>", [new JsonLdOffer("1.00", "USD")]);
  const tag = hostile.toScriptTag();
  assert.ok(tag.startsWith('<script type="application/ld+json">'));
  assert.equal(tag.indexOf("</script>"), tag.length - "</script>".length);
  assert.ok(tag.includes("\\u003c/script"));
});

test("valid products have no findings and bare ones warn", () => {
  assert.equal(validProduct().validate().findings.length, 0);

  const bare = new JsonLdProduct("Widget", [new JsonLdOffer("9.99", "USD")]).validate();
  assert.equal(bare.passed, true);
  const codes = bare.findings.map((finding) => finding.code);
  assert.ok(codes.includes("jsonld.product.image.missing"));
  assert.ok(codes.includes("jsonld.product.description.missing"));
  assert.ok(codes.includes("jsonld.product.brand.missing"));
  assert.ok(codes.includes("jsonld.product.identifier.missing"));
});

test("offers reject missing price and currency, and validate their values", () => {
  assert.throws(() => new JsonLdOffer(" ", "USD"), TypeError);
  assert.throws(() => new JsonLdOffer("9.99", " "), TypeError);

  const report = new JsonLdOffer("-1", "usd").validate();
  const codes = report.findings.map((finding) => finding.code);
  assert.ok(codes.includes("jsonld.offer.price.invalid"));
  assert.ok(codes.includes("jsonld.offer.currency.invalid"));

  const node = {};
  new JsonLdOffer("9.99", "USD", {
    availability: JsonLdAvailability.InStock,
    sellerName: "Anointed",
  }).writeTo(node);
  assert.equal(node.availability, "https://schema.org/InStock");
  assert.deepEqual(node.seller, { "@type": "Organization", name: "Anointed" });
});

test("aggregate ratings need a count and an ordered scale", () => {
  assert.throws(() => new JsonLdAggregateRating(4.5, 0, { bestRating: 5, worstRating: 1 }), RangeError);
  assert.throws(() => new JsonLdAggregateRating(4.5, 2), TypeError);
  assert.throws(() => new JsonLdAggregateRating(4.5, 2, { bestRating: 1, worstRating: 5 }), RangeError);

  const report = new JsonLdAggregateRating(9, 3, { bestRating: 5, worstRating: 1 }).validate();
  assert.ok(report.findings.some((finding) => finding.code === "jsonld.rating.value.outOfRange"));
});

test("search actions write the Google template and validate it", () => {
  const action = new JsonLdSearchAction("https://example.com/search?q={search_term_string}");
  const node = {};
  action.writeTo(node);

  assert.equal(node["@type"], "SearchAction");
  assert.equal(node["query-input"], "required name=search_term_string");
  assert.equal(node.target.urlTemplate, "https://example.com/search?q={search_term_string}");
  assert.equal(action.validate().passed, true);

  const broken = new JsonLdSearchAction("https://example.com/search").validate();
  assert.ok(broken.findings.some((finding) => finding.code === "jsonld.searchAction.template.invalid"));
});

test("organizations warn without a logo", () => {
  const report = new JsonLdOrganization("Anointed", "https://example.com").validate();
  assert.ok(report.findings.some((finding) => finding.code === "jsonld.organization.logo.missing"));

  const withLogo = new JsonLdOrganization("Anointed", "https://example.com", {
    logo: "https://example.com/logo.png",
  }).validate();
  assert.ok(!withLogo.findings.some((finding) => finding.code === "jsonld.organization.logo.missing"));
});

test("web sites warn without a search action", () => {
  const report = new JsonLdWebSite("Anointed", "https://example.com").validate();
  assert.ok(report.findings.some((finding) => finding.code === "jsonld.webSite.searchAction.missing"));

  const withAction = new JsonLdWebSite("Anointed", "https://example.com", {
    searchAction: new JsonLdSearchAction("https://example.com/search?q={search_term_string}"),
  }).validate();
  assert.ok(!withAction.findings.some((finding) => finding.code === "jsonld.webSite.searchAction.missing"));
});

test("breadcrumb positions come from the list order", () => {
  const trail = new JsonLdBreadcrumbList([
    new JsonLdBreadcrumbItem("Home", "https://example.com/"),
    new JsonLdBreadcrumbItem("Docs", "https://example.com/docs"),
    new JsonLdBreadcrumbItem("Page"),
  ]);
  const items = JSON.parse(trail.toJson()).itemListElement;

  assert.equal(items.length, 3);
  assert.equal(items[0].position, 1);
  assert.equal(items[2].position, 3);
  assert.equal("item" in items[2], false);
  assert.equal(trail.validate().passed, true);
});

test("breadcrumbs require a url on every crumb but the last", () => {
  const report = new JsonLdBreadcrumbList([
    new JsonLdBreadcrumbItem("Home"),
    new JsonLdBreadcrumbItem("Page"),
  ]).validate();

  assert.ok(report.findings.some((finding) => finding.code === "jsonld.breadcrumb.item.missing"));
  assert.equal(report.passed, false);
});

test("faq pages warn about duplicate questions", () => {
  const report = new JsonLdFaqPage([
    new JsonLdQuestion("Is it free?", "Yes."),
    new JsonLdQuestion("is it FREE?", "Yes."),
  ]).validate();

  assert.ok(report.findings.some((finding) => finding.code === "jsonld.faq.duplicate"));
});

test("articles require an image and warn about missing recommendations", () => {
  assert.throws(
    () => new JsonLdArticle("Headline", new JsonLdPerson("Alexander"), new Date(), " "),
    TypeError,
  );
  assert.throws(() => new JsonLdArticle("Headline", "not a person", new Date(), "https://example.com/a.png"), TypeError);

  const article = new JsonLdArticle(
    "x".repeat(120),
    new JsonLdPerson("Alexander"),
    new Date("2026-01-02T00:00:00Z"),
    "https://example.com/article.png",
  );
  const codes = article.validate().findings.map((finding) => finding.code);
  assert.ok(codes.includes("jsonld.article.headline.tooLong"));
  assert.ok(codes.includes("jsonld.article.publisher.missing"));
  assert.ok(article.toJson().includes("2026-01-02"));
});

test("article publishers are written as nested organizations", () => {
  const article = new JsonLdArticle(
    "Headline",
    new JsonLdPerson("Alexander"),
    new Date("2026-01-02T00:00:00Z"),
    "https://example.com/article.png",
    {
      publisher: new JsonLdOrganization("Anointed", "https://example.com", {
        logo: "https://example.com/logo.png",
      }),
    },
  );
  const publisher = JSON.parse(article.toJson()).publisher;
  assert.equal(publisher["@type"], "Organization");
  assert.equal(publisher.name, "Anointed");
});

test("local businesses require an address and warn without contact details", () => {
  assert.throws(() => new JsonLdLocalBusiness(" ", new JsonLdPostalAddress("1 Main St", "Town", "12345", "US")), TypeError);
  assert.throws(() => new JsonLdLocalBusiness("Shop", null), TypeError);

  const report = new JsonLdLocalBusiness("Shop", new JsonLdPostalAddress("1 Main St", "Town", "12345", "US")).validate();
  assert.ok(report.findings.some((finding) => finding.code === "jsonld.localBusiness.telephone.missing"));
  assert.equal(report.passed, true);
});

test("addresses and coordinates write their parts", () => {
  const address = new JsonLdPostalAddress("1 Main St", "Town", "12345", "US", { addressRegion: "CA" });
  const node = {};
  address.writeTo(node);
  assert.equal(node["@type"], "PostalAddress");
  assert.equal(node.streetAddress, "1 Main St");
  assert.equal(node.addressRegion, "CA");
  assert.equal(node.addressCountry, "US");

  const geo = {};
  new JsonLdGeo(40.5, -73.5).writeTo(geo);
  assert.deepEqual(geo, { "@type": "GeoCoordinates", latitude: 40.5, longitude: -73.5 });
  assert.throws(() => new JsonLdGeo(91, 0), RangeError);
});
