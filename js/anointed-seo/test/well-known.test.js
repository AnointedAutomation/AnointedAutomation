// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync, readdirSync } from "node:fs";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import test from "node:test";

import { ApiCatalog, ApiCatalogBuilder, ChangePasswordRedirect, SecurityTxt, SecurityTxtBuilder, WellKnownPaths } from "../src/well-known.js";
import { resetLogger, setLogger } from "../src/log.js";
import { SeoSeverity } from "../src/severity.js";

const fixedNow = new Date("2026-12-12T00:00:00Z");
const goldenDir = fileURLToPath(new URL("./well-known-golden/", import.meta.url));
const dotnetDir = fileURLToPath(new URL("../../../dotnet/AnointedAutomation.SEO/WellKnown/", import.meta.url));

/** A valid file: one mailto Contact and the Expires the tests share. */
function minimal() {
  return new SecurityTxtBuilder().addContact("mailto:a@b.c").withExpires(new Date("2027-01-01T00:00:00Z"));
}

/** The builder the parity test and the round trip share: one API with every optional member, one with none. */
function parityApiCatalog() {
  return new ApiCatalogBuilder()
    .addApi(
      "https://api.anointed.example",
      "https://api.anointed.example/openapi.json",
      "https://api.anointed.example/docs",
      "https://status.anointed.example",
    )
    .addApi("https://api.anointed.example/v2");
}

/** Reads one committed golden file. */
function readGolden(name) {
  return readFileSync(join(goldenDir, name), "utf8");
}

/** Collects the wellknown.* finding codes a source text mentions. */
function findingCodes(text) {
  return new Set(text.match(/wellknown\.[a-z.-]+/g) || []);
}

test("SecurityTxt_Minimal_RendersContactAndExpires", () => {
  // Proves the file renders the RFC 9116 lines exactly, with the date-time in RFC 3339 UTC form and LF endings.
  assert.equal(minimal().build().toText(), "Contact: mailto:a@b.c\nExpires: 2027-01-01T00:00:00.000Z\n");
});

test("SecurityTxt_NoContact_BuildThrows", () => {
  // Proves a file without a Contact is refused when built, because RFC 9116 section 2.5.1 requires one.
  const builder = new SecurityTxtBuilder().withExpires(new Date("2027-01-01T00:00:00Z"));
  assert.throws(() => builder.build(), /Contact/);
});

test("SecurityTxt_NoExpires_BuildThrows", () => {
  // Proves a file without an Expires is refused when built, because RFC 9116 section 2.5.5 requires exactly one.
  const builder = new SecurityTxtBuilder().addContact("mailto:a@b.c");
  assert.throws(() => builder.build(), /Expires/);
});

test("SecurityTxt_ExpiresTwice_Throws", () => {
  // Proves Expires can be set once only, so the builder cannot break the exactly-one rule.
  const builder = minimal();
  assert.throws(() => builder.withExpires(new Date("2027-01-01T00:00:00Z")), /once/);
});

test("SecurityTxt_HttpContact_Throws", () => {
  // Proves a plain http Contact is refused at the call, because RFC 9116 section 2.5.1 allows only safe forms.
  const builder = new SecurityTxtBuilder();
  assert.throws(() => builder.addContact("http://example.com/contact"), TypeError);
});

test("SecurityTxt_MailtoTelHttps_Accepted", () => {
  // Proves mailto, tel and https Contacts are accepted and written in the order added, the order of preference.
  const text = new SecurityTxtBuilder()
    .addContact("tel:+15550100")
    .addContact("mailto:a@b.c")
    .addContact("https://example.com/report")
    .withExpires(new Date("2027-01-01T00:00:00Z"))
    .build()
    .toText();
  assert.deepEqual(text.split("\n").slice(0, 3), [
    "Contact: tel:+15550100",
    "Contact: mailto:a@b.c",
    "Contact: https://example.com/report",
  ]);
});

test("SecurityTxt_BadLanguageTag_Throws", () => {
  // Proves a Preferred-Languages tag that is not an RFC 5646 tag is refused.
  const builder = minimal();
  assert.throws(() => builder.withPreferredLanguages("en_US"), TypeError);
});

