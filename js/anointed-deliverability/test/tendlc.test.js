// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { checkTenDlc, loadCampaignRegistration, loadTenDlcRules, readDefaultTenDlcRulesJson } from "../src/tendlc.js";

const BASE = Object.freeze({
  brandLegalName: "Grace Church",
  ein: "12-3456789",
  useCase: "Charity",
  description: "Weekly service reminders and giving updates for the members of Grace Church who asked for texts.",
  sampleMessages: [
    "Grace Church: Sunday service starts at 9. See https://grace.example.org/plan. Reply STOP to opt out.",
    "Grace Church reminder: the pantry opens at 10. Reply STOP to opt out.",
  ],
  optInMethod: "WebForm",
  optInEvidence: "Members tick the SMS box on https://grace.example.org/sms.",
  optOutKeywords: ["STOP"],
  helpKeywords: ["HELP"],
  helpResponse: "Grace Church help: call 555-0100.",
  messageFrequency: "2 to 4 messages per month.",
  privacyPolicyUrl: "https://grace.example.org/privacy",
  privacyPolicyText: "Mobile information will not be shared with third parties for marketing or promotional purposes.",
  termsUrl: "https://grace.example.org/terms",
  messagesContainLinks: true,
  messagesContainPhoneNumbers: false,
  ageGatedContent: false,
  prohibitedContent: false,
});

const draft = (changes) => ({ ...BASE, ...changes });
const codes = (result) => result.findings.map((finding) => finding.code);

// Proves a complete charity registration has no findings and is ready to submit.
test("CompleteCharity_NoErrors", () => {
  const result = checkTenDlc(BASE);

  assert.deepEqual(codes(result), []);
  assert.equal(result.readyToSubmit, true);
});

// Proves the shipped table holds every rule this package checks, so a rule cannot be dropped by accident.
test("DefaultTable_ReadsEveryRule", () => {
  const table = loadTenDlcRules(readDefaultTenDlcRulesJson());

  assert.equal(table.rules.length, 22);
  assert.ok(table.rules.every((rule) => rule.enabled));
});

// Proves a registration that names no use case reports the missing use case.
test("UseCaseMissing_Reported", () => {
  const result = checkTenDlc(draft({ useCase: "None" }));

  assert.ok(codes(result).includes("campaign.use-case-missing"));
});

// Proves a description shorter than the table minimum is vague.
test("DescriptionVague_Reported", () => {
  const result = checkTenDlc(draft({ description: "Texts." }));

  assert.ok(codes(result).includes("campaign.description-vague"));
  assert.match(result.findings.find((finding) => finding.code === "campaign.description-vague").message, /shorter than 40/u);
});

// Proves a description long enough but without the brand still reports, because a reviewer cannot tie it to the brand.
test("DescriptionWithoutBrand_Reported", () => {
  const result = checkTenDlc(draft({ description: "Weekly service reminders and giving updates for everyone who asked for texts." }));

  assert.ok(codes(result).includes("campaign.description-vague"));
  assert.match(result.findings.find((finding) => finding.code === "campaign.description-vague").message, /never names the brand/u);
});

// Proves fewer samples than the table minimum reports.
test("SamplesTooFew_Reported", () => {
  const result = checkTenDlc(draft({ sampleMessages: [BASE.sampleMessages[0]] }));

  assert.ok(codes(result).includes("campaign.samples-too-few"));
});

// Proves more samples than the table maximum reports as a warning.
test("SamplesTooMany_Reported", () => {
  const samples = Array.from({ length: 6 }, (_, index) => `Grace Church message ${index}. Reply STOP to opt out.`);

  const result = checkTenDlc(draft({ sampleMessages: samples }));

  const finding = result.findings.find((item) => item.code === "campaign.samples-too-many");
  assert.equal(finding.severity, "warning");
  assert.equal(result.readyToSubmit, true);
});

// Proves a sample that never names the brand reports.
test("SampleMissingBrand_Reported", () => {
  const result = checkTenDlc(draft({ sampleMessages: [BASE.sampleMessages[0], "Sunday service moves to 10. Reply STOP to opt out."] }));

  assert.ok(codes(result).includes("campaign.sample-missing-brand"));
});

// Proves the missing-brand finding names the sample index, so the draft line is found.
test("SampleMissingBrand_ReportsSampleIndex", () => {
  const result = checkTenDlc(draft({ sampleMessages: [BASE.sampleMessages[0], "Sunday service moves to 10. Reply STOP to opt out."] }));

  const finding = result.findings.find((item) => item.code === "campaign.sample-missing-brand");
  assert.equal(finding.evidence, "sample[1]: Sunday service moves to 10. Reply STOP to opt out.");
});

