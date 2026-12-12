// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { usd } from "./money.js";

/**
 * Escapes a value for HTML. A null value becomes empty text.
 *
 * @param {string | null | undefined} value The value to escape.
 * @returns {string} The escaped text.
 */
export function escapeHtml(value) {
  if (value === null || value === undefined) {
    return "";
  }
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

/**
 * The stock acknowledgment layout, matching AnointedAutomation.DonationReceipts.Templates.HtmlReceiptTemplate: a
 * self-contained HTML document and a plain-text body that print the same data in the same order. Every value is
 * escaped, and no clock, culture or random value is read, so the same receipt always renders the same bytes.
 */
export const HtmlReceiptTemplate = Object.freeze({
  /**
   * @param {import("./receipt.js").Receipt} receipt The acknowledgment to render.
   * @returns {string} The HTML document.
   */
  renderHtml(receipt) {
    if (receipt === null || receipt === undefined) {
      throw new TypeError("HtmlReceiptTemplate needs a receipt.");
    }

    const rows = [];
    rows.push(row("Receipt number", receipt.receiptNumber));
    rows.push(row("Issued on", receipt.issuedOn));
    rows.push(row("Donor", receipt.donorName));
    rows.push(row("Gift date", receipt.giftDate));
    rows.push(row("Gift id", receipt.giftId));
    rows.push(amountRow(receipt));
    rows.push(row("Acknowledgment", acknowledgmentText(receipt.acknowledgment)));

    let sections = "";
    if (receipt.quidProQuoResult !== null && receipt.quidProQuoResult !== undefined) {
      sections = "<h2>Quid pro quo disclosure</h2>\n"
        + `<p>${escapeHtml(receipt.quidProQuoResult.disclosure)}</p>\n`
        + `<p>Deductible amount: ${escapeHtml(receipt.quidProQuoResult.deductibleText())}</p>\n`;
    }

    return "<!DOCTYPE html>\n"
      + "<html lang=\"en\">\n"
      + "<head>\n"
      + "<meta charset=\"utf-8\">\n"
      + `<title>Receipt ${escapeHtml(receipt.receiptNumber)}</title>\n`
      + "</head>\n"
      + "<body>\n"
      + `<h1>${escapeHtml(receipt.organizationName)}</h1>\n`
      + "<p>Written acknowledgment of a charitable contribution</p>\n"
      + "<dl>\n"
      + `${rows.join("")}`
      + "</dl>\n"
      + "<h2>Goods or services</h2>\n"
      + `<p>${escapeHtml(receipt.statement)}</p>\n`
      + sections
      + "<footer>\n"
      + `<p>EIN ${escapeHtml(receipt.organizationEin)}</p>\n`
      + "</footer>\n"
      + "</body>\n"
      + "</html>\n";
  },

  /**
   * @param {import("./receipt.js").Receipt} receipt The acknowledgment to render.
   * @returns {string} The plain text, ready for an email body.
   */
  renderText(receipt) {
    if (receipt === null || receipt === undefined) {
      throw new TypeError("HtmlReceiptTemplate needs a receipt.");
    }

    const lines = [];
    lines.push(receipt.organizationName);
    lines.push("Written acknowledgment of a charitable contribution");
    lines.push("");
    lines.push(line("Receipt number", receipt.receiptNumber));
    lines.push(line("Issued on", receipt.issuedOn));
    lines.push(line("Donor", receipt.donorName));
    lines.push(line("Gift date", receipt.giftDate));
    lines.push(line("Gift id", receipt.giftId));
    lines.push(amountLine(receipt));
    lines.push(line("Acknowledgment", acknowledgmentText(receipt.acknowledgment)));
    lines.push("");
    lines.push(line("Goods or services", receipt.statement));
    if (receipt.quidProQuoResult !== null && receipt.quidProQuoResult !== undefined) {
      lines.push("");
      lines.push(line("Quid pro quo", receipt.quidProQuoResult.disclosure));
      lines.push(line("Deductible amount", receipt.quidProQuoResult.deductibleText()));
    }
    lines.push("");
    lines.push(line("EIN", receipt.organizationEin));
    return `${lines.join("\n")}\n`;
  },
});

/**
 * @param {string} name
 * @param {string} value
 * @returns {string}
 */
function row(name, value) {
  return `<dt>${escapeHtml(name)}</dt><dd>${escapeHtml(value)}</dd>\n`;
}

/**
 * @param {import("./receipt.js").Receipt} receipt
 * @returns {string}
 */
function amountRow(receipt) {
  if (receipt.amountMinor !== null && receipt.amountMinor !== undefined) {
    return row("Amount", usd(receipt.amountMinor));
  }
  if (receipt.nonCashDescription !== null && receipt.nonCashDescription !== undefined) {
    return row("Property", receipt.nonCashDescription);
  }
  return row("Amount", "Not stated on this receipt");
}

/**
 * @param {string} name
 * @param {string} value
 * @returns {string}
 */
function line(name, value) {
  return `${name}: ${value}`;
}

/**
 * @param {import("./receipt.js").Receipt} receipt
 * @returns {string}
 */
function amountLine(receipt) {
  if (receipt.amountMinor !== null && receipt.amountMinor !== undefined) {
    return line("Amount", usd(receipt.amountMinor));
  }
  if (receipt.nonCashDescription !== null && receipt.nonCashDescription !== undefined) {
    return line("Property", receipt.nonCashDescription);
  }
  return line("Amount", "Not stated on this receipt");
}

/**
 * @param {string} acknowledgment
 * @returns {string}
 */
function acknowledgmentText(acknowledgment) {
  if (acknowledgment === "required") {
    return "Required";
  }
  if (acknowledgment === "recommended") {
    return "Recommended";
  }
  return acknowledgment;
}
