// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import assert from "node:assert/strict";
import test from "node:test";
import { campaignRules, checkCampaign } from "../src/index.js";

function campaign(overrides = {}) {
  return {
    brand: "Grace Chapel",
    useCase: "Marketing",
    description: "Weekly prayer reminders and event notices for our congregation.",
    sampleMessages: [
      "Grace Chapel: service at 10am. Reply HELP for help, STOP to opt out.",
      "Grace Chapel: event tonight at 6pm. Reply HELP for help, STOP to opt out.",
    ],
    optInDescription: "Members text JOIN to 55555 and agree to receive weekly reminders.",
    privacyPolicyUrl: "https://example.com/privacy",
    frequency: "Up to 4 messages per month.",
    dataSharingStatement: "We do not share mobile information with third parties.",
    ...overrides,
  };
}

/**
 * Proves the default rules table loads with every field the checks read.
 */
test("campaign rules table loads", () => {
  assert.equal(campaignRules.minimumDescriptionLength, 40);
  assert.equal(campaignRules.minimumSampleMessages, 2);
  assert.equal(campaignRules.maximumMessagesPerMonth, 8);
  assert.ok(campaignRules.publicShorteners.includes("bit.ly"));
  assert.ok(campaignRules.useCases.some((useCase) => useCase.name === "Marketing"));
});

/**
 * Proves a complete campaign registration passes and reports the info finding.
 */
test("campaign complete is valid", () => {
  const report = checkCampaign(campaign());

  assert.equal(report.passed, true);
  assert.ok(report.findings.some((finding) => finding.code === "campaign.valid"));
});

/**
 * Proves a short description is an error that states the length in characters.
 */
test("campaign short description reports too short", () => {
  const report = checkCampaign(campaign({ description: "Too short" }));

  const finding = report.findings.find((item) => item.code === "campaign.description.too-short");
  assert.equal(finding.evidence, "9 characters");
});

/**
 * Proves a description made of vague words is a warning that quotes it, because the carriers cannot review it.
 */
test("campaign vague description reports vague", () => {
  const report = checkCampaign(campaign({ description: "Updates and news for all our members." }));

  const finding = report.findings.find((item) => item.code === "campaign.description.vague");
  assert.equal(finding.evidence, "Updates and news for all our members.");
});

/**
 * Proves a public link shortener in a sample is named in a warning, because the destination is hidden.
 */
test("campaign public shortener reports shortener", () => {
  const report = checkCampaign(campaign({
    sampleMessages: [
      "Grace Chapel: sign up at https://bit.ly/chapel. Reply HELP, STOP to opt out.",
      "Grace Chapel: event tonight. Reply HELP, STOP to opt out.",
    ],
  }));

  const finding = report.findings.find((item) => item.code === "campaign.shortener.public");
  assert.equal(finding.evidence, "bit.ly");
});

/**
 * Proves an empty brand is an error, since the carriers need a brand for the registration.
 */
test("campaign no brand reports brand missing", () => {
  const report = checkCampaign(campaign({ brand: " " }));

  assert.ok(report.findings.some((finding) => finding.code === "campaign.brand.missing"));
});

/**
 * Proves a sample message that does not name the brand is a warning that quotes the sample.
 */
test("campaign sample without brand reports brand sample", () => {
  const sample = "Event tonight at 6pm. Reply HELP, STOP to opt out.";

  const report = checkCampaign(campaign({ sampleMessages: [sample] }));

  const finding = report.findings.find((item) => item.code === "campaign.brand.sample");
  assert.equal(finding.evidence, sample);
});

/**
 * Proves a use case outside the table is an error that names it.
 */
test("campaign unknown use case reports invalid", () => {
  const report = checkCampaign(campaign({ useCase: "Astrology" }));

  const finding = report.findings.find((item) => item.code === "campaign.use-case.invalid");
  assert.equal(finding.evidence, "Astrology");
});

/**
 * Proves a description that says nothing about the use case is a mismatch warning.
 */
test("campaign description off use case reports mismatch", () => {
  const report = checkCampaign(campaign({ description: "Weekly messages about the weather forecast for the whole county." }));

  assert.ok(report.findings.some((finding) => finding.code === "campaign.use-case.mismatch"));
});

