// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { usd } from "./money.js";

/**
 * Escapes a value for HTML. A null value becomes empty text. The five markup characters become named references and
 * every code point from 160 to 255 becomes a numeric reference, which is exactly what
 * `System.Net.WebUtility.HtmlEncode` writes, so both stacks render the same bytes for the same receipt.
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
    .replaceAll("'", "&#39;")
    .replace(/[\u00A0-\u00FF]/g, (character) => `&#${character.codePointAt(0)};`);
}

/**
 * The two parts of a document a caller may reword: the header above the legal body and the footer below it, matching
 * AnointedAutomation.DonationReceipts.Templates.TemplateSections. Each part is an HTML fragment that may carry the
 * tokens `{organizationName}`, `{organizationEin}`, `{signerName}`, `{signerTitle}` and `{issuedOn}`; every token value
 * is HTML-encoded before it is substituted, and an unknown token is an error.
 */
export class TemplateSections {
  /**
   * @param {{ header: string, footer: string }} fields The header and footer HTML fragments.
   */
  constructor(fields) {
    if (typeof fields.header !== "string") {
      throw new TypeError("TemplateSections header is required.");
    }
    if (typeof fields.footer !== "string") {
      throw new TypeError("TemplateSections footer is required.");
    }
    this.header = fields.header;
    this.footer = fields.footer;
  }

  /**
   * The header and footer this package ships. A caller passes this one explicitly, so no document is laid out by a
   * default the caller never chose.
   *
   * @returns {TemplateSections} The shipped sections.
   */
  static get Default() {
    return DEFAULT_SECTIONS;
  }
}

const DEFAULT_SECTIONS = new TemplateSections({
  header: "<h1>{organizationName}</h1>\n",
  footer: "<p>EIN {organizationEin}</p>\n",
});

/**
 * Substitutes `{name}` tokens in one template text in a single pass, matching
 * AnointedAutomation.DonationReceipts.Templates.TokenReplacer. A token the value table does not name is an error rather
 * than a silent blank, because a document that quietly loses a field is worse than a failure.
 */
export const TokenReplacer = Object.freeze({
  /**
   * @param {string} template The text to scan.
   * @param {Record<string, string>} values The replacement for each token name, without the braces.
   * @returns {string} The substituted text.
   */
  replace(template, values) {
    if (typeof template !== "string") {
      throw new TypeError("TokenReplacer needs a template string.");
    }
    if (values === null || values === undefined || typeof values !== "object") {
      throw new TypeError("TokenReplacer needs the token values.");
    }

    let output = "";
    let index = 0;
    while (index < template.length) {
      const open = template.indexOf("{", index);
      if (open < 0) {
        output += template.slice(index);
        break;
      }
      output += template.slice(index, open);
      const close = template.indexOf("}", open + 1);
      if (close < 0) {
        // An unmatched brace is literal text: only a complete token can name a value.
        output += template.slice(open);
        break;
      }
      const name = template.slice(open + 1, close);
      if (!Object.prototype.hasOwnProperty.call(values, name)) {
        throw new TypeError(`Unknown template token {${name}}.`);
      }
      output += values[name];
      index = close + 1;
    }
    return output;
  },
});

/**
 * The reference renderer, matching AnointedAutomation.DonationReceipts.Rendering.PassThroughHtmlRenderer: it returns
 * the HTML as UTF-8 bytes and adds nothing, so a caller that stores or emails HTML needs no engine.
 */
export const PassThroughHtmlRenderer = Object.freeze({
  /**
   * @param {string} html The HTML to encode.
   * @returns {Uint8Array} The UTF-8 bytes, without a byte order mark.
   */
  render(html) {
    if (typeof html !== "string") {
      throw new TypeError("PassThroughHtmlRenderer needs the HTML.");
    }
    return new TextEncoder().encode(html);
  },
});

/**
 * The languages an HTML document may declare: a lower-case code, optionally with a region.
 */
const LANGUAGE_PATTERN = /^[a-z]{2}(-[A-Z]{2})?$/;

/**
 * The one print stylesheet, so the document needs no external file. It matches the .NET template character for
 * character, because the fixtures compare the two stacks' HTML byte for byte.
 */
const STYLE_BLOCK = "body { font-family: Georgia, serif; margin: 2rem; }\n"
  + "header { border-bottom: 1px solid black; margin-bottom: 1rem; }\n"
  + "dt { font-weight: bold; }\n"
  + "dd { margin: 0 0 0.5rem 1rem; }\n"
  + "table { border-collapse: collapse; width: 100%; }\n"
  + "th, td { text-align: left; padding: 0.25rem 0.5rem; border-bottom: 1px solid black; }\n"
  + "footer { border-top: 1px solid black; margin-top: 1rem; padding-top: 0.5rem; }\n"
  + "@media print { body { margin: 0; } header, footer { border: 0; } }\n";

