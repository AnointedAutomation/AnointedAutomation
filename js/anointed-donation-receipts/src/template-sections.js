// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { htmlEncode } from "./html.js";

/** The stylesheet both documents print. */
const STYLE = Object.freeze([
  "<style>",
  "body { font-family: system-ui, sans-serif; line-height: 1.4; margin: 2rem; color: #111111; }",
  "h1 { font-size: 1.4rem; margin: 0 0 1rem 0; }",
  "table { border-collapse: collapse; }",
  "th, td { text-align: left; padding: 0.25rem 1rem 0.25rem 0; vertical-align: top; }",
  ".statement { margin: 1rem 0 0 0; }",
  "@media print {",
  "  body { margin: 0; }",
  "}",
  "</style>",
]);

/**
 * The named sections every HTML document in the kit is built from: the head with the title and the print stylesheet,
 * the organization header with its employer identification number, and the footer with the issue date. It is the port
 * of the .NET `TemplateSections`, so a receipt and a year-end statement share one section order.
 */
export class TemplateSections {
  /**
   * The head of one document, up to and including the opening body tag.
   *
   * @param {string} title The document title. Not blank.
   * @returns {string[]} The head lines.
   * @throws {TypeError} The title is not a string or is blank.
   */
  head(title) {
    requireText(title, "A document title");
    return [
      "<!DOCTYPE html>",
      "<html lang=\"en\">",
      "<head>",
      "<meta charset=\"utf-8\">",
      `<title>${htmlEncode(title)}</title>`,
      ...STYLE,
      "</head>",
      "<body>",
    ];
  }

  /**
   * The organization header both documents print.
   *
   * @param {string} organizationName The charity's legal name. Not blank.
   * @param {string} organizationEin The employer identification number. Not blank.
   * @returns {string[]} The header lines.
   * @throws {TypeError} A value is not a string or is blank.
   */
  organizationHeader(organizationName, organizationEin) {
    requireText(organizationName, "An organization name");
    requireText(organizationEin, "An employer identification number");
    return [
      "<header>",
      `<p class="organization">${htmlEncode(organizationName)}</p>`,
      `<p class="ein">EIN ${htmlEncode(organizationEin)}</p>`,
      "</header>",
    ];
  }

  /**
   * The footer that states the issue date, so two renderings of one document agree on it.
   *
   * @param {string} issuedOn The issue date, as YYYY-MM-DD. Not blank.
   * @returns {string[]} The footer lines.
   * @throws {TypeError} The date is not a string or is blank.
   */
  footer(issuedOn) {
    requireText(issuedOn, "An issue date");
    return [
      "<footer>",
      `<p class="issued">Issued on ${htmlEncode(issuedOn)}</p>`,
      "</footer>",
    ];
  }
}

/**
 * Proves a section input is a text a document can print.
 *
 * @param {string} value The value to check.
 * @param {string} what The name of the value, for the message.
 * @throws {TypeError} The value is not a string or is blank.
 */
function requireText(value, what) {
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError(`${what} must be a text that is not blank.`);
  }
}
