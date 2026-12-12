// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { usd } from "./money.js";

/**
 * The HTML and plain text of a receipt and of a year-end statement. The templates decide wording and layout only; the
 * rules that decide what an acknowledgment must say live in the rule modules. The output is the same bytes the .NET
 * package writes for the shared fixtures, because it is built from strings and integer arithmetic only.
 */

const HTML_ESCAPES = Object.freeze({
  0x22: "&quot;",
  0x26: "&amp;",
  0x27: "&#39;",
  0x3c: "&lt;",
  0x3e: "&gt;",
});

/** The stylesheet both documents print. */
const STYLE = [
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
];

/**
 * Encodes text for HTML the way `System.Net.WebUtility.HtmlEncode` does: the five HTML-sensitive characters, and
 * every character from code point 160 to 255 as a numeric entity, so an accented name survives any encoding and a
 * character above that range stays as it is. This is the `htmlEncode` of the .NET template stack, and `escapeHtml` is
 * the name #924 already shipped for it.
 *
 * @param {string} text The text to encode.
 * @returns {string} The encoded text.
 */
export function htmlEncode(text) {
  let encoded = "";
  for (let i = 0; i < text.length; i += 1) {
    const code = text.charCodeAt(i);
    if (Object.hasOwn(HTML_ESCAPES, code)) {
      encoded += HTML_ESCAPES[code];
    } else if (code >= 0xa0 && code <= 0xff) {
      encoded += `&#${code};`;
    } else {
      encoded += text[i];
    }
  }
  return encoded;
}

/** The #924 name for {@link htmlEncode}, kept so an existing consumer does not change. */
export const escapeHtml = htmlEncode;

/**
 * Builds the head every document shares.
 *
 * @param {string} title The document title.
 * @returns {string[]} The head lines.
 */
function head(title) {
  return [
    "<!DOCTYPE html>",
    '<html lang="en">',
    "<head>",
    '<meta charset="utf-8">',
    `<title>${escapeHtml(title)}</title>`,
    ...STYLE,
    "</head>",
    "<body>",
  ];
}

/**
 * Builds the organization header both documents print.
 *
 * @param {string} organizationName The legal name.
 * @param {string} organizationEin The employer identification number.
 * @returns {string[]} The header lines.
 */
function organizationHeader(organizationName, organizationEin) {
  return [
    "<header>",
    `<p class="organization">${escapeHtml(organizationName)}</p>`,
    `<p class="ein">EIN ${escapeHtml(organizationEin)}</p>`,
    "</header>",
  ];
}

/**
 * Renders one receipt as the whole HTML document and as the plain text of the email body.
 */
export class ReceiptTemplate {
  /**
   * The HTML document a donor can keep.
   *
   * @param {import("./receipts.js").Receipt} receipt The acknowledgment to render.
   * @returns {string} The whole HTML document, ending with a line feed.
   */
  renderHtml(receipt) {
    const title = `Donation receipt ${receipt.receiptNumber}`;
    const amountRow = receipt.nonCashDescription === null
      ? `<tr><th scope="row">Amount</th><td>${usd(receipt.amountMinor)}</td></tr>`
      : `<tr><th scope="row">Non-cash gift</th><td>${escapeHtml(receipt.nonCashDescription)}</td></tr>`;

    const lines = [
      ...head(title),
      ...organizationHeader(receipt.organizationName, receipt.organizationEin),
      "<main>",
      `<h1>${escapeHtml(title)}</h1>`,
      "<table>",
      "<tbody>",
      `<tr><th scope="row">Receipt number</th><td>${escapeHtml(receipt.receiptNumber)}</td></tr>`,
      `<tr><th scope="row">Issued on</th><td>${escapeHtml(receipt.issuedOn)}</td></tr>`,
      `<tr><th scope="row">Donor</th><td>${escapeHtml(receipt.donorName)}</td></tr>`,
      `<tr><th scope="row">Gift</th><td>${escapeHtml(receipt.giftId)}</td></tr>`,
      `<tr><th scope="row">Gift date</th><td>${escapeHtml(receipt.giftDate)}</td></tr>`,
      amountRow,
      `<tr><th scope="row">Acknowledgment</th><td>${escapeHtml(receipt.acknowledgment)}</td></tr>`,
      "</tbody>",
      "</table>",
      `<p class="statement">${escapeHtml(receipt.statement)}</p>`,
      "</main>",
      "<footer>",
      `<p class="issued">Issued on ${escapeHtml(receipt.issuedOn)}</p>`,
      "</footer>",
      "</body>",
      "</html>",
    ];

    return `${lines.join("\n")}\n`;
  }