/**
 * The stock layout for receipts and year-end statements, matching
 * AnointedAutomation.DonationReceipts.Templates.HtmlReceiptTemplate: a self-contained HTML document and a plain-text
 * body that print the same data in the same order. Every value is escaped, the document points at no script,
 * stylesheet, font or image, and no clock, culture or random value is read, so the same document always renders the
 * same bytes. The header and footer are `TemplateSections` the caller passes explicitly; the body and the
 * goods-or-services statement are fixed, because they carry the legal text.
 */
export class HtmlReceiptTemplate {
  /**
   * @param {{ sections: TemplateSections, language: string }} fields The sections to use and the document language.
   */
  constructor(fields) {
    if (!(fields.sections instanceof TemplateSections)) {
      throw new TypeError("HtmlReceiptTemplate needs TemplateSections.");
    }
    if (typeof fields.language !== "string" || fields.language.trim() === "") {
      throw new TypeError("A template needs a language code such as en or en-US.");
    }
    if (!LANGUAGE_PATTERN.test(fields.language)) {
      throw new TypeError(`Language ${fields.language} is not a code such as en or en-US.`);
    }
    this.sections = fields.sections;
    this.language = fields.language;
  }

  /**
   * Renders a receipt or a year-end statement as HTML.
   *
   * @param {import("./receipt.js").Receipt | import("./statement.js").YearEndStatement} document The document to render.
   * @returns {string} The HTML document.
   */
  renderHtml(document) {
    if (document === null || document === undefined) {
      throw new TypeError("HtmlReceiptTemplate needs a document.");
    }
    return isStatement(document) ? this.#statementHtml(document) : this.#receiptHtml(document);
  }

  /**
   * Renders a receipt or a year-end statement as plain text, for the email body.
   *
   * @param {import("./receipt.js").Receipt | import("./statement.js").YearEndStatement} document The document to render.
   * @returns {string} The plain text.
   */
  renderText(document) {
    if (document === null || document === undefined) {
      throw new TypeError("HtmlReceiptTemplate needs a document.");
    }
    return isStatement(document) ? statementText(document) : receiptText(document);
  }

  /**
   * @param {import("./receipt.js").Receipt} receipt
   * @returns {string}
   */
  #receiptHtml(receipt) {
    let html = head(`Receipt ${escapeHtml(receipt.receiptNumber)}`, this.language);
    html += "<body>\n";
    html += this.#header(receipt.organizationName, receipt.organizationEin, receipt.issuedOn);
    html += "<section>\n";
    html += "<p>Written acknowledgment of a charitable contribution</p>\n";
    html += "<dl>\n";
    html += row("Receipt number", receipt.receiptNumber);
    html += row("Issued on", receipt.issuedOn);
    html += row("Donor", receipt.donorName);
    html += row("Gift date", receipt.giftDate);
    html += row("Gift id", receipt.giftId);
    html += amountRow(receipt);
    html += row("Acknowledgment", acknowledgmentText(receipt.acknowledgment));
    html += "</dl>\n";
    html += "</section>\n";
    html += "<section>\n";
    html += "<h2>Goods or services</h2>\n";
    html += `<p>${escapeHtml(receipt.statement)}</p>\n`;
    if (receipt.quidProQuoResult !== null && receipt.quidProQuoResult !== undefined) {
      html += "<h2>Quid pro quo disclosure</h2>\n";
      html += `<p>${escapeHtml(receipt.quidProQuoResult.disclosure)}</p>\n`;
      html += `<p>Deductible amount: ${escapeHtml(receipt.quidProQuoResult.deductibleText())}</p>\n`;
    }
    html += "</section>\n";
    html += this.#footer(receipt.organizationName, receipt.organizationEin, receipt.issuedOn);
    html += "</body>\n";
    html += "</html>\n";
    return html;
  }

  /**
   * @param {import("./statement.js").YearEndStatement} statement
   * @returns {string}
   */
  #statementHtml(statement) {
    let html = head(`Year-end statement ${statement.year} for ${escapeHtml(statement.donorName)}`, this.language);
    html += "<body>\n";
    html += this.#header(statement.organizationName, statement.organizationEin, null);
    html += "<section>\n";
    html += `<p>Year-end giving statement for ${statement.year}</p>\n`;
    html += "<dl>\n";
    html += row("Donor", statement.donorName);
    html += row("Year", String(statement.year));
    html += row("Cash total", usd(statement.totalCashMinor));
    html += row("Non-cash gifts", String(statement.nonCashGiftCount));
    html += "</dl>\n";
    html += "</section>\n";
    html += "<section>\n";
    html += "<h2>Gifts</h2>\n";
    html += "<table>\n";
    html += "<thead>\n";
    html += "<tr><th>Date</th><th>Receipt</th><th>Amount or property</th><th>Goods or services</th></tr>\n";
    html += "</thead>\n";
    html += "<tbody>\n";
    for (const line of statement.lines) {
      html += "<tr>";
      html += `<td>${escapeHtml(line.giftDate)}</td>`;
      html += `<td>${escapeHtml(line.receiptNumber)}</td>`;
      html += `<td>${escapeHtml(amountText(line))}</td>`;
      html += `<td>${escapeHtml(line.statement)}</td>`;
      html += "</tr>\n";
    }
    html += "</tbody>\n";
    html += "</table>\n";
    html += `<p>${escapeHtml(statement.statement)}</p>\n`;
    html += "</section>\n";
    html += this.#footer(statement.organizationName, statement.organizationEin, null);
    html += "</body>\n";
    html += "</html>\n";
    return html;
  }

  /**
   * @param {string} organizationName
   * @param {string} organizationEin
   * @param {string | null} issuedOn
   * @returns {string}
   */
  #header(organizationName, organizationEin, issuedOn) {
    return "<header>\n" + TokenReplacer.replace(this.sections.header, tokenValues(organizationName, organizationEin, issuedOn)) + "</header>\n";
  }

  /**
   * @param {string} organizationName
   * @param {string} organizationEin
   * @param {string | null} issuedOn
   * @returns {string}
   */
  #footer(organizationName, organizationEin, issuedOn) {
    return "<footer>\n" + TokenReplacer.replace(this.sections.footer, tokenValues(organizationName, organizationEin, issuedOn)) + "</footer>\n";
  }
}

