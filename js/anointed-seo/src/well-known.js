// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { SeoFinding, SeoReport, SeoSeverity } from "./severity.js";
import { logWarning } from "./log.js";

/**
 * The fixed paths and content types of the discovery files this kit builds, matching
 * AnointedAutomation.SEO.WellKnown.WellKnownPaths. Each is registered in the IANA well-known-uris registry:
 * security.txt by RFC 9116 (permanent, IETF), change-password by the W3C "A Well-Known URL for Changing Passwords"
 * (provisional, W3C) and api-catalog by RFC 9727 (permanent, IETF).
 */
/**
 * The directory every discovery file sits in, so each path is written in one place and a path cannot drift from the
 * others.
 */
const WELL_KNOWN_PREFIX = "/.well-known/";

export const WellKnownPaths = Object.freeze({
  /** The path of the security contact file (RFC 9116 section 3). */
  securityTxt: WELL_KNOWN_PREFIX + "security.txt",
  /** The media type to serve security.txt with (RFC 9116 section 3). */
  securityTxtContentType: "text/plain; charset=utf-8",
  /** The path a client calls to change the password (W3C, provisional). */
  changePassword: WELL_KNOWN_PREFIX + "change-password",
  /** The path of the API catalog (RFC 9727 section 3). */
  apiCatalog: WELL_KNOWN_PREFIX + "api-catalog",
  /**
   * The media type to serve the API catalog with, including the profile parameter RFC 9727 section 3 asks for, so the
   * serving layer can pass it as the Content-Type header unchanged.
   */
  apiCatalogContentType: 'application/linkset+json; profile="https://www.rfc-editor.org/info/rfc9727"',
});

const LANGUAGE_TAG = /^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})*$/;
const DAY_MS = 24 * 60 * 60 * 1000;
const RFC3339 = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2}):(\d{2})(?:\.(\d{1,7}))?(Z|[+-]\d{2}:\d{2})$/;

function isHttps(value) {
  return value.toLowerCase().startsWith("https://");
}

function isContact(value) {
  return /^(mailto:|tel:|https:\/\/)/i.test(value);
}

function requireText(value, message) {
  if (typeof value !== "string" || value.trim() === "") {
    throw new TypeError(message);
  }
}

/**
 * Fluent builder for /.well-known/security.txt, the security contact file of RFC 9116. It fails fast: a file without a
 * Contact or without exactly one Expires is refused at build(), and a value that breaks the field's rule is refused at
 * the call that receives it. The output uses LF line endings with a trailing LF, which RFC 9116 section 2.2 allows.
 *
 * Serving rules (RFC 9116 section 3): serve at WellKnownPaths.securityTxt over https with
 * WellKnownPaths.securityTxtContentType; the RFC also allows a copy at /security.txt. Signing (OpenPGP clearsign) is not
 * generated here: sign the text after toText(), or pass a signed file through SecurityTxt.validate(text, now).
 */
export class SecurityTxtBuilder {
  constructor() {
    this.contacts = [];
    this.encryptions = [];
    this.acknowledgments = [];
    this.canonicals = [];
    this.policies = [];
    this.hirings = [];
    this.comments = [];
    this.preferredLanguages = null;
    this.expires = null;
  }

  /**
   * Adds a Contact line (RFC 9116 section 2.5.1), in order of preference.
   * @param {string} uri A mailto:, tel: or https:// URI.
   * @returns {SecurityTxtBuilder} This builder, so calls chain.
   */
  addContact(uri) {
    requireText(uri, "A Contact needs a URI.");
    if (!isContact(uri)) {
      throw new TypeError("A Contact must be a mailto, tel or https URI, so a researcher can reach it safely: " + uri);
    }
    this.contacts.push(uri);
    return this;
  }

  /**
   * Sets the one Expires date-time (RFC 9116 section 2.5.5), written in UTC.
   * @param {Date} expires When the file stops being valid.
   * @returns {SecurityTxtBuilder} This builder, so calls chain.
   */
  withExpires(expires) {
    if (!(expires instanceof Date) || Number.isNaN(expires.getTime())) {
      throw new TypeError("Expires needs a valid Date.");
    }
    if (this.expires !== null) {
      throw new Error("Expires appears exactly once in a security.txt file.");
    }
    this.expires = expires;
    return this;
  }

