// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import {
  PassThroughHtmlRenderer,
  ReceiptBuilder,
  ReceiptTemplate,
  StatementBuilder,
  StatementTemplate,
  escapeHtml,
  htmlEncode,
} from "../src/index.js";
import { donor, gift, organization, receiptOptions, statementOptions } from "./sample.js";

/**
 * Proves the receipt plain text is exactly the block a donor reads, one fact per line, and ends with a line feed.
 */
test("the receipt text is one fact per line", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 25000 }), receiptOptions());

  assert.equal(
    new ReceiptTemplate().renderText(receipt),
    "Donation receipt R-000001\n"
      + "Organization: Example Charity\n"
      + "EIN: 12-3456789\n"
      + "Issued on: 2027-01-15\n"
      + "Donor: Example Donor\n"
      + "Gift: gift-1\n"
      + "Gift date: 2026-12-01\n"
      + "Amount: $250.00\n"
      + "Acknowledgment: required\n"
      + "Goods or services: No goods or services were provided in exchange for this contribution.\n",
  );
});

/**
 * Proves a non-cash receipt prints the description where a cash receipt prints the amount, so it never shows a
 * dollar figure.
 */
test("a non-cash receipt text shows the description", () => {
  const receipt = ReceiptBuilder.build(
    organization(),
    donor(),
    gift({ kind: "nonCash", amountMinor: null, description: "2012 sedan", nonCashCategory: "vehicle" }),
    receiptOptions(),
  );
  const text = new ReceiptTemplate().renderText(receipt);

  assert.match(text, /Non-cash gift: Vehicle: 2012 sedan/u);
  assert.equal(text.includes("Amount:"), false);
});

/**
 * Proves the HTML document is complete and print-ready: the document type, the title, the organization header, one
 * table row per fact and the statement paragraph.
 */
test("the receipt html is a whole document", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 25000 }), receiptOptions());
  const html = new ReceiptTemplate().renderHtml(receipt);

  assert.ok(html.startsWith("<!DOCTYPE html>\n<html lang=\"en\">\n"));
  assert.ok(html.endsWith("</html>\n"));
  assert.match(html, /<title>Donation receipt R-000001<\/title>/u);
  assert.match(html, /<p class="ein">EIN 12-3456789<\/p>/u);
  assert.match(html, /<tr><th scope="row">Amount<\/th><td>\$250\.00<\/td><\/tr>/u);
  assert.match(html, /<p class="statement">No goods or services were provided in exchange for this contribution\.<\/p>/u);
});

/**
 * Proves an accented name is written as numeric entities and a Chinese name is kept, the way the .NET encoder writes
 * them, so the two stacks produce the same page.
 */
test("html encodes accents and keeps the characters above 255", () => {
  assert.equal(escapeHtml("José Ñúñez 李雷"), "Jos&#233; &#209;&#250;&#241;ez 李雷");
});

/**
 * Proves the five HTML-sensitive characters are escaped, so a name with a bracket cannot break the page.
 */
test("html escapes the five sensitive characters", () => {
  assert.equal(escapeHtml("a & b < c > d \" e ' f"), "a &amp; b &lt; c &gt; d &quot; e &#39; f");
});

/**
 * Proves the `htmlEncode` name the .NET template stack uses is the same encoder as `escapeHtml`, so a ported caller
 * gets the .NET bytes.
 */
test("htmlEncode is the same encoder as escapeHtml", () => {
  assert.equal(htmlEncode("José & <b>"), escapeHtml("José & <b>"));
  assert.equal(htmlEncode("José & <b>"), "Jos&#233; &amp; &lt;b&gt;");
});

/**
 * Proves the pass-through renderer writes the rendered document as UTF-8 bytes and changes nothing, so a stored HTML
 * file and an HTTP body carry the same bytes.
 */
test("the pass-through renderer writes the document as utf-8 bytes", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 25000 }), receiptOptions());
  const html = new ReceiptTemplate().renderHtml(receipt);
  const bytes = new PassThroughHtmlRenderer().render(html);

  assert.ok(bytes instanceof Uint8Array);
  assert.equal(bytes.length, new TextEncoder().encode(html).length);
  assert.equal(new TextDecoder().decode(bytes), html);
  assert.equal(bytes[0], 0x3c);
});

/**
 * Proves the pass-through renderer refuses a value that is not rendered HTML, so it never writes an empty file or a
 * text of the wrong type.
 */
test("the pass-through renderer refuses a non-text document", () => {
  assert.throws(() => new PassThroughHtmlRenderer().render(""), TypeError);
  assert.throws(() => new PassThroughHtmlRenderer().render(undefined), TypeError);
});

/**
 * Proves the statement text lists each gift with its own number, donor, amount and statement, then the totals.
 */
test("the statement text lists the gifts then the totals", () => {
  const statements = StatementBuilder.build(
    organization(),
    [donor()],
    [gift({ id: "g0001", date: "2026-02-01", amountMinor: 25000 })],
    2026,
    statementOptions(),
  );

  assert.equal(
    new StatementTemplate().renderText(statements[0]),
    "Year-end giving statement 2026\n"
      + "Organization: Example Charity\n"
      + "EIN: 12-3456789\n"
      + "Issued on: 2027-01-15\n"
      + "Household: hh-donor-1\n"
      + "Donors: Example Donor\n"
      + "Gift 1\n"
      + "Receipt number: R-000001\n"
      + "Gift date: 2026-02-01\n"
      + "Gift: g0001\n"
      + "Donor: donor-1\n"
      + "Amount: $250.00\n"
      + "Acknowledgment: required\n"
      + "Goods or services: No goods or services were provided in exchange for this contribution.\n"
      + "Cash total: $250.00\n"
      + "Non-cash gifts: 0\n",
  );
});

/**
 * Proves the statement HTML names a non-cash gift as not valued, so the page never suggests a price for property.
 */
test("the statement html marks property as not valued", () => {
  const statements = StatementBuilder.build(
    organization(),
    [donor()],
    [gift({ id: "g0001", date: "2026-02-01", kind: "nonCash", amountMinor: null, description: "A used piano", nonCashCategory: "property" })],
    2026,
    statementOptions(),
  );
  const html = new StatementTemplate().renderHtml(statements[0]);

  assert.match(html, /<td>Property: A used piano \(not valued\)<\/td>/u);
  assert.match(html, /<tr><th scope="row">Gifts<\/th><td>1<\/td><\/tr>/u);
  assert.match(html, /<tr><th scope="row">Cash total<\/th><td>\$0\.00<\/td><\/tr>/u);
});

/**
 * Proves the statement HTML gives each gift its own row in date order, so a household reads one table for the year.
 */
test("the statement html has one row per gift", () => {
  const statements = StatementBuilder.build(
    organization(),
    [donor()],
    [gift({ id: "g0002", date: "2026-03-01", amountMinor: 5000 }), gift({ id: "g0001", date: "2026-02-01", amountMinor: 25000 })],
    2026,
    statementOptions(),
  );
  const html = new StatementTemplate().renderHtml(statements[0]);
  const rows = html.split("\n").filter((line) => line.startsWith("<tr><td>"));

  assert.equal(rows.length, 2);
  assert.match(rows[0], /<td>2026-02-01<\/td><td>R-000001<\/td><td>g0001<\/td>/u);
  assert.match(rows[1], /<td>2026-03-01<\/td><td>R-000002<\/td><td>g0002<\/td>/u);
});