/**
 * True when a rendered document is a year-end statement rather than a receipt.
 *
 * @param {object} document The document to check.
 * @returns {boolean} True for a statement.
 */
function isStatement(document) {
  return Array.isArray(document.lines) && typeof document.year === "number";
}

/**
 * The token values of a document, HTML-encoded before they reach the caller's section. A receipt and a statement carry
 * no signer, so those two tokens are empty; a document that carries no issue date leaves `{issuedOn}` empty too.
 *
 * @param {string} organizationName
 * @param {string} organizationEin
 * @param {string | null} issuedOn
 * @returns {Record<string, string>}
 */
function tokenValues(organizationName, organizationEin, issuedOn) {
  return {
    organizationName: escapeHtml(organizationName),
    organizationEin: escapeHtml(organizationEin),
    signerName: "",
    signerTitle: "",
    issuedOn: issuedOn === null || issuedOn === undefined ? "" : escapeHtml(issuedOn),
  };
}

/**
 * @param {string} title
 * @param {string} language
 * @returns {string}
 */
function head(title, language) {
  return "<!DOCTYPE html>\n"
    + `<html lang="${language}">\n`
    + "<head>\n"
    + "<meta charset=\"utf-8\">\n"
    + `<title>${title}</title>\n`
    + `<style>\n${STYLE_BLOCK}</style>\n`
    + "</head>\n";
}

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
 * The amount or property text of one statement line, never a value for a non-cash gift.
 *
 * @param {{ amountMinor: number | null, nonCashDescription: string | null }} line The statement line.
 * @returns {string} The amount or the property description.
 */
function amountText(line) {
  if (line.amountMinor !== null && line.amountMinor !== undefined) {
    return usd(line.amountMinor);
  }
  if (line.nonCashDescription !== null && line.nonCashDescription !== undefined) {
    return line.nonCashDescription;
  }
  return "Not stated on this receipt";
}

/**
 * @param {import("./receipt.js").Receipt} receipt
 * @returns {string}
 */
function receiptText(receipt) {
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
}

/**
 * @param {import("./statement.js").YearEndStatement} statement
 * @returns {string}
 */
function statementText(statement) {
  const lines = [];
  lines.push(statement.organizationName);
  lines.push(`Year-end giving statement for ${statement.year}`);
  lines.push("");
  lines.push(line("Donor", statement.donorName));
  lines.push(line("Year", String(statement.year)));
  lines.push(line("Cash total", usd(statement.totalCashMinor)));
  lines.push(line("Non-cash gifts", String(statement.nonCashGiftCount)));
  lines.push("");
  lines.push("Gifts");
  for (const entry of statement.lines) {
    lines.push(`${entry.giftDate} ${entry.receiptNumber} ${amountText(entry)}`);
    lines.push(line("Goods or services", entry.statement));
  }
  lines.push("");
  lines.push(line("Summary", statement.statement));
  lines.push(line("EIN", statement.organizationEin));
  return `${lines.join("\n")}\n`;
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