  /** Adds an Encryption line (RFC 9116 section 2.5.2): a URI to a key, never the key itself. */
  addEncryption(uri) {
    this.encryptions.push(requireHttps(uri, "Encryption"));
    return this;
  }

  /** Adds an Acknowledgments line (RFC 9116 section 2.5.3). */
  addAcknowledgments(uri) {
    this.acknowledgments.push(requireHttps(uri, "Acknowledgments"));
    return this;
  }

  /** Adds a Canonical line (RFC 9116 section 2.5.4): the https URI where this file is served. */
  addCanonical(uri) {
    this.canonicals.push(requireHttps(uri, "Canonical"));
    return this;
  }

  /** Adds a Policy line (RFC 9116 section 2.5.6). */
  addPolicy(uri) {
    this.policies.push(requireHttps(uri, "Policy"));
    return this;
  }

  /** Adds a Hiring line (RFC 9116 section 2.5.7). */
  addHiring(uri) {
    this.hirings.push(requireHttps(uri, "Hiring"));
    return this;
  }

  /**
   * Sets the one Preferred-Languages line (RFC 9116 section 2.5.8): a comma separated list of RFC 5646 tags.
   * @param {...string} tags The language tags, in order of preference. At least one.
   * @returns {SecurityTxtBuilder} This builder, so calls chain.
   */
  withPreferredLanguages(...tags) {
    if (tags.length === 0) {
      throw new TypeError("Preferred-Languages needs at least one language tag.");
    }
    for (const tag of tags) {
      if (typeof tag !== "string" || !LANGUAGE_TAG.test(tag)) {
        throw new TypeError(`A Preferred-Languages tag must be an RFC 5646 tag such as en or fr-CA, but it is '${tag}'.`);
      }
    }
    if (this.preferredLanguages !== null) {
      throw new Error("Preferred-Languages appears once in a security.txt file.");
    }
    this.preferredLanguages = tags.slice();
    return this;
  }

  /** Adds a comment line (RFC 9116 section 2.4), written above the fields with a leading #. */
  addComment(text) {
    requireText(text, "A comment needs text.");
    if (text.includes("\n") || text.includes("\r")) {
      throw new TypeError("A comment is one line, so it cannot contain a line break.");
    }
    this.comments.push(text);
    return this;
  }

  /**
   * Builds the file. RFC 9116 section 2.5.1 requires a Contact and section 2.5.5 requires exactly one Expires.
   * @returns {SecurityTxt} The file, ready for toText().
   */
  build() {
    if (this.contacts.length === 0) {
      throw new Error("A security.txt file needs at least one Contact (RFC 9116 section 2.5.1).");
    }
    if (this.expires === null) {
      throw new Error("A security.txt file needs exactly one Expires (RFC 9116 section 2.5.5).");
    }
    return new SecurityTxt({
      contacts: this.contacts,
      expires: this.expires,
      encryptions: this.encryptions,
      acknowledgments: this.acknowledgments,
      preferredLanguages: this.preferredLanguages,
      canonicals: this.canonicals,
      policies: this.policies,
      hirings: this.hirings,
      comments: this.comments,
    });
  }
}

function requireHttps(uri, field) {
  requireText(uri, `A ${field} needs a URI.`);
  if (!isHttps(uri)) {
    throw new TypeError(`A ${field} must be an https URI: ${uri}`);
  }
  return uri;
}

/**
 * A /.well-known/security.txt file (RFC 9116), built by SecurityTxtBuilder. Field names and rules come from RFC 9116
 * sections 2.4 and 2.5.
 */
export class SecurityTxt {
  constructor(fields) {
    this.contacts = Object.freeze(fields.contacts.slice());
    this.expires = fields.expires;
    this.encryptions = Object.freeze(fields.encryptions.slice());
    this.acknowledgments = Object.freeze(fields.acknowledgments.slice());
    this.preferredLanguages = Object.freeze(fields.preferredLanguages ? fields.preferredLanguages.slice() : []);
    this.canonicals = Object.freeze(fields.canonicals.slice());
    this.policies = Object.freeze(fields.policies.slice());
    this.hirings = Object.freeze(fields.hirings.slice());
    this.comments = Object.freeze(fields.comments.slice());
  }

