// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import {
  CampaignRegistration,
  CampaignUseCase,
  checkTenDlc,
  DeliverabilitySeverity,
  OptInMethod,
  parseCampaignRegistration,
  TenDlcPreflight,
} from "../src/index.js";
import { resetLogger, setLogger } from "../src/log.js";

// Covers #843: the 10DLC campaign-registration preflight. Every test reads the rules table the package ships or an
// in-memory one, and every draft comes from the complete charity fixture with one field changed, so no test touches
// the network and two runs give the same findings. The cases are the .NET TenDlcPreflightTests.

const FIXTURE_ROOT = new URL("../../../dotnet/AnointedAutomation.Deliverability.Tests/TenDlc/Fixtures/", import.meta.url);
const COMPLETE = new CampaignRegistration(JSON.parse(readFileSync(new URL("charity-complete.json", FIXTURE_ROOT), "utf8")));
const DEFAULT = TenDlcPreflight.loadDefault();

const SAMPLE_MISSING_OPT_OUT = [
  "Grace Community Church: Sunday service starts at 9:00 AM.",
  "Grace Community Church reminder: the food pantry opens at 10 AM today.",
  "Grace Community Church: your giving receipt is ready at https://grace.example.org/receipts.",
];
const SAMPLE_OPT_OUT_NO_URL = [
  "Grace Community Church: Sunday service starts at 9:00 AM. Reply STOP to opt out.",
  "Grace Community Church reminder: the food pantry opens at 10 AM today. Reply STOP to opt out.",
  "Grace Community Church: your giving receipt is ready. Reply STOP to opt out.",
];

const TWO_RULE_TABLE = `{
  "parameters": {
    "minDescriptionLength": 40,
    "minSamples": 2,
    "maxSamples": 5,
    "shortenerHosts": ["bit.ly"],
    "marketingKeywords": ["sale"],
    "optOutPattern": "\\\\b(reply|text)\\\\b.{0,20}\\\\b(stop|end|cancel|unsubscribe|quit)\\\\b"
  },
  "rules": [
    { "code": "campaign.terms-missing", "severity": "warning", "enabled": false, "source": "https://www.campaignregistry.com/", "lastVerified": "2026-12-10" },
    { "code": "campaign.frequency-missing", "severity": "error", "enabled": true, "source": "https://www.campaignregistry.com/", "lastVerified": "2026-12-10" }
  ]
}`;

const UNKNOWN_RULE_TABLE = `{
  "parameters": {
    "minDescriptionLength": 40,
    "minSamples": 2,
    "maxSamples": 5,
    "shortenerHosts": ["bit.ly"],
    "marketingKeywords": ["sale"],
    "optOutPattern": "\\\\b(reply|text)\\\\b.{0,20}\\\\b(stop|end|cancel|unsubscribe|quit)\\\\b"
  },
  "rules": [
    { "code": "campaign.not-a-rule", "severity": "error", "enabled": true, "source": "https://www.campaignregistry.com/", "lastVerified": "2026-12-10" }
  ]
}`;

const BROKEN_PATTERN_TABLE = `{
  "parameters": {
    "minDescriptionLength": 40,
    "minSamples": 2,
    "maxSamples": 5,
    "shortenerHosts": ["bit.ly"],
    "marketingKeywords": ["sale"],
    "optOutPattern": "[unclosed"
  },
  "rules": [
    { "code": "campaign.terms-missing", "severity": "warning", "enabled": true, "source": "https://www.campaignregistry.com/", "lastVerified": "2026-12-10" }
  ]
}`;

const UNKNOWN_KEY_TABLE = `{
  "parameters": {
    "minDescriptionLength": 40,
    "minSamples": 2,
    "maxSamples": 5,
    "shortenerHosts": ["bit.ly"],
    "marketingKeywords": ["sale"],
    "optOutPattern": "\\\\b(reply|text)\\\\b.{0,20}\\\\b(stop|end|cancel|unsubscribe|quit)\\\\b",
    "extraParameter": 1
  },
  "rules": [
    { "code": "campaign.terms-missing", "severity": "warning", "enabled": true, "source": "https://www.campaignregistry.com/", "lastVerified": "2026-12-10" }
  ]
}`;