/**
 * Proves fewer than two sample messages is an error, as the carriers require samples.
 */
test("campaign one sample reports samples missing", () => {
  const report = checkCampaign(campaign({ sampleMessages: ["Grace Chapel: Reply HELP, STOP to opt out."] }));

  const finding = report.findings.find((item) => item.code === "campaign.samples.missing");
  assert.equal(finding.evidence, "1 messages");
});

/**
 * Proves a sample without an opt-out instruction is an error that quotes the sample.
 */
test("campaign sample without opt out reports opt out", () => {
  const sample = "Grace Chapel: service at 10am. Reply HELP for help.";

  const report = checkCampaign(campaign({ sampleMessages: [sample] }));

  const finding = report.findings.find((item) => item.code === "campaign.sample.opt-out");
  assert.equal(finding.evidence, sample);
});

/**
 * Proves a sample without a HELP instruction is a warning, the carrier help requirement.
 */
test("campaign sample without help reports help", () => {
  const sample = "Grace Chapel: service at 10am. Reply STOP to opt out.";

  const report = checkCampaign(campaign({ sampleMessages: [sample] }));

  const finding = report.findings.find((item) => item.code === "campaign.sample.help");
  assert.equal(finding.evidence, sample);
});

/**
 * Proves a verbal or implied opt-in is an error that quotes the phrase, because consent must be express.
 */
test("campaign verbal opt in reports verbal", () => {
  const report = checkCampaign(campaign({ optInDescription: "We may text you because you are an existing customer." }));

  const finding = report.findings.find((item) => item.code === "campaign.opt-in.verbal");
  assert.equal(finding.evidence, "we may text you");
});

/**
 * Proves a campaign without a privacy policy URL is an error, not a warning.
 */
test("campaign no privacy url reports missing", () => {
  const report = checkCampaign(campaign({ privacyPolicyUrl: null }));

  assert.ok(report.findings.some((finding) => finding.code === "campaign.privacy.missing"));
  assert.equal(report.passed, false);
});

/**
 * Proves a privacy policy URL on plain http is an error, because the carriers expect https.
 */
test("campaign http privacy url reports insecure", () => {
  const report = checkCampaign(campaign({ privacyPolicyUrl: "http://example.com/privacy" }));

  const finding = report.findings.find((item) => item.code === "campaign.privacy.insecure");
  assert.equal(finding.evidence, "http://example.com/privacy");
});

/**
 * Proves a missing SMS data-sharing statement is a warning, the carrier privacy requirement.
 */
test("campaign no data sharing statement reports missing", () => {
  const report = checkCampaign(campaign({ dataSharingStatement: null }));

  const finding = report.findings.find((item) => item.code === "campaign.data-sharing.missing");
  assert.equal(finding.evidence, "dataSharingStatement");
});

/**
 * Proves a frequency with no cadence is a warning, because the registration must say how often.
 */
test("campaign no frequency reports missing", () => {
  const report = checkCampaign(campaign({ frequency: "often" }));

  const finding = report.findings.find((item) => item.code === "campaign.frequency.missing");
  assert.equal(finding.evidence, "often");
});

/**
 * Proves a frequency above the table maximum is a warning that quotes it.
 */
test("campaign excessive frequency reports excessive", () => {
  const report = checkCampaign(campaign({ frequency: "Up to 20 messages per month." }));

  const finding = report.findings.find((item) => item.code === "campaign.frequency.excessive");
  assert.equal(finding.evidence, "Up to 20 messages per month.");
});

/**
 * Proves a custom rules table changes the outcome, so the thresholds are data and not hard-coded.
 */
test("campaign custom rules table is read", () => {
  const strict = {
    ...campaignRules,
    minimumDescriptionLength: 200,
    minimumSampleMessages: 5,
  };

  const report = checkCampaign(campaign(), strict);

  assert.ok(report.findings.some((finding) => finding.code === "campaign.description.too-short"));
  assert.ok(report.findings.some((finding) => finding.code === "campaign.samples.missing"));
});
