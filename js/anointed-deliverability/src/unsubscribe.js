// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";

/**
 * What kind of mail the checked message is, which decides how strict the unsubscribe rules are. `none` is the
 * undetermined value and every check rejects it; bulk marketing mail needs one-click unsubscribe, and transactional
 * mail only has its headers checked when they are present. The values match the .NET `MessageKind`.
 */
export const MessageKind = Object.freeze({
  None: "none",
  Marketing: "marketing",
  Transactional: "transactional",
});

const KINDS = Object.freeze(Object.values(MessageKind));

const UNSUBSCRIBE_NAME = "List-Unsubscribe";
const POST_NAME = "List-Unsubscribe-Post";
const DKIM_NAME = "DKIM-Signature";
const POST_TOKEN = "List-Unsubscribe=One-Click";
const RFC_2369 = "https://www.rfc-editor.org/rfc/rfc2369#section-3.2";
const RFC_8058_POST = "https://www.rfc-editor.org/rfc/rfc8058#section-3.1";
const RFC_8058_SIGNATURE = "https://www.rfc-editor.org/rfc/rfc8058#section-4";

/**
 * What `checkUnsubscribe` found: the URIs the message offers for unsubscribing, whether the message meets the RFC 8058
 * one-click rules, and the typed findings. Every list is a frozen copy, so the answer never changes after the check
 * returns.
 */
export class UnsubscribeResult {
  /**
   * @param {string[]} unsubscribeUris The URIs from every `List-Unsubscribe` header, in header order.
   * @param {boolean} oneClickReady True when the message is marketing mail and has no error finding.
   * @param {DeliverabilityFinding[]} findings The findings, sorted by severity descending, then code and evidence.
   * @throws {TypeError} A list is not an array or a value is not a boolean.
   */
  constructor(unsubscribeUris, oneClickReady, findings) {
    if (!Array.isArray(unsubscribeUris) || !Array.isArray(findings)) {
      throw new TypeError("An unsubscribe result needs a list of URIs and a list of findings.");
    }
    if (typeof oneClickReady !== "boolean") {
      throw new TypeError("An unsubscribe result needs the one-click ready flag.");
    }

    this.unsubscribeUris = Object.freeze([...unsubscribeUris]);
    this.oneClickReady = oneClickReady;
    this.findings = Object.freeze([...findings]);
    Object.freeze(this);
  }
}

/**
 * Checks the unsubscribe headers of one sample message offline: the `List-Unsubscribe` URIs (RFC 2369 section 3.2),
 * the exact `List-Unsubscribe-Post` token (RFC 8058 section 3.1) and whether a `DKIM-Signature` covers both headers in
 * its `h=` tag (RFC 8058 section 4). It never sends a request to a URI and never verifies a signature; a normal
 * outcome, including a missing or broken header, is a finding.
 *
 * @param {string|Array<{name: string, value: string}>|Array<[string, string]>} headers A raw header block, read up to
 *   the first empty line, or a list of name and value pairs in message order. Names are compared ignoring case.
 * @param {"marketing"|"transactional"} kind Marketing or transactional. `none` is rejected.
 * @returns {UnsubscribeResult} The URIs, whether one-click unsubscribe is ready, and the findings.
 * @throws {TypeError} The headers are missing, the kind is `none`, a name or value is missing, or a line is not a
 *   header.
 */