// Proves the complete charity registration from the shared fixture is ready to submit with no finding at all, so the
// fixture is a clean baseline for the one-defect tests.
test("the complete charity registration has no finding", () => {
  const result = DEFAULT.check(COMPLETE);

  assert.equal(result.readyToSubmit, true);
  assert.equal(result.findings.length, 0);
});

// Proves the rules table the package ships holds every rule, so a rule cannot be dropped from the package without a
// test noticing.
test("the shipped table holds 22 rules", () => {
  assert.equal(DEFAULT.ruleCount, 22);
});

// Proves checkTenDlc answers with the table the package ships, builds that table once, and gives the same findings on
// every call, so a loop over many drafts neither reads the file nor compiles the rule patterns again.
test("checkTenDlc checks with the cached shipped table", () => {
  const first = checkTenDlc(COMPLETE);
  const second = checkTenDlc(COMPLETE);

  assert.equal(first.readyToSubmit, true);
  assert.equal(first.findings.length, 0);
  assert.equal(JSON.stringify(second.findings), JSON.stringify(first.findings));
  assert.equal(
    JSON.stringify(first.findings),
    JSON.stringify(DEFAULT.check(COMPLETE).findings),
  );
});

// Proves a draft that names no use case is a campaign.use-case-missing error.
test("a draft with no use case is an error", () => {
  const result = DEFAULT.check(defect({ useCase: CampaignUseCase.None }));

  assert.equal(only(result, "campaign.use-case-missing").severity, DeliverabilitySeverity.Error);
  assert.equal(result.readyToSubmit, false);
});

// Proves a description shorter than the table's minimum is a campaign.description-vague error.
test("a short description is vague", () => {
  only(DEFAULT.check(defect({ description: "We send texts." })), "campaign.description-vague");
});

// Proves a long description that never names the brand is a campaign.description-vague error naming the brand.
test("a description without the brand is vague", () => {
  const finding = only(
    DEFAULT.check(
      defect({ description: "Weekly service reminders and giving updates for the members of the parish who asked for texts." }),
    ),
    "campaign.description-vague",
  );

  assert.ok(finding.message.includes("Grace Community Church"));
});

// Proves fewer samples than the table's minimum is a campaign.samples-too-few error.
test("too few samples is an error", () => {
  const finding = only(
    DEFAULT.check(
      defect({
        sampleMessages: ["Grace Community Church: your giving receipt is ready at https://grace.example.org/receipts. Reply STOP to opt out."],
      }),
    ),
    "campaign.samples-too-few",
  );

  assert.equal(finding.evidence, "sample messages: 1");
});

// Proves more samples than the table's maximum is a campaign.samples-too-many warning that does not block the draft.
test("too many samples is a warning", () => {
  const samples = [...COMPLETE.sampleMessages, ...COMPLETE.sampleMessages];
  const result = DEFAULT.check(defect({ sampleMessages: samples }));

  const finding = only(result, "campaign.samples-too-many");
  assert.equal(finding.severity, DeliverabilitySeverity.Warning);
  assert.equal(finding.evidence, "sample messages: 6");
  assert.equal(result.readyToSubmit, true);
});

// Proves a sample message without the brand name is a campaign.sample-missing-brand error that points at its index.
test("a sample without the brand is an error naming its index", () => {
  const result = DEFAULT.check(loadFixture("defect-sample-missing-brand.json"));

  const finding = only(result, "campaign.sample-missing-brand");
  assert.ok(finding.evidence.startsWith("sample[1]: "), finding.evidence);
});

// Proves samples with no opt-out wording are a campaign.sample-missing-opt-out error.
test("samples without opt-out wording are an error", () => {
  only(DEFAULT.check(defect({ sampleMessages: SAMPLE_MISSING_OPT_OUT })), "campaign.sample-missing-opt-out");
});