// Proves samples without opt-out wording report, because carriers ask for it in every sample.
test("SampleMissingOptOut_Reported", () => {
  const samples = [
    "Grace Church: Sunday service starts at 9. See https://grace.example.org/plan.",
    "Grace Church reminder: the pantry opens at 10.",
  ];

  const result = checkTenDlc(draft({ sampleMessages: samples }));

  assert.ok(codes(result).includes("campaign.sample-missing-opt-out"));
});

// Proves a link through a public URL shortener reports.
test("PublicShortener_Reported", () => {
  const result = checkTenDlc(
    draft({ sampleMessages: [`Grace Church: see https://bit.ly/abc. Reply STOP to opt out.`, BASE.sampleMessages[1]] }),
  );

  assert.ok(codes(result).includes("campaign.public-shortener"));
});

// Proves a marketing phrase in a sample of a non-marketing use case reports.
test("SampleUseCaseMismatch_Reported", () => {
  const result = checkTenDlc(
    draft({ sampleMessages: [`Grace Church: 50% off the book sale this week. Reply STOP to opt out.`, BASE.sampleMessages[1]] }),
  );

  const finding = result.findings.find((item) => item.code === "campaign.sample-use-case-mismatch");
  assert.equal(finding.severity, "warning");
});

// Proves a URL in a sample reports when the draft says its messages contain no links.
test("LinksUndeclared_Reported", () => {
  const result = checkTenDlc(draft({ messagesContainLinks: false }));

  assert.ok(codes(result).includes("campaign.links-undeclared"));
});

// Proves a draft that declares links when no sample has one reports.
test("LinksNotInSamples_Reported", () => {
  const samples = ["Grace Church: Sunday service starts at 9. Reply STOP to opt out.", "Grace Church: the pantry opens at 10. Reply STOP to opt out."];

  const result = checkTenDlc(draft({ sampleMessages: samples, messagesContainLinks: true }));

  assert.ok(codes(result).includes("campaign.links-not-in-samples"));
});

// Proves verbal opt-in with no written evidence reports, because a carrier cannot audit it.
test("OptInUnproven_Reported", () => {
  const result = checkTenDlc(draft({ optInMethod: "Verbal", optInEvidence: "" }));

  assert.ok(codes(result).includes("campaign.opt-in-unproven"));
});

// Proves opt-out keywords without STOP report.
test("OptOutKeywords_Reported", () => {
  const result = checkTenDlc(draft({ optOutKeywords: ["QUIT"] }));

  assert.ok(codes(result).includes("campaign.opt-out-keywords"));
});

// Proves help keywords without HELP report.
test("HelpMissing_Reported", () => {
  const result = checkTenDlc(draft({ helpKeywords: ["INFO"] }));

  assert.ok(codes(result).includes("campaign.help-missing"));
});

// Proves a draft that states no message frequency reports.
test("FrequencyMissing_Reported", () => {
  const result = checkTenDlc(draft({ messageFrequency: "" }));

  assert.ok(codes(result).includes("campaign.frequency-missing"));
});

// Proves a draft with no privacy policy URL reports.
test("PrivacyMissing_Reported", () => {
  const result = checkTenDlc(draft({ privacyPolicyUrl: "" }));

  assert.ok(codes(result).includes("campaign.privacy-missing"));
});

// Proves a policy URL that does not use https reports for each URL that is supplied.
test("UrlNotHttps_Reported", () => {
  const result = checkTenDlc(draft({ privacyPolicyUrl: "http://grace.example.org/privacy", termsUrl: "http://grace.example.org/terms" }));

  const urls = result.findings.filter((finding) => finding.code === "campaign.url-not-https");
  assert.equal(urls.length, 2);
});

// Proves supplied privacy text without the SMS data-sharing statement reports.
test("PrivacyNoSmsStatement_Reported", () => {
  const result = checkTenDlc(draft({ privacyPolicyText: "We keep your data safe." }));

  assert.ok(codes(result).includes("campaign.privacy-no-sms-statement"));
});

// Proves the swapped wording, which names the sharing before the negation, is accepted.
test("PrivacyNoSmsStatement_SwappedWordingAccepted", () => {
  const result = checkTenDlc(draft({ privacyPolicyText: "Mobile information is never sold." }));

  assert.ok(!codes(result).includes("campaign.privacy-no-sms-statement"));
});

// Proves a draft with no privacy text gets the info note that the statement was not checked.
test("PrivacyTextNotSupplied_Reported", () => {
  const result = checkTenDlc(draft({ privacyPolicyText: undefined }));

  const finding = result.findings.find((item) => item.code === "campaign.privacy-text-not-supplied");
  assert.equal(finding.severity, "info");
});

// Proves a draft with no terms URL reports.
test("TermsMissing_Reported", () => {
  const result = checkTenDlc(draft({ termsUrl: "" }));

  assert.ok(codes(result).includes("campaign.terms-missing"));
});