  /**
   * The plain text of the acknowledgment, for the email body.
   *
   * @param {import("./receipts.js").Receipt} receipt The acknowledgment to render.
   * @returns {string} The plain text, ending with a line feed.
   */
  renderText(receipt) {
    const lines = [
      `Donation receipt ${receipt.receiptNumber}`,
      `Organization: ${receipt.organizationName}`,
      `EIN: ${receipt.organizationEin}`,
      `Issued on: ${receipt.issuedOn}`,
      `Donor: ${receipt.donorName}`,
      `Gift: ${receipt.giftId}`,
      `Gift date: ${receipt.giftDate}`,
    ];

    if (receipt.nonCashDescription === null) {
      lines.push(`Amount: ${usd(receipt.amountMinor)}`);
    } else {
      lines.push(`Non-cash gift: ${receipt.nonCashDescription}`);
    }

    lines.push(`Acknowledgment: ${receipt.acknowledgment}`);
    lines.push(`Goods or services: ${receipt.statement}`);

    return `${lines.join("\n")}\n`;
  }
}

/**
 * Renders one year-end statement as the whole HTML document and as the plain text of the email body. A non-cash gift
 * is printed as its description and marked as not valued, because only the donor values the property.
 */
export class StatementTemplate {
  /**
   * The HTML document a household can keep.
   *
   * @param {import("./statements.js").YearEndStatement} statement The statement to render.
   * @returns {string} The whole HTML document, ending with a line feed.
   */
  renderHtml(statement) {
    const title = `Year-end giving statement ${statement.year}`;
    const rows = statement.lines.map((line) => {
      const amount = line.nonCashDescription === null
        ? usd(line.amountMinor)
        : `${escapeHtml(line.nonCashDescription)} (not valued)`;
      return `<tr><td>${escapeHtml(line.giftDate)}</td><td>${escapeHtml(line.receiptNumber)}</td><td>${escapeHtml(line.giftId)}</td><td>${amount}</td><td>${escapeHtml(line.statement)}</td></tr>`;
    });

    const lines = [
      ...head(title),
      ...organizationHeader(statement.organizationName, statement.organizationEin),
      "<main>",
      `<h1>${escapeHtml(title)}</h1>`,
      "<table>",
      "<tbody>",
      `<tr><th scope="row">Household</th><td>${escapeHtml(statement.householdId)}</td></tr>`,
      `<tr><th scope="row">Donors</th><td>${escapeHtml(statement.donorNames.join(", "))}</td></tr>`,
      `<tr><th scope="row">Gifts</th><td>${statement.lines.length}</td></tr>`,
      `<tr><th scope="row">Cash total</th><td>${usd(statement.cashTotalMinor)}</td></tr>`,
      `<tr><th scope="row">Non-cash gifts</th><td>${statement.nonCashCount}</td></tr>`,
      "</tbody>",
      "</table>",
      '<table class="gifts">',
      "<thead>",
      '<tr><th scope="col">Gift date</th><th scope="col">Receipt number</th><th scope="col">Gift</th><th scope="col">Amount</th><th scope="col">Goods or services</th></tr>',
      "</thead>",
      "<tbody>",
      ...rows,
      "</tbody>",
      "</table>",
      "</main>",
      "<footer>",
      `<p class="issued">Issued on ${escapeHtml(statement.issuedOn)}</p>`,
      "</footer>",
      "</body>",
      "</html>",
    ];

    return `${lines.join("\n")}\n`;
  }

  /**
   * The plain text of the statement, for the email body.
   *
   * @param {import("./statements.js").YearEndStatement} statement The statement to render.
   * @returns {string} The plain text, ending with a line feed.
   */
  renderText(statement) {
    const lines = [
      `Year-end giving statement ${statement.year}`,
      `Organization: ${statement.organizationName}`,
      `EIN: ${statement.organizationEin}`,
      `Issued on: ${statement.issuedOn}`,
      `Household: ${statement.householdId}`,
      `Donors: ${statement.donorNames.join(", ")}`,
    ];

    for (let i = 0; i < statement.lines.length; i += 1) {
      const line = statement.lines[i];
      lines.push(`Gift ${i + 1}`);
      lines.push(`Receipt number: ${line.receiptNumber}`);
      lines.push(`Gift date: ${line.giftDate}`);
      lines.push(`Gift: ${line.giftId}`);
      lines.push(`Donor: ${line.donorId}`);
      lines.push(line.nonCashDescription === null
        ? `Amount: ${usd(line.amountMinor)}`
        : `Non-cash gift: ${line.nonCashDescription}`);
      lines.push(`Acknowledgment: ${line.acknowledgment}`);
      lines.push(`Goods or services: ${line.statement}`);
    }

    lines.push(`Cash total: ${usd(statement.cashTotalMinor)}`);
    lines.push(`Non-cash gifts: ${statement.nonCashCount}`);

    return `${lines.join("\n")}\n`;
  }
}
