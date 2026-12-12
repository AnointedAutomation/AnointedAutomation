// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import test from "node:test";
import assert from "node:assert/strict";
import { TokenReplacer, TemplateSections, ReceiptBuilder, ReceiptTemplate } from "../src/index.js";
import { donor, gift, organization, receiptOptions } from "./sample.js";

/**
 * Proves the head is a whole document opening: the document type, the language, the title encoded for HTML and the
 * print stylesheet, up to the opening body tag.
 */
test("the head opens a whole document", () => {
  const head = new TemplateSections().head("Receipt for José");

  assert.equal(head[0], "<!DOCTYPE html>");
  assert.equal(head[1], '<html lang="en">');
  assert.equal(head[2], "<head>");
  assert.ok(head.includes("<title>Receipt for Jos&#233;</title>"));
  assert.ok(head.includes("<style>"));
  assert.equal(head[head.length - 1], "<body>");
});

/**
 * Proves the organization header prints the legal name and the employer identification number in the two paragraphs
 * both documents use.
 */
test("the organization header names the charity and its ein", () => {
  const header = new TemplateSections().organizationHeader("Example Charity", "12-3456789");

  assert.deepEqual(header, [
    "<header>",
    '<p class="organization">Example Charity</p>',
    '<p class="ein">EIN 12-3456789</p>',
    "</header>",
  ]);
});

/**
 * Proves the footer states the issue date, so two renderings of one document agree on when it was issued.
 */
test("the footer states the issue date", () => {
  const footer = new TemplateSections().footer("2027-01-15");

  assert.deepEqual(footer, [
    "<footer>",
    '<p class="issued">Issued on 2027-01-15</p>',
    "</footer>",
  ]);
});

/**
 * Proves a section refuses a blank input, so a document cannot be built from an empty title or date.
 */
test("a section refuses a blank input", () => {
  const sections = new TemplateSections();

  assert.throws(() => sections.head(" "), TypeError);
  assert.throws(() => sections.organizationHeader("", "12-3456789"), TypeError);
  assert.throws(() => sections.footer(undefined), TypeError);
});

/**
 * Proves the receipt template is built from those sections, so the helpers and the documents cannot drift apart.
 */
test("the receipt document uses the shared sections", () => {
  const receipt = ReceiptBuilder.build(organization(), donor(), gift({ amountMinor: 25000 }), receiptOptions());
  const html = new ReceiptTemplate().renderHtml(receipt);
  const sections = new TemplateSections();

  assert.ok(html.startsWith(`${sections.head(`Donation receipt ${receipt.receiptNumber}`).join("\n")}\n`));
  assert.ok(html.includes(`${sections.footer(receipt.issuedOn).join("\n")}\n`));
});

/**
 * Proves every occurrence of every token is replaced, so a statement that names a value twice never prints a
 * placeholder.
 */
test("the token replacer replaces every occurrence", () => {
  const replaced = new TokenReplacer({ value: "$40.00", payment: "$100.00" })
    .replace("A {payment} payment, a {value} benefit and a second {value} mention.");

  assert.equal(replaced, "A $100.00 payment, a $40.00 benefit and a second $40.00 mention.");
});

/**
 * Proves a token no value names stays in the text, because a funder's own placeholder must not vanish silently.
 */
test("the token replacer keeps an unknown token", () => {
  assert.equal(new TokenReplacer({ value: "$40.00" }).replace("{value} and {other}"), "$40.00 and {other}");
});

/**
 * Proves the token replacer refuses a map or a text it cannot use, so a bad replacement fails instead of printing an
 * empty statement.
 */
test("the token replacer refuses a bad map or text", () => {
  assert.throws(() => new TokenReplacer({}), TypeError);
  assert.throws(() => new TokenReplacer({ value: 4000 }), TypeError);
  assert.throws(() => new TokenReplacer({ " ": "x" }), TypeError);
  assert.throws(() => new TokenReplacer({ value: "$40.00" }).replace(null), TypeError);
});