test("SecurityTxt_GoodLanguageTags_Rendered", () => {
  // Proves valid tags render as one comma separated line, as RFC 9116 section 2.5.8 states.
  const text = minimal().withPreferredLanguages("en", "fr-CA").build().toText();
  assert.ok(text.includes("Preferred-Languages: en, fr-CA\n"));
});

test("SecurityTxt_CommentWithNewline_Throws", () => {
  // Proves a comment with a line break is refused, because it would forge a field line for the parser.
  const builder = minimal();
  assert.throws(() => builder.addComment("first\nExpires: 1999-01-01T00:00:00Z"), TypeError);
});

test("SecurityTxt_Comment_RenderedFirst", () => {
  // Proves comments are written above the fields with a leading hash, as RFC 9116 section 2.4 defines.
  const text = minimal().addComment("Security policy").build().toText();
  assert.ok(text.startsWith("# Security policy\n"));
});

test("SecurityTxtValidate_Expired_ReportsError", () => {
  // Proves a file whose Expires is past is reported with the expired code, as RFC 9116 makes it invalid.
  const report = SecurityTxt.validate(minimal().build().toText(), new Date("2029-01-01T00:00:00Z"));
  assert.ok(report.findings.some((finding) => finding.code === "wellknown.security.expired"));
});

test("SecurityTxtValidate_TooFar_ReportsWarning", () => {
  // Proves an Expires over a year ahead is a warning, not an error, as RFC 9116 section 2.5.5 recommends under a year.
  const report = SecurityTxt.validate("Contact: mailto:a@b.c\nExpires: 2028-06-01T00:00:00Z\n", fixedNow);
  assert.ok(report.findings.some(
    (finding) => finding.code === "wellknown.security.expires-too-far" && finding.severity === SeoSeverity.Warning,
  ));
});

test("SecurityTxtValidate_DuplicateExpires_ReportsError", () => {
  // Proves Expires twice is an error, because RFC 9116 section 2.5.5 allows exactly one and a client cannot choose.
  const text = "Contact: mailto:a@b.c\nExpires: 2027-01-01T00:00:00Z\nExpires: 2028-01-01T00:00:00Z\n";
  const report = SecurityTxt.validate(text, fixedNow);
  assert.ok(report.findings.some((finding) => finding.code === "wellknown.security.duplicate-expires"));
});

test("SecurityTxtValidate_Unparseable_ReportsError", () => {
  // Proves an Expires a parser cannot read is an error, because a client cannot tell when the file stops being valid.
  const report = SecurityTxt.validate("Contact: mailto:a@b.c\nExpires: next year\n", fixedNow);
  assert.ok(report.findings.some((finding) => finding.code === "wellknown.security.expires-unparseable"));
});

test("SecurityTxtValidate_UnparseableNoOffset_ReportsError", () => {
  // Proves an Expires with no offset is unparseable, because RFC 3339 requires an offset or Z and local time would
  // make the result depend on the host time zone. Same parity case as the .NET kit.
  const report = SecurityTxt.validate("Contact: mailto:a@b.c\nExpires: 2027-01-01T00:00:00\n", fixedNow);
  assert.ok(report.findings.some((finding) => finding.code === "wellknown.security.expires-unparseable"));
});

test("SecurityTxtValidate_NumericOffset_Passes", () => {
  // Proves a numeric offset is accepted as RFC 3339, so a file written in a non-UTC zone stays valid.
  const report = SecurityTxt.validate("Contact: mailto:a@b.c\nExpires: 2027-01-01T00:00:00+02:00\n", fixedNow);
  assert.equal(report.passed, true);
  assert.deepEqual(report.findings, []);
});

test("SecurityTxtValidate_LenientForms_ReportError", () => {
  // Proves lenient non-RFC 3339 forms are refused, so both kits accept the same inputs.
  for (const value of ["2027-01-01", "01/02/2027", "2027-01-01T00:00:00+0200", "2027-02-30T00:00:00Z"]) {
    const report = SecurityTxt.validate(`Contact: mailto:a@b.c\nExpires: ${value}\n`, fixedNow);
    assert.ok(
      report.findings.some((finding) => finding.code === "wellknown.security.expires-unparseable"),
      `expected ${value} to be unparseable`,
    );
  }
});