// Proves a charity registration without an EIN reports.
test("CharityNeedsEin_Reported", () => {
  const result = checkTenDlc(draft({ ein: undefined }));

  assert.ok(codes(result).includes("campaign.charity-needs-ein"));
});

// Proves a prohibited content flag reports.
test("ProhibitedContent_Reported", () => {
  const result = checkTenDlc(draft({ prohibitedContent: true }));

  assert.ok(codes(result).includes("campaign.prohibited-content"));
});

// Proves an age-gated content flag reports.
test("AgeGated_Reported", () => {
  const result = checkTenDlc(draft({ ageGatedContent: true }));

  const finding = result.findings.find((item) => item.code === "campaign.age-gated");
  assert.equal(finding.severity, "warning");
});

// Proves a table that disables a rule stops its finding, so a repository can opt out without a code change.
test("CustomTable_DisabledRule_NotReported", () => {
  const table = JSON.parse(readDefaultTenDlcRulesJson());
  for (const rule of table.rules) {
    if (rule.code === "campaign.age-gated") {
      rule.enabled = false;
    }
  }

  const result = checkTenDlc(draft({ ageGatedContent: true }), { rules: table });

  assert.ok(!codes(result).includes("campaign.age-gated"));
});

// Proves an unknown field in a registration JSON is rejected, so a typo never silently becomes an empty field.
test("UnknownField_LoaderThrows", () => {
  const json = JSON.stringify({ ...BASE, brandLegalNames: "Grace Church" });

  assert.throws(() => loadCampaignRegistration(json), /unknown field brandLegalNames/u);
});

// Proves a use case that names no member is rejected when the registration loads.
test("BadUseCase_LoaderThrows", () => {
  const json = JSON.stringify({ ...BASE, useCase: "Charities" });

  assert.throws(() => loadCampaignRegistration(json), /names no campaign use case: Charities/u);
});

// Proves a registration JSON that leaves out a required field is rejected.
test("MissingRequiredField_LoaderThrows", () => {
  const registration = { ...BASE };
  delete registration.sampleMessages;

  assert.throws(() => loadCampaignRegistration(JSON.stringify(registration)), /needs sampleMessages/u);
});

// Proves a boolean written as a string is rejected, so a truthy "false" can never load as a boolean true.
test("BooleanFieldType_LoaderThrows", () => {
  const json = JSON.stringify({ ...BASE, messagesContainLinks: "false" });

  assert.throws(() => loadCampaignRegistration(json), /needs messagesContainLinks as a boolean/u);
});

// Proves a string field of another type is rejected, so a number can never load as a brand name.
test("StringFieldType_LoaderThrows", () => {
  const json = JSON.stringify({ ...BASE, brandLegalName: 5 });

  assert.throws(() => loadCampaignRegistration(json), /needs brandLegalName as a string/u);
});

// Proves a list field that is not an array of strings is rejected.
test("ListFieldType_LoaderThrows", () => {
  const json = JSON.stringify({ ...BASE, sampleMessages: "Grace Church: Sunday service starts at 9." });

  assert.throws(() => loadCampaignRegistration(json), /needs sampleMessages as a list of strings/u);
});

// Proves an optional string field of another type is rejected, so a number can never load as a URL.
test("OptionalStringFieldType_LoaderThrows", () => {
  const json = JSON.stringify({ ...BASE, termsUrl: 42 });

  assert.throws(() => loadCampaignRegistration(json), /needs termsUrl as a string or null/u);
});

// Proves the loader reads a complete draft, so the strict checks never reject a valid registration.
test("Loader_ReadsCompleteRegistration", () => {
  const registration = loadCampaignRegistration(JSON.stringify(BASE));

  assert.equal(registration.brandLegalName, "Grace Church");
  assert.equal(checkTenDlc(registration).readyToSubmit, true);
});

// Proves a table rule whose code has no check is rejected when the table loads.
test("UnknownRuleCode_Throws", () => {
  const table = JSON.parse(readDefaultTenDlcRulesJson());
  table.rules.push({ code: "campaign.invented", severity: "error", enabled: true, source: "s", lastVerified: "2026-12-10" });

  assert.throws(() => checkTenDlc(BASE, { rules: table }), /which has no check in this package/u);
});

// Proves an unknown parameter key is rejected, so a typo cannot be silently ignored.
test("UnknownParameterKey_Throws", () => {
  const table = JSON.parse(readDefaultTenDlcRulesJson());
  table.parameters.minDescriptionLengths = 40;

  assert.throws(() => checkTenDlc(BASE, { rules: table }), /unknown parameter minDescriptionLengths/u);
});

// Proves two runs over the same draft give the same findings in the same order.
test("SameInput_IdenticalFindingsTwice", () => {
  const broken = draft({ optOutKeywords: [], helpKeywords: [], termsUrl: "" });

  assert.deepEqual(codes(checkTenDlc(broken)), codes(checkTenDlc(broken)));
});