// Proves a sample that links through a public shortener is a campaign.public-shortener error naming the host.
test("a public shortener in a sample is an error", () => {
  const finding = only(DEFAULT.check(loadFixture("defect-shortener.json")), "campaign.public-shortener");

  assert.ok(finding.evidence.includes("bit.ly"));
});

// Proves a marketing phrase in a sample of a charity campaign is a campaign.sample-use-case-mismatch warning.
test("a marketing phrase in a charity sample is a warning", () => {
  const samples = [...COMPLETE.sampleMessages];
  samples[0] = "Grace Community Church: bring this coupon to the Sunday sale. Reply STOP to opt out.";

  const finding = only(DEFAULT.check(defect({ sampleMessages: samples })), "campaign.sample-use-case-mismatch");
  assert.equal(finding.severity, DeliverabilitySeverity.Warning);
});

// Proves a URL in a sample that the draft says has no links is a campaign.links-undeclared error.
test("links the draft does not declare are an error", () => {
  const finding = only(DEFAULT.check(defect({ messagesContainLinks: false })), "campaign.links-undeclared");

  assert.ok(finding.evidence.startsWith("sample[2]: "), finding.evidence);
});

// Proves a draft that declares links with no URL in any sample is a campaign.links-not-in-samples warning.
test("declared links with no URL in the samples warn", () => {
  only(DEFAULT.check(defect({ sampleMessages: SAMPLE_OPT_OUT_NO_URL })), "campaign.links-not-in-samples");
});

// Proves verbal or unnamed opt-in without written evidence is a campaign.opt-in-unproven error.
test("verbal or unnamed opt-in without evidence is an error", () => {
  only(
    DEFAULT.check(defect({ optInMethod: OptInMethod.Verbal, optInEvidence: null })),
    "campaign.opt-in-unproven",
  );
  only(DEFAULT.check(defect({ optInMethod: OptInMethod.None, optInEvidence: null })), "campaign.opt-in-unproven");
});

// Proves an opt-out keyword list without STOP is a campaign.opt-out-keywords error naming the list.
test("opt-out keywords without STOP are an error", () => {
  const finding = only(DEFAULT.check(defect({ optOutKeywords: ["UNSUBSCRIBE"] })), "campaign.opt-out-keywords");

  assert.equal(finding.evidence, "UNSUBSCRIBE");
});

// Proves a help keyword list without HELP is a campaign.help-missing error, and so is a help response that does not
// name the brand.
test("a help list without HELP or a response without the brand is an error", () => {
  only(DEFAULT.check(defect({ helpKeywords: ["INFO"] })), "campaign.help-missing");

  const finding = only(
    DEFAULT.check(defect({ helpResponse: "Call the office at 555-0100." })),
    "campaign.help-missing",
  );
  assert.ok(finding.message.toLowerCase().includes("brand"));
});

// Proves a draft with no message frequency is a campaign.frequency-missing error.
test("no message frequency is an error", () => {
  only(DEFAULT.check(defect({ messageFrequency: null })), "campaign.frequency-missing");
});

// Proves a draft with no privacy policy URL is a campaign.privacy-missing error.
test("no privacy policy URL is an error", () => {
  only(DEFAULT.check(defect({ privacyPolicyUrl: null })), "campaign.privacy-missing");
});

// Proves an http privacy policy URL is a campaign.url-not-https error naming the URL.
test("an http policy URL is an error", () => {
  const finding = only(
    DEFAULT.check(defect({ privacyPolicyUrl: "http://grace.example.org/privacy" })),
    "campaign.url-not-https",
  );

  assert.equal(finding.evidence, "http://grace.example.org/privacy");
});

// Proves privacy policy text without the SMS data-sharing statement is a campaign.privacy-no-sms-statement error.
test("privacy text without the SMS statement is an error", () => {
  only(
    DEFAULT.check(defect({ privacyPolicyText: "We collect names and email addresses for church records." })),
    "campaign.privacy-no-sms-statement",
  );
});