test("SecurityTxtValidate_MissingContact_ReportsError", () => {
  // Proves a file without a Contact is reported, so an audit finds the gap the builder refuses to create.
  const report = SecurityTxt.validate("Expires: 2027-01-01T00:00:00Z\n", fixedNow);
  assert.ok(report.findings.some((finding) => finding.code === "wellknown.security.missing-contact"));
});

test("SecurityTxtValidate_InsecureUri_ReportsError", () => {
  // Proves a web URI that is not https is reported, because RFC 9116 lets a researcher reach it securely only.
  const report = SecurityTxt.validate("Contact: http://example.com/contact\nExpires: 2027-01-01T00:00:00Z\n", fixedNow);
  assert.ok(report.findings.some((finding) => finding.code === "wellknown.security.insecure-uri"));
});

test("SecurityTxtValidate_CrlfAndUnknownField_Passes", () => {
  // Proves CRLF endings and an unknown field pass, as RFC 9116 section 2.2 allows both and section 2.4 ignores unknown fields.
  const report = SecurityTxt.validate("Contact: mailto:a@b.c\r\nExpires: 2027-01-01T00:00:00Z\r\nX-Custom: ignored\r\n", fixedNow);
  assert.equal(report.passed, true);
  assert.deepEqual(report.findings, []);
});

test("ChangePassword_302_303_307_Accepted", () => {
  // Proves each status the W3C specification's "Server integration" section allows is accepted on the fixed path.
  for (const status of [302, 303, 307]) {
    const redirect = new ChangePasswordRedirect("/account/password", status);
    assert.equal(redirect.path, WellKnownPaths.changePassword);
    assert.equal(redirect.location, "/account/password");
    assert.equal(redirect.statusCode, status);
  }
});

test("ChangePassword_301And200_Throw", () => {
  // Proves a permanent 301 and a plain 200 are refused, because the specification asks for a temporary redirect.
  assert.throws(() => new ChangePasswordRedirect("/account/password", 301), TypeError);
  assert.throws(() => new ChangePasswordRedirect("/account/password", 200), TypeError);
});

test("ChangePassword_TargetIsWellKnown_Throws", () => {
  // Proves the well-known path cannot point at itself, which would never reach the real page.
  assert.throws(() => new ChangePasswordRedirect(WellKnownPaths.changePassword, 302), TypeError);
});

test("ChangePassword_SelfTargetInOtherForms_Throws", () => {
  // Proves every other form of the well-known URL is refused too: trailing slash, query and an absolute URL on its path.
  assert.throws(() => new ChangePasswordRedirect("/.well-known/change-password/", 302), TypeError);
  assert.throws(() => new ChangePasswordRedirect("/.well-known/change-password?next=/home", 302), TypeError);
  assert.throws(() => new ChangePasswordRedirect("https://example.com/.well-known/change-password", 302), TypeError);
  assert.throws(
    () => new ChangePasswordRedirect("https://example.com/.well-known/change-password/?from=email", 303),
    TypeError,
  );
});

test("ChangePassword_RelativeAndAbsoluteTargets_Accepted", () => {
  // Proves a site path and an absolute https URL are both accepted.
  assert.equal(new ChangePasswordRedirect("/account/password", 302).location, "/account/password");
  assert.equal(
    new ChangePasswordRedirect("https://accounts.example.com/password", 303).location,
    "https://accounts.example.com/password",
  );
});

test("ChangePassword_ProtocolRelativeTarget_Throws", () => {
  // Proves a protocol relative target is refused, because it would leave the site the well-known URL names.
  assert.throws(() => new ChangePasswordRedirect("//evil.example/password", 302), TypeError);
});

test("ApiCatalog_OneApi_MatchesGolden", () => {
  // Proves one API with no optional members renders the Linkset shape of RFC 9727 section 4.
  const catalog = new ApiCatalogBuilder().addApi("https://api.example.com").build();
  assert.equal(
    catalog.toJson(),
    '{"linkset":[{"anchor":"https://api.example.com","item":[{"href":"https://api.example.com"}]}]}',
  );
});