  /**
   * Renders the file: comments first, then Contact, Expires, Encryption, Acknowledgments, Preferred-Languages,
   * Canonical, Policy and Hiring, one "Field: value" per line, LF line endings and a trailing LF.
   * @returns {string} The file text.
   */
  toText() {
    let text = "";
    for (const comment of this.comments) {
      text += `# ${comment}\n`;
    }
    for (const contact of this.contacts) {
      text += `Contact: ${contact}\n`;
    }
    text += `Expires: ${this.expires.toISOString()}\n`;
    for (const uri of this.encryptions) {
      text += `Encryption: ${uri}\n`;
    }
    for (const uri of this.acknowledgments) {
      text += `Acknowledgments: ${uri}\n`;
    }
    if (this.preferredLanguages.length > 0) {
      text += `Preferred-Languages: ${this.preferredLanguages.join(", ")}\n`;
    }
    for (const uri of this.canonicals) {
      text += `Canonical: ${uri}\n`;
    }
    for (const uri of this.policies) {
      text += `Policy: ${uri}\n`;
    }
    for (const uri of this.hirings) {
      text += `Hiring: ${uri}\n`;
    }
    return text;
  }

  /**
   * Checks this file against RFC 9116, using the text it would serve.
   * @param {Date} now The moment to judge Expires against.
   * @returns {SeoReport} The findings as a report.
   */
  validate(now) {
    return SecurityTxt.validate(this.toText(), now);
  }

  /**
   * Checks a security.txt file, for example one read from a site. It never throws: every problem is a finding with a
   * stable code. Field names are compared without regard to case, and unknown fields are ignored, as RFC 9116 section
   * 2.4 asks of a parser.
   * @param {string} text The file text, with LF or CRLF line endings.
   * @param {Date} now The moment to judge Expires against.
   * @returns {SeoReport} The findings as a report.
   */
  static validate(text, now) {
    if (typeof text !== "string") {
      throw new TypeError("validate() takes the file text.");
    }
    if (!(now instanceof Date) || Number.isNaN(now.getTime())) {
      throw new TypeError("validate() takes the moment to judge Expires against.");
    }

    const report = new SeoReport();
    const page = WellKnownPaths.securityTxt;
    let contactCount = 0;
    const expiresValues = [];
    let preferredLanguagesCount = 0;

    for (const rawLine of text.split("\n")) {
      const line = rawLine.endsWith("\r") ? rawLine.slice(0, -1) : rawLine;
      const trimmed = line.trim();
      if (trimmed === "" || trimmed.startsWith("#")) {
        continue;
      }
      const colon = trimmed.indexOf(":");
      if (colon <= 0) {
        continue;
      }
      const name = trimmed.slice(0, colon).trim();
      const value = trimmed.slice(colon + 1).trim();
      const field = name.toLowerCase();
      if (field === "contact") {
        contactCount += 1;
        if (!isContact(value)) {
          report.add(insecureUri("Contact", value, page));
        }
      } else if (field === "expires") {
        expiresValues.push(value);
      } else if (field === "preferred-languages") {
        preferredLanguagesCount += 1;
      } else if (field === "encryption") {
        if (!isHttps(value)) {
          report.add(insecureUri("Encryption", value, page));
        }
      } else if (field === "acknowledgments") {
        if (!isHttps(value)) {
          report.add(insecureUri("Acknowledgments", value, page));
        }
      } else if (field === "canonical") {
        if (!isHttps(value)) {
          report.add(insecureUri("Canonical", value, page));
        }
      } else if (field === "policy") {
        if (!isHttps(value)) {
          report.add(insecureUri("Policy", value, page));
        }
      } else if (field === "hiring") {
        if (!isHttps(value)) {
          report.add(insecureUri("Hiring", value, page));
        }
      }
    }

    if (contactCount === 0) {
      report.add(new SeoFinding(
        "wellknown.security.missing-contact",
        SeoSeverity.Error,
        "A security.txt file needs at least one Contact (RFC 9116 section 2.5.1).",
        page,
      ));
    }

    if (expiresValues.length === 0) {
      report.add(new SeoFinding(
        "wellknown.security.missing-expires",
        SeoSeverity.Error,
        "A security.txt file needs exactly one Expires (RFC 9116 section 2.5.5).",
        page,
      ));
    } else if (expiresValues.length > 1) {
      report.add(new SeoFinding(
        "wellknown.security.duplicate-expires",
        SeoSeverity.Error,
        `Expires appears ${expiresValues.length} times, and RFC 9116 section 2.5.5 allows it once.`,
        page,
      ));
    } else {
      checkExpires(report, expiresValues[0], now, page);
    }

    if (preferredLanguagesCount > 1) {
      report.add(new SeoFinding(
        "wellknown.security.duplicate-preferred-languages",
        SeoSeverity.Error,
        `Preferred-Languages appears ${preferredLanguagesCount} times, and RFC 9116 section 2.5.8 allows it once.`,
        page,
      ));
    }

    return report;
  }
}