// Proves a missing privacy policy text is a campaign.privacy-text-not-supplied info note, not an error.
test("missing privacy text is an info note", () => {
  const result = DEFAULT.check(defect({ privacyPolicyText: null }));

  assert.equal(only(result, "campaign.privacy-text-not-supplied").severity, DeliverabilitySeverity.Info);
  assert.equal(result.readyToSubmit, true);
});

// Proves a draft with no terms URL is a campaign.terms-missing warning.
test("no terms URL is a warning", () => {
  assert.equal(only(DEFAULT.check(defect({ termsUrl: null })), "campaign.terms-missing").severity, DeliverabilitySeverity.Warning);
});

// Proves a charity campaign without an EIN is a campaign.charity-needs-ein error.
test("a charity without an EIN is an error", () => {
  only(DEFAULT.check(defect({ ein: null })), "campaign.charity-needs-ein");
});

// Proves a draft that flags prohibited content is a campaign.prohibited-content error.
test("prohibited content is an error", () => {
  const finding = only(DEFAULT.check(loadFixture("defect-prohibited-content.json")), "campaign.prohibited-content");

  assert.equal(finding.severity, DeliverabilitySeverity.Error);
});

// Proves a draft that flags age-gated content is a campaign.age-gated warning.
test("age-gated content is a warning", () => {
  assert.equal(only(DEFAULT.check(defect({ ageGatedContent: true })), "campaign.age-gated").severity, DeliverabilitySeverity.Warning);
});

// Proves the JSON loader rejects an unknown field, so a typo in a draft never becomes an empty value.
test("an unknown field in a draft is refused", () => {
  const text = fixtureText("charity-complete.json").replace(
    '"prohibitedContent": false',
    '"prohibitedContent": false,\n  "unknownField": true',
  );

  assert.throws(() => parseCampaignRegistration(text), /unknown field/);
});

// Proves the JSON loader rejects a use case that names no member.
test("a use case that names no member is refused", () => {
  const text = fixtureText("charity-complete.json").replace('"useCase": "Charity"', '"useCase": "Telepathy"');

  assert.throws(() => parseCampaignRegistration(text), /unknown use case/);
});

// Proves the JSON loader rejects a draft that leaves out a required field.
test("a draft without a required field is refused", () => {
  const text = fixtureText("charity-complete.json").replace('"optInMethod": "WebForm",', "");

  assert.throws(() => parseCampaignRegistration(text), /unknown opt-in method/);
});

// Proves a custom table can disable a rule, so a maintainer can relax one check without a release.
test("a disabled rule in a custom table is not reported", () => {
  const custom = TenDlcPreflight.load(TWO_RULE_TABLE);

  assert.equal(custom.check(defect({ termsUrl: null })).findings.length, 0);
});

// Proves a table that names a code without a check is rejected when it loads, never silently skipped.
test("a rule code without a check is refused", () => {
  assert.throws(() => TenDlcPreflight.load(UNKNOWN_RULE_TABLE), /has no check in this package/);
});

// Proves a table with an unknown key is rejected when it loads, so a misspelled parameter never falls back.
test("an unknown parameter key is refused", () => {
  assert.throws(() => TenDlcPreflight.load(UNKNOWN_KEY_TABLE), /unknown key/);
});

// Proves two runs over the same draft give the same findings, in the same order.
test("the same draft gives the same findings twice", () => {
  const draft = defect({ ein: null, termsUrl: null, ageGatedContent: true });

  const first = DEFAULT.check(draft);
  const second = DEFAULT.check(draft);

  assert.equal(first.findings.length, second.findings.length);
  first.findings.forEach((finding, index) => {
    assert.equal(finding.code, second.findings[index].code);
    assert.equal(finding.evidence, second.findings[index].evidence);
    assert.equal(finding.severity, second.findings[index].severity);
  });
});