test("ApiCatalog_Empty_BuildThrows", () => {
  // Proves an empty catalog is refused when built, because RFC 9727 section 4 wants links to API endpoints.
  assert.throws(() => new ApiCatalogBuilder().build(), /API/);
});

test("ApiCatalog_HttpHref_Throws", () => {
  // Proves a plain http link is refused for the anchor and every optional member, as RFC 9727 serves over TLS only.
  const builder = new ApiCatalogBuilder();
  assert.throws(() => builder.addApi("http://api.example.com"), TypeError);
  assert.throws(
    () => builder.addApi("https://api.example.com", "http://api.example.com/openapi.json"),
    TypeError,
  );
});

test("ApiCatalogValidate_RoundTrip_Passes", () => {
  // Proves a catalog the builder wrote passes its own validator, so the writer and the reader agree on the shape.
  const report = ApiCatalog.validate(parityApiCatalog().build().toJson());
  assert.equal(report.passed, true);
  assert.deepEqual(report.findings, []);
});

test("ApiCatalogValidate_InvalidJson_ReportsError", () => {
  // Proves text that is not JSON is reported instead of thrown, because validate reads someone else's file.
  const report = ApiCatalog.validate('{"linkset":');
  assert.ok(report.findings.some((finding) => finding.code === "wellknown.api-catalog.invalid-json"));
});

test("ApiCatalogValidate_InvalidJson_LogsWarning", () => {
  // Proves the invalid-JSON catch writes a warning with the parser failure, so no failure is lost (SOC2-CC7).
  const lines = [];
  setLogger((level, id, message, cause) => lines.push({ level, id, message, cause }));
  try {
    ApiCatalog.validate('{"linkset":');
  } finally {
    resetLogger();
  }
  assert.ok(lines.some((line) => line.level === "warning"
    && line.id === "wellknown.ApiCatalog.validate"
    && line.cause instanceof SyntaxError));
});

test("ApiCatalogValidate_EmptyLinkset_ReportsError", () => {
  // Proves a document with an empty linkset is reported, because it names no API.
  const report = ApiCatalog.validate('{"linkset":[]}');
  assert.ok(report.findings.some((finding) => finding.code === "wellknown.api-catalog.empty"));
});

test("Parity_SecurityTxt_MatchesGolden", () => {
  // Proves the file built from the fixed inputs is byte for byte the golden bytes the .NET kit holds.
  const text = new SecurityTxtBuilder()
    .addComment("Security policy for anointed.example")
    .addContact("mailto:security@anointed.example")
    .withExpires(new Date("2027-01-01T00:00:00Z"))
    .addContact("https://anointed.example/report")
    .addEncryption("https://anointed.example/pgp-key.txt")
    .addAcknowledgments("https://anointed.example/hall-of-fame")
    .withPreferredLanguages("en", "fr-CA")
    .addCanonical("https://anointed.example/.well-known/security.txt")
    .addPolicy("https://anointed.example/security-policy")
    .addHiring("https://anointed.example/jobs")
    .build()
    .toText();
  assert.equal(text, readGolden("security.txt"));
});

test("Parity_ApiCatalog_MatchesGolden", () => {
  // Proves the catalog built from the fixed inputs is byte for byte the golden bytes the .NET kit holds.
  assert.equal(parityApiCatalog().build().toJson(), readGolden("api-catalog.json"));
});

test("FindingCodes_SameInBothLanguages", () => {
  // Proves both implementations report the same wellknown.* codes, so a consumer sees the same results in either kit.
  const dotnetCodes = new Set();
  for (const name of readdirSync(dotnetDir)) {
    if (name.endsWith(".cs")) {
      for (const code of findingCodes(readFileSync(join(dotnetDir, name), "utf8"))) {
        dotnetCodes.add(code);
      }
    }
  }
  const jsCodes = findingCodes(readFileSync(fileURLToPath(new URL("../src/well-known.js", import.meta.url)), "utf8"));
  assert.deepEqual([...jsCodes].sort(), [...dotnetCodes].sort());
});