export function checkUnsubscribe(headers, kind) {
  if (typeof headers !== "string" && !Array.isArray(headers)) {
    throw new TypeError("The unsubscribe check needs a header block or a list of headers.");
  }
  if (!KINDS.includes(kind) || kind === MessageKind.None) {
    throw new TypeError("A message kind is required.");
  }

  const pairs = typeof headers === "string" ? parseHeaders(headers) : normalizePairs(headers);

  const unsubscribeHeaders = [];
  const postHeaders = [];
  const dkimHeaders = [];
  for (const { name, value } of pairs) {
    if (name.toLowerCase() === UNSUBSCRIBE_NAME.toLowerCase()) {
      unsubscribeHeaders.push(value);
      continue;
    }
    if (name.toLowerCase() === POST_NAME.toLowerCase()) {
      postHeaders.push(value);
      continue;
    }
    if (name.toLowerCase() === DKIM_NAME.toLowerCase()) {
      dkimHeaders.push(value);
    }
  }

  const report = new DeliverabilityReport();
  const uris = [];
  const hasUnsubscribe = unsubscribeHeaders.length > 0;
  const hasPost = postHeaders.length > 0;

  if (kind === MessageKind.Transactional && !hasUnsubscribe && !hasPost) {
    return new UnsubscribeResult(uris, false, report.findings);
  }

  if (unsubscribeHeaders.length > 1) {
    report.add(
      finding(
        "unsub.duplicate-header",
        DeliverabilitySeverity.Error,
        `The message has ${unsubscribeHeaders.length} List-Unsubscribe headers, and RFC 2369 allows one, so a mail client cannot tell which to use.`,
        unsubscribeHeaders.join(" | "),
        RFC_2369,
      ),
    );
  }

  if (!hasUnsubscribe) {
    if (kind === MessageKind.Marketing) {
      report.add(
        finding(
          "unsub.missing",
          DeliverabilitySeverity.Error,
          "The marketing message has no List-Unsubscribe header, so a reader has no way to opt out.",
          "no List-Unsubscribe header",
          RFC_2369,
        ),
      );
    } else if (hasPost) {
      report.add(
        finding(
          "unsub.no-https",
          DeliverabilitySeverity.Error,
          "The message has a List-Unsubscribe-Post header but no List-Unsubscribe header with an https URI.",
          "no List-Unsubscribe header",
          RFC_8058_POST,
        ),
      );
    }
  } else {
    for (const value of unsubscribeHeaders) {
      parseUris(value, uris, report);
    }

    const httpsUris = [];
    const httpUris = [];
    for (const uri of uris) {
      if (uri.toLowerCase().startsWith("https:")) {
        httpsUris.push(uri);
        continue;
      }
      if (uri.toLowerCase().startsWith("http:")) {
        httpUris.push(uri);
      }
    }

    if (httpsUris.length === 0) {
      report.add(
        finding(
          "unsub.no-https",
          DeliverabilitySeverity.Error,
          "The List-Unsubscribe header has no https URI, so a mail client cannot offer one-click unsubscribe.",
          evidenceOf(uris, unsubscribeHeaders),
          RFC_8058_POST,
        ),
      );
    }
    if (httpUris.length > 0) {
      report.add(
        finding(
          "unsub.http-uri",
          DeliverabilitySeverity.Warning,
          "The List-Unsubscribe header uses http, which is not secure; use https.",
          httpUris.join(", "),
          RFC_8058_POST,
        ),
      );
    }
    if (httpsUris.length > 1) {
      report.add(
        finding(
          "unsub.multiple-https",
          DeliverabilitySeverity.Info,
          `The List-Unsubscribe header offers ${httpsUris.length} https URIs; a mail client takes the first, so keep one.`,
          httpsUris.join(", "),
          RFC_8058_POST,
        ),
      );
    }
  }

  if (hasPost) {
    for (const value of postHeaders) {
      const trimmed = value.trim();
      if (trimmed === POST_TOKEN) {
        continue;
      }
      report.add(
        finding(
          "unsub.post-value",
          DeliverabilitySeverity.Error,
          `The List-Unsubscribe-Post value is not the exact token RFC 8058 requires (${POST_TOKEN}); the token is case-sensitive.`,
          trimmed.length === 0 ? "(empty value)" : trimmed,
          RFC_8058_POST,
        ),
      );
      break;
    }
  } else if (kind === MessageKind.Marketing) {
    report.add(
      finding(
        "unsub.no-post-header",
        DeliverabilitySeverity.Error,
        "The marketing message has no List-Unsubscribe-Post header, so a mail client cannot unsubscribe in one click.",
        "no List-Unsubscribe-Post header",
        RFC_8058_POST,
      ),
    );
  }

  const covering = dkimHeaders.some((signature) => coversUnsubscribeHeaders(signature));

  if (covering) {
    report.add(
      finding(
        "unsub.signature-not-verified",
        DeliverabilitySeverity.Info,
        "A DKIM-Signature header lists both List-Unsubscribe headers in its h= tag; the signature itself is not verified here.",
        "h= lists list-unsubscribe and list-unsubscribe-post",
        RFC_8058_SIGNATURE,
      ),
    );
  } else if (dkimHeaders.length === 0) {
    if (kind === MessageKind.Marketing) {
      report.add(
        finding(
          "unsub.no-dkim-signature",
          DeliverabilitySeverity.Error,
          "The marketing message has no DKIM-Signature header, so neither unsubscribe header is signed.",
          "no DKIM-Signature header",
          RFC_8058_SIGNATURE,
        ),
      );
    } else {
      report.add(notSigned(dkimHeaders, kind));
    }
  } else {
    report.add(notSigned(dkimHeaders, kind));
  }

  const ready = kind === MessageKind.Marketing && report.errorCount === 0;
  return new UnsubscribeResult(uris, ready, report.findings);
}

