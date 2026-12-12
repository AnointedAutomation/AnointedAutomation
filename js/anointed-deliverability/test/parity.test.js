// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readdirSync, readFileSync } from "node:fs";
import test from "node:test";
import {
  CampaignRegistration,
  checkDkim,
  checkDmarc,
  checkSpf,
  checkUnsubscribe,
  DeliverabilityReport,
  TenDlcPreflight,
} from "../src/index.js";
import { DnsResult, DnsStatus } from "../src/dns.js";

// Covers #921 and #923: the npm port prints the same report as the .NET package for every shared fixture. The fixtures
// and their expected JSON live in one place, dotnet/AnointedAutomation.Deliverability.Tests/TestData/parity/ (#846),
// which the .NET parity tests read too. The two reports are compared as text, JSON.stringify(result, null, 2) against
// the fixture `expected` text. The only normalisation is the escaping: the .NET serializer writes '"', '&', '\'', '+',
// '<' and '>' as \u00XX and JSON.stringify leaves them alone, so reportText decodes those escapes on both sides.

const PARITY_ROOT = new URL(
  "../../../dotnet/AnointedAutomation.Deliverability.Tests/TestData/parity/",
  import.meta.url,
);

const RECORD_TYPES = ["TXT", "A", "AAAA", "MX", "PTR", "CNAME"];

const STATUS_WORDS = Object.freeze({
  nxdomain: DnsStatus.nxdomain,
  nodata: DnsStatus.nodata,
  timeout: DnsStatus.timeout,
  servfail: DnsStatus.servfail,
});

// Every key a fixture of a folder may hold, and the check it names.
const FIXTURE_KEYS = Object.freeze({
  dns: {
    spf: ["check", "domain", "profile", "records", "expected"],
    dkim: ["check", "domain", "selectors", "profile", "records", "expected"],
    dmarc: ["check", "domain", "organizationalDomain", "profile", "records", "expected"],
  },
  headers: {
    headers: ["check", "kind", "headers", "expected"],
  },
  sms: {
    sms: ["check", "registration", "expected"],
  },
});

const DEFAULT_SMS_TABLE = TenDlcPreflight.loadDefault();

// Proven by the .NET parity suite and again here: every shared SPF, DKIM and DMARC fixture prints the report the .NET
// package writes for it, so a code, severity, message, evidence or docUrl that drifts on either side fails here.
test("parity_spfDkimDmarcFixtures_matchDotnetJson", async (t) => {
  const fixtures = loadFixtures("dns");

  for (const [name, fixture] of fixtures) {
    await t.test(name, async () => {
      assert.equal(
        reportText(await dnsReportOf(fixture)),
        reportText(fixture.expected),
        `The npm report for ${name} is not the text the .NET package expects.`,
      );
    });
  }
});

// Proves every shared header fixture prints the report the .NET package writes for it, so the unsubscribe check keeps
// the same codes, severities, messages, evidence and docUrls.
test("parity_headersFixtures_matchDotnetJson", async (t) => {
  const fixtures = loadFixtures("headers");

  for (const [name, fixture] of fixtures) {
    await t.test(name, () => {
      const result = checkUnsubscribe(fixture.headers, fixture.kind);
      assert.equal(
        reportText(reportOf(result.findings)),
        reportText(fixture.expected),
        `The npm report for ${name} is not the text the .NET package expects.`,
      );
    });
  }
});

// Proves every shared registration fixture prints the report the .NET package writes for it, so the 10DLC preflight
// keeps the same codes, severities, messages, evidence and docUrls.
test("parity_smsFixtures_matchDotnetJson", async (t) => {
  const fixtures = loadFixtures("sms");

  for (const [name, fixture] of fixtures) {
    await t.test(name, () => {
      const result = DEFAULT_SMS_TABLE.check(new CampaignRegistration(fixture.registration));
      assert.equal(
        reportText(reportOf(result.findings)),
        reportText(fixture.expected),
        `The npm report for ${name} is not the text the .NET package expects.`,
      );
    });
  }
});

/**
 * Writes a report as indented JSON, the text both stacks write, and decodes the six ASCII escapes the .NET serializer
 * writes, \u0022, \u0026, \u0027, \u002B, \u003C and \u003E, so its escaping cannot make two equal reports differ
 * as text.
 *
 * @param {object} report The report.
 * @returns {string} The text.
 */
