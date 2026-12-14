// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

/**
 * The donation receipt kit: the shared model, the IRS Publication 1771 rule engine, the receipt builder, the
 * deterministic household resolver, the year-end statement builder, the HTML and plain text templates, and the
 * fixed JSON writer. It is a port of `AnointedAutomation.DonationReceipts`, with the same rules, the same finding codes
 * and the same output bytes.
 */
export * from "./dates.js";
export * from "./households.js";
export * from "./html.js";
export * from "./json.js";
export * from "./models.js";
export * from "./money.js";
export * from "./receipts.js";
export * from "./rendering.js";
export * from "./rules.js";
export * from "./statements.js";
export * from "./template-sections.js";
export * from "./templates.js";
export * from "./token-replacer.js";