/**
 * Splits a raw header block into name and value pairs, unfolding folded lines per RFC 5322 section 2.2.3 and stopping
 * at the first empty line, so a message body is never read as headers. Names and values are trimmed; duplicates are
 * kept in order.
 *
 * @param {string} raw The header block text, with CRLF or LF line endings.
 * @returns {Array<{name: string, value: string}>} The headers in order.
 * @throws {TypeError} A line is not a header, or the block starts with a continuation line.
 */
function parseHeaders(raw) {
  const headers = [];
  let name = null;
  let value = "";

  for (let line of raw.split("\n")) {
    if (line.endsWith("\r")) {
      line = line.slice(0, -1);
    }
    if (line.length === 0) {
      break;
    }

    if (line[0] === " " || line[0] === "\t") {
      if (name === null) {
        throw new TypeError("A header block cannot start with a continuation line.");
      }
      value += ` ${line.trim()}`;
      continue;
    }

    if (name !== null) {
      headers.push({ name, value: value.trim() });
      value = "";
    }

    const colon = line.indexOf(":");
    if (colon <= 0) {
      throw new TypeError(`The header block has a line that is not a header: ${line}`);
    }
    name = line.slice(0, colon).trim();
    if (name.length === 0) {
      throw new TypeError("The header block has a header with no name.");
    }
    value += line.slice(colon + 1).trim();
  }

  if (name !== null) {
    headers.push({ name, value: value.trim() });
  }
  return headers;
}

/**
 * Reads a list of header pairs, accepting `{name, value}` objects and `[name, value]` arrays.
 *
 * @param {Array<object|Array<string>>} headers The headers in message order.
 * @returns {Array<{name: string, value: string}>} The headers as name and value pairs.
 * @throws {TypeError} An entry is not a pair, or a name or value is not a string.
 */
function normalizePairs(headers) {
  return headers.map((entry) => {
    const name = Array.isArray(entry) ? entry[0] : entry === null || typeof entry !== "object" ? undefined : entry.name;
    const value = Array.isArray(entry) ? entry[1] : entry === null || typeof entry !== "object" ? undefined : entry.value;

    if (typeof name !== "string" || name.trim() === "") {
      throw new TypeError("A header name must be a non-empty string.");
    }
    if (typeof value !== "string") {
      throw new TypeError("A header value must be a string.");
    }
    return { name, value };
  });
}

/**
 * Parses the `<URI>` entries of one `List-Unsubscribe` value.
 *
 * @param {string} value The header value.
 * @param {string[]} uris The list the URIs are added to.
 * @param {DeliverabilityReport} report The report a syntax error is added to.
 * @returns {void}
 */
