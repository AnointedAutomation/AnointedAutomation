// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { htmlEncode } from "./html.js";
import { usd } from "./money.js";
import { TemplateSections } from "./template-sections.js";

/** The sections both documents are built from. */
const SECTIONS = new TemplateSections();

/**
 * The HTML and plain text of a receipt and of a year-end statement. The templates decide wording and layout only; the
 * rules that decide what an acknowledgment must say live in the rule modules. The output is the same bytes the .NET
 * package writes for the shared fixtures, because it is built from strings and integer arithmetic only.
 */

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
      : `<tr><th scope="row">Non-cash gift</th><td>${htmlEncode(receipt.nonCashDescription)}</td></tr>`;

    const lines = [
      ...SECTIONS.head(title),
      ...SECTIONS.organizationHeader(receipt.organizationName, receipt.organizationEin),
      "<main>",
      `<h1>${htmlEncode(title)}</h1>`,
      "<table>",
      "<tbody>",
      `<tr><th scope="row">Receipt number</th><td>${htmlEncode(receipt.receiptNumber)}</td></tr>`,
      `<tr><th scope="row">Issued on</th><td>${htmlEncode(receipt.issuedOn)}</td></tr>`,
      `<tr><th scope="row">Donor</th><td>${htmlEncode(receipt.donorName)}</td></tr>`,
      `<tr><th scope="row">Gift</th><td>${htmlEncode(receipt.giftId)}</td></tr>`,
      `<tr><th scope="row">Gift date</th><td>${htmlEncode(receipt.giftDate)}</td></tr>`,
      amountRow,
      `<tr><th scope="row">Acknowledgment</th><td>${htmlEncode(receipt.acknowledgment)}</td></tr>`,
      "</tbody>",
      "</table>",
      `<p class="statement">${htmlEncode(receipt.statement)}</p>`,
      "</main>",
      ...SECTIONS.footer(receipt.issuedOn),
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
        : `${htmlEncode(line.nonCashDescription)} (not valued)`;
      return `<tr><td>${htmlEncode(line.giftDate)}</td><td>${htmlEncode(line.receiptNumber)}</td><td>${htmlEncode(line.giftId)}</td><td>${amount}</td><td>${htmlEncode(line.statement)}</td></tr>`;
    });

    const lines = [
      ...SECTIONS.head(title),
      ...SECTIONS.organizationHeader(statement.organizationName, statement.organizationEin),
      "<main>",
      `<h1>${htmlEncode(title)}</h1>`,
      "<table>",
      "<tbody>",
      `<tr><th scope="row">Household</th><td>${htmlEncode(statement.householdId)}</td></tr>`,
      `<tr><th scope="row">Donors</th><td>${htmlEncode(statement.donorNames.join(", "))}</td></tr>`,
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
      ...SECTIONS.footer(statement.issuedOn),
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