/**
 * Days in one month of a year, so a strict RFC 3339 date such as 2027-02-30 is refused in both kits.
 * @param {number} year The full year.
 * @param {number} month The month, 1 to 12.
 * @returns {number} The number of days in that month.
 */
function daysInMonth(year, month) {
  if (month === 2) {
    const leap = year % 4 === 0 && (year % 100 !== 0 || year % 400 === 0);
    return leap ? 29 : 28;
  }
  return [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31][month - 1];
}

/**
 * Reads an Expires value strictly as RFC 3339 with an offset or Z, so a value with no offset never parses against
 * the host time zone. The accepted set matches the .NET kit's TryParseExact check.
 * @param {string} value The Expires text.
 * @returns {number} The epoch milliseconds, or NaN when the value is not strict RFC 3339 with an offset.
 */
function parseRfc3339(value) {
  const match = RFC3339.exec(value);
  if (match === null) {
    return NaN;
  }
  const year = Number(match[1]);
  const month = Number(match[2]);
  const day = Number(match[3]);
  const hour = Number(match[4]);
  const minute = Number(match[5]);
  const second = Number(match[6]);
  const fraction = match[7] || "";
  const zone = match[8];
  if (year < 1 || month < 1 || month > 12 || day < 1 || day > daysInMonth(year, month)) {
    return NaN;
  }
  if (hour > 23 || minute > 59 || second > 59) {
    return NaN;
  }
  let offsetMinutes = 0;
  if (zone !== "Z") {
    const offsetHours = Number(zone.slice(1, 3));
    const offsetMins = Number(zone.slice(4, 6));
    if (offsetMins > 59) {
      return NaN;
    }
    offsetMinutes = offsetHours * 60 + offsetMins;
    if (offsetMinutes > 14 * 60) {
      return NaN;
    }
    if (zone[0] === "-") {
      offsetMinutes = -offsetMinutes;
    }
  }
  const ms = Number((fraction + "000").slice(0, 3));
  const date = new Date(0);
  date.setUTCFullYear(year, month - 1, day);
  date.setUTCHours(hour, minute, second, ms);
  return date.getTime() - offsetMinutes * 60 * 1000;
}

function checkExpires(report, value, now, page) {
  const time = parseRfc3339(value);
  if (Number.isNaN(time)) {
    report.add(new SeoFinding(
      "wellknown.security.expires-unparseable",
      SeoSeverity.Error,
      `Expires must be an RFC 3339 date-time such as 2027-01-01T00:00:00Z, but it is '${value}'.`,
      page,
    ));
    return;
  }
  if (time <= now.getTime()) {
    report.add(new SeoFinding(
      "wellknown.security.expired",
      SeoSeverity.Error,
      `Expires is in the past, so the file is no longer valid: ${value}.`,
      page,
    ));
  } else if (time > now.getTime() + 365 * DAY_MS) {
    report.add(new SeoFinding(
      "wellknown.security.expires-too-far",
      SeoSeverity.Warning,
      `Expires is more than a year ahead, and RFC 9116 section 2.5.5 recommends under a year: ${value}.`,
      page,
    ));
  }
}

function insecureUri(field, value, page) {
  return new SeoFinding(
    "wellknown.security.insecure-uri",
    SeoSeverity.Error,
    `A ${field} must be https, or a Contact may be mailto or tel, but it is '${value}'.`,
    page,
  );
}