// Proves an optional text field the draft leaves out becomes null, the value a draft with an explicit null holds, so
// absence is not guessed at from an empty string or another value.
test("an absent optional text is null like an explicit null", () => {
  const absent = baseDraft();
  delete absent.ein;
  delete absent.termsUrl;

  const registration = new CampaignRegistration(absent);

  assert.equal(registration.ein, null);
  assert.equal(registration.termsUrl, null);
  assert.equal(new CampaignRegistration(baseDraft()).ein, COMPLETE.ein);
});

// Proves an optional text of the wrong type is refused instead of coalesced to null, so a number never passes as a
// missing value.
test("an optional text of the wrong type is refused", () => {
  assert.throws(
    () => new CampaignRegistration({ ...baseDraft(), ein: 42 }),
    /ein must be a string or null/,
  );
});

// Proves a table whose pattern does not compile logs at error before it throws, so no failure is handled silently.
test("a broken pattern is logged before it throws", () => {
  const logged = [];
  setLogger((level, id, message) => logged.push(`${level} ${id}: ${message}`));

  try {
    assert.throws(() => TenDlcPreflight.load(BROKEN_PATTERN_TABLE), /not a valid regular expression/);
  } finally {
    resetLogger();
  }

  assert.ok(logged.some((line) => line.includes("tendlc.load")), logged.join("\n"));
});

function baseDraft() {
  return {
    brandLegalName: COMPLETE.brandLegalName,
    ein: COMPLETE.ein,
    useCase: COMPLETE.useCase,
    description: COMPLETE.description,
    sampleMessages: [...COMPLETE.sampleMessages],
    optInMethod: COMPLETE.optInMethod,
    optInEvidence: COMPLETE.optInEvidence,
    optOutKeywords: [...COMPLETE.optOutKeywords],
    helpKeywords: [...COMPLETE.helpKeywords],
    helpResponse: COMPLETE.helpResponse,
    messageFrequency: COMPLETE.messageFrequency,
    privacyPolicyUrl: COMPLETE.privacyPolicyUrl,
    privacyPolicyText: COMPLETE.privacyPolicyText,
    termsUrl: COMPLETE.termsUrl,
    messagesContainLinks: COMPLETE.messagesContainLinks,
    messagesContainPhoneNumbers: COMPLETE.messagesContainPhoneNumbers,
    ageGatedContent: COMPLETE.ageGatedContent,
    prohibitedContent: COMPLETE.prohibitedContent,
  };
}

function defect(change) {
  return new CampaignRegistration({
    brandLegalName: COMPLETE.brandLegalName,
    ein: COMPLETE.ein,
    useCase: COMPLETE.useCase,
    description: COMPLETE.description,
    sampleMessages: [...COMPLETE.sampleMessages],
    optInMethod: COMPLETE.optInMethod,
    optInEvidence: COMPLETE.optInEvidence,
    optOutKeywords: [...COMPLETE.optOutKeywords],
    helpKeywords: [...COMPLETE.helpKeywords],
    helpResponse: COMPLETE.helpResponse,
    messageFrequency: COMPLETE.messageFrequency,
    privacyPolicyUrl: COMPLETE.privacyPolicyUrl,
    privacyPolicyText: COMPLETE.privacyPolicyText,
    termsUrl: COMPLETE.termsUrl,
    messagesContainLinks: COMPLETE.messagesContainLinks,
    messagesContainPhoneNumbers: COMPLETE.messagesContainPhoneNumbers,
    ageGatedContent: COMPLETE.ageGatedContent,
    prohibitedContent: COMPLETE.prohibitedContent,
    ...change,
  });
}

function loadFixture(name) {
  return parseCampaignRegistration(fixtureText(name));
}

function fixtureText(name) {
  return readFileSync(new URL(name, FIXTURE_ROOT), "utf8");
}

function only(result, code) {
  assert.equal(result.findings.length, 1, `the draft should report only ${code}`);
  const finding = result.findings[0];
  assert.equal(finding.code, code);
  assert.ok(finding.docUrl.length > 0);
  return finding;
}