function parseUris(value, uris, report) {
  let i = 0;
  while (i < value.length) {
    const c = value[i];
    if (c === " " || c === "\t" || c === ",") {
      i++;
      continue;
    }
    if (c !== "<") {
      report.add(syntax(value));
      return;
    }

    const close = value.indexOf(">", i + 1);
    if (close < 0) {
      report.add(syntax(value));
      return;
    }
    const uri = value.slice(i + 1, close).trim();
    if (uri.length === 0) {
      report.add(syntax(value));
      return;
    }
    uris.push(uri);
    i = close + 1;
  }
}

/**
 * Builds the syntax finding for text that is not an angle-bracketed URI.
 *
 * @param {string} value The header value.
 * @returns {DeliverabilityFinding} The error finding.
 */
function syntax(value) {
  return finding(
    "unsub.syntax",
    DeliverabilitySeverity.Error,
    "The List-Unsubscribe header has text outside its angle brackets; RFC 2369 lists <URI> entries separated by commas.",
    value.trim(),
    RFC_2369,
  );
}

/**
 * Builds the finding for a signature that does not cover both unsubscribe headers.
 *
 * @param {string[]} dkimHeaders The DKIM-Signature headers present.
 * @param {"marketing"|"transactional"} kind Marketing (error) or transactional (warning).
 * @returns {DeliverabilityFinding} The finding.
 */
function notSigned(dkimHeaders, kind) {
  const severity = kind === MessageKind.Marketing ? DeliverabilitySeverity.Error : DeliverabilitySeverity.Warning;
  let evidence = "no DKIM-Signature header";
  if (dkimHeaders.length > 0) {
    evidence = dkimHeaders[0];
  }
  return finding(
    "unsub.not-signed",
    severity,
    "No DKIM-Signature header lists both List-Unsubscribe headers in its h= tag, so a mail client cannot trust that the unsubscribe link came from the sender.",
    evidence,
    RFC_8058_SIGNATURE,
  );
}

/**
 * Tells whether one signature lists both unsubscribe headers in its `h=` tag.
 *
 * @param {string} signature The DKIM-Signature value.
 * @returns {boolean} True when the `h=` tag names both headers.
 */
function coversUnsubscribeHeaders(signature) {
  for (const rawTag of signature.split(";")) {
    const tag = rawTag.trim();
    const equals = tag.indexOf("=");
    if (equals <= 0) {
      continue;
    }
    // RFC 6376 section 3.2 allows folding whitespace around the '=', so "h =" names the same tag as "h=".
    if (tag.slice(0, equals).trim().toLowerCase() !== "h") {
      continue;
    }

    let unsubscribe = false;
    let post = false;
    for (const rawName of tag.slice(equals + 1).split(":")) {
      const name = rawName.trim().toLowerCase();
      if (name === "list-unsubscribe") {
        unsubscribe = true;
        continue;
      }
      if (name === "list-unsubscribe-post") {
        post = true;
      }
    }
    if (unsubscribe && post) {
      return true;
    }
  }
  return false;
}

/**
 * Gives the evidence for a finding about the URIs.
 *
 * @param {string[]} uris The URIs parsed so far.
 * @param {string[]} headers The raw List-Unsubscribe values.
 * @returns {string} The URIs, or the raw values when none parsed.
 */
function evidenceOf(uris, headers) {
  if (uris.length > 0) {
    return uris.join(", ");
  }
  return headers.join(" | ");
}

/**
 * Builds a finding whose documentation is an RFC section.
 *
 * @param {string} code The stable dotted code.
 * @param {"info"|"warning"|"error"} severity How much it matters.
 * @param {string} message The explanation.
 * @param {string} evidence The header or value it is about.
 * @param {string} docUrl The absolute RFC URL.
 * @returns {DeliverabilityFinding} The finding.
 */
function finding(code, severity, message, evidence, docUrl) {
  return new DeliverabilityFinding(code, severity, message, evidence, docUrl);
}