/**
 * The answer to a call on /.well-known/change-password: the status and the Location of the real change-password page.
 * The W3C "A Well-Known URL for Changing Passwords" specification (provisional in the IANA registry, W3C, 2023-03-13)
 * says in its "Server integration" section that a site "should redirect" the user to the real page with 302, 303 or 307.
 *
 * This type is a description, not a RedirectRule: RedirectRule carries only the permanent 301 and 308, and the
 * specification asks for a temporary answer here. Serve it from your own handler at WellKnownPaths.changePassword.
 */
export class ChangePasswordRedirect {
  /**
   * @param {string} target The real change-password page: an absolute https URL or a site-relative path starting with one slash.
   * @param {number} statusCode 302, 303 or 307. There is no default, because the specification asks the server to choose.
   */
  constructor(target, statusCode) {
    const allowed = Object.freeze([302, 303, 307]);
    if (typeof target !== "string") {
      throw new TypeError("A change-password redirect needs a target.");
    }
    if (target.trim() === "") {
      throw new TypeError("A change-password redirect needs a target.");
    }
    if (!allowed.includes(statusCode)) {
      throw new TypeError(`The W3C change-password specification allows 302, 303 or 307, not ${statusCode}.`);
    }
    if (target.startsWith("//") || target.startsWith("\\\\")) {
      throw new TypeError(`A target must be an https URL or a site path, not a protocol relative address: ${target}`);
    }
    const absolute = isHttps(target);
    const siteRelative = !absolute && target.startsWith("/");
    if (!absolute && !siteRelative) {
      throw new TypeError(`A target must be an absolute https URL or a site path starting with one slash: ${target}`);
    }
    if (isSelfTarget(target)) {
      throw new TypeError(
        "The well-known path cannot point at itself, in any of its forms; point it at the real change-password page.",
      );
    }
    this.path = WellKnownPaths.changePassword;
    this.location = target;
    this.statusCode = statusCode;
  }
}

/**
 * Fluent builder for /.well-known/api-catalog, the API catalog of RFC 9727, written as a Linkset document in the JSON
 * form of RFC 9264. Every entry is an anchor (the API) with an item member that links to it, and the optional
 * service-desc, service-doc and status members that RFC 9727 section 4 names.
 *
 * Serving rules (RFC 9727 section 3): serve at WellKnownPaths.apiCatalog over TLS with
 * WellKnownPaths.apiCatalogContentType, which carries the profile parameter the RFC asks for. The RFC also allows a
 * redirect from another location to this one.
 */
export class ApiCatalogBuilder {
  constructor() {
    this.entries = [];
  }

  /**
   * Adds one API to the catalog (RFC 9727 section 4).
   * @param {string} anchor The API root, an absolute https URL.
   * @param {string|null} [serviceDesc] An https URL to the API description, for example an OpenAPI document.
   * @param {string|null} [serviceDoc] An https URL to human documentation.
   * @param {string|null} [status] An https URL to the service status page.
   * @returns {ApiCatalogBuilder} This builder, so calls chain.
   */
  addApi(anchor, serviceDesc, serviceDoc, status) {
    this.entries.push({
      anchor: requireHttps(anchor, "anchor"),
      serviceDesc: serviceDesc == null ? null : requireHttps(serviceDesc, "service-desc"),
      serviceDoc: serviceDoc == null ? null : requireHttps(serviceDoc, "service-doc"),
      status: status == null ? null : requireHttps(status, "status"),
    });
    return this;
  }

  /**
   * Builds the catalog. RFC 9727 section 4 wants hyperlinks to the API endpoints, so a catalog without an API is
   * refused rather than served empty.
   * @returns {ApiCatalog} The catalog, ready for toJson().
   */
  build() {
    if (this.entries.length === 0) {
      throw new Error("An api-catalog needs at least one API (RFC 9727 section 4).");
    }
    return new ApiCatalog(this.entries);
  }
}

/**
 * A /.well-known/api-catalog Linkset document (RFC 9727 section 4, RFC 9264 JSON form), built by ApiCatalogBuilder.
 */
export class ApiCatalog {
  constructor(entries) {
    this.entries = entries.map((entry) => Object.freeze({ ...entry }));
  }