function reportText(report) {
  return JSON.stringify(report, null, 2).replace(/\\u00(2[267b]|3[ce])/gi, (escape, hex) =>
    String.fromCharCode(Number.parseInt(hex, 16)),
  );
}

/**
 * Collects findings into the report shape both stacks write.
 *
 * @param {object[]} findings The findings.
 * @returns {object} The plain report object.
 */
function reportOf(findings) {
  const report = new DeliverabilityReport();
  report.addRange(findings);
  return JSON.parse(JSON.stringify(report));
}

/**
 * Reads every fixture of one shared folder, sorted by file name, and checks its keys.
 *
 * @param {string} folder The folder under the shared parity root.
 * @returns {Array<[string, object]>} One entry per file: the name and the parsed fixture.
 */
function loadFixtures(folder) {
  const directory = new URL(`${folder}/`, PARITY_ROOT);
  const names = readdirSync(directory)
    .filter((name) => name.endsWith(".json"))
    .sort();

  return names.map((name) => {
    const fixture = JSON.parse(readFileSync(new URL(name, directory), "utf8"));
    assert.ok(
      Object.hasOwn(FIXTURE_KEYS[folder], fixture.check),
      `The fixture ${folder}/${name} names a check this test does not run: ${fixture.check}.`,
    );

    const allowed = FIXTURE_KEYS[folder][fixture.check];
    for (const key of Object.keys(fixture)) {
      assert.ok(allowed.includes(key), `The fixture ${folder}/${name} has an unknown key: ${key}.`);
    }

    return [name, fixture];
  });
}

/**
 * Runs the DNS check a fixture names and returns its report as the plain object both stacks write.
 *
 * @param {object} fixture The fixture.
 * @returns {Promise<object>} The parsed report.
 */
async function dnsReportOf(fixture) {
  const resolver = fixtureResolver(fixture.records);
  let result;

  if (fixture.check === "spf") {
    result = await checkSpf(fixture.domain, resolver);
  } else if (fixture.check === "dkim") {
    assert.ok(Array.isArray(fixture.selectors), `The fixture for ${fixture.domain} needs its selectors.`);
    result = await checkDkim(fixture.domain, fixture.selectors, { discoverCommonSelectors: false }, resolver);
  } else {
    result = await checkDmarc(fixture.domain, fixture.organizationalDomain, resolver);
  }

  return reportOf(result.findings);
}

/**
 * Builds the resolver a fixture describes: a name that is absent answers nxdomain, a listed name with no record of the
 * asked type answers nodata, and a type value may be a status word instead of a list.
 *
 * @param {object} records The fixture `records` object.
 * @returns {object} The resolver.
 */
function fixtureResolver(records) {
  const answers = new Map();
  for (const [name, table] of Object.entries(records)) {
    for (const type of Object.keys(table)) {
      assert.ok(RECORD_TYPES.includes(type), `The parity fixture names an unknown record type: ${type}.`);
    }
    answers.set(normalise(name), table);
  }

  const ask = (type, name) => {
    const table = answers.get(normalise(name));
    if (typeof table === "undefined") {
      return new DnsResult(DnsStatus.nxdomain, []);
    }

    const value = table[type];
    if (typeof value === "undefined") {
      return new DnsResult(DnsStatus.nodata, []);
    }
    if (Array.isArray(value)) {
      return new DnsResult(DnsStatus.ok, value);
    }

    assert.ok(
      Object.hasOwn(STATUS_WORDS, value),
      `The parity fixture names an unknown DNS answer for ${name} ${type}: ${value}.`,
    );
    return new DnsResult(STATUS_WORDS[value], []);
  };

  return {
    queryTxt: (name) => Promise.resolve(ask("TXT", name)),
    queryA: (name) => Promise.resolve(ask("A", name)),
    queryAaaa: (name) => Promise.resolve(ask("AAAA", name)),
    queryMx: (name) => Promise.resolve(ask("MX", name)),
    queryPtr: (name) => Promise.resolve(ask("PTR", name)),
    queryCname: (name) => Promise.resolve(ask("CNAME", name)),
  };
}

/**
 * Trims one trailing dot and ignores case, the way a DNS name is compared.
 *
 * @param {string} name The name.
 * @returns {string} The key.
 */
function normalise(name) {
  return name.trim().replace(/\.$/, "").toLowerCase();
}