  /** Number of APIs in the catalog. */
  get count() {
    return this.entries.length;
  }

  /** The anchors of the catalog, in order. */
  get anchors() {
    return this.entries.map((entry) => entry.anchor);
  }

  /**
   * Renders the Linkset JSON: one linkset entry per API, with anchor and item always, then service-desc, service-doc
   * and status when they were given, and no whitespace.
   * @returns {string} The JSON document.
   */
  toJson() {
    const linkset = this.entries.map((entry) => {
      const link = { anchor: entry.anchor, item: hrefArray(entry.anchor) };
      if (entry.serviceDesc !== null) {
        link["service-desc"] = hrefArray(entry.serviceDesc);
      }
      if (entry.serviceDoc !== null) {
        link["service-doc"] = hrefArray(entry.serviceDoc);
      }
      if (entry.status !== null) {
        link.status = hrefArray(entry.status);
      }
      return link;
    });
    return JSON.stringify({ linkset });
  }

  /**
   * Checks a served api-catalog document: it must be JSON, hold a linkset array, hold at least one API and use https
   * for every link. It never throws.
   * @param {string} json The document text.
   * @returns {SeoReport} The findings as a report.
   */
  static validate(json) {
    if (typeof json !== "string") {
      throw new TypeError("validate() takes the document text.");
    }
    const report = new SeoReport();
    const page = WellKnownPaths.apiCatalog;
    let document;
    try {
      document = JSON.parse(json);
    } catch (error) {
      logWarning("wellknown.ApiCatalog.validate", "The api-catalog document is not valid JSON, so it is reported as a finding.", error);
      report.add(new SeoFinding(
        "wellknown.api-catalog.invalid-json",
        SeoSeverity.Error,
        `The api-catalog is not valid JSON: ${error.message}`,
        page,
      ));
      return report;
    }
    if (document === null || typeof document !== "object" || !Array.isArray(document.linkset)) {
      report.add(new SeoFinding(
        "wellknown.api-catalog.missing-linkset",
        SeoSeverity.Error,
        "An api-catalog needs a linkset array (RFC 9727 section 4).",
        page,
      ));
      return report;
    }
    if (document.linkset.length === 0) {
      report.add(new SeoFinding(
        "wellknown.api-catalog.empty",
        SeoSeverity.Error,
        "An api-catalog needs at least one API (RFC 9727 section 4).",
        page,
      ));
      return report;
    }
    for (const link of document.linkset) {
      if (link === null || typeof link !== "object") {
        continue;
      }
      if (typeof link.anchor === "string" && !isHttps(link.anchor)) {
        report.add(insecureHref("anchor", link.anchor, page));
      }
      for (const member of ["item", "service-desc", "service-doc", "status"]) {
        const links = link[member];
        if (!Array.isArray(links)) {
          continue;
        }
        for (const entry of links) {
          if (entry !== null && typeof entry === "object" && typeof entry.href === "string" && !isHttps(entry.href)) {
            report.add(insecureHref(member, entry.href, page));
          }
        }
      }
    }
    return report;
  }
}

function hrefArray(href) {
  return [{ href }];
}

/**
 * Tells whether a target names this well-known URL itself. The W3C specification says the well-known URL must not host
 * the page, so the exact path, the same path with a trailing slash or a query, and an absolute https URL whose path is
 * that path are all refused.
 * @param {string} target The target, already checked as an https URL or a site path.
 * @returns {boolean} True when the target resolves to the well-known path.
 */
function isSelfTarget(target) {
  let path;
  if (isHttps(target)) {
    if (!URL.canParse(target)) {
      throw new TypeError(`A target must be an absolute https URL or a site path starting with one slash: ${target}`);
    }
    path = new URL(target).pathname;
  } else {
    path = target;
  }
  const cut = path.search(/[?#]/);
  if (cut >= 0) {
    path = path.slice(0, cut);
  }
  while (path.endsWith("/")) {
    path = path.slice(0, -1);
  }
  return path === WellKnownPaths.changePassword;
}

function insecureHref(member, value, page) {
  return new SeoFinding(
    "wellknown.api-catalog.insecure-href",
    SeoSeverity.Error,
    `An api-catalog ${member} href must be https, but it is '${value}'.`,
    page,
  );
}
