// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

import { readFileSync } from "node:fs";
import { DeliverabilityFinding, DeliverabilityReport, DeliverabilitySeverity } from "./finding.js";
import { Docs } from "./docs.js";

/**
 * The carrier rules, read from `src/rules/campaign-rules.json` so a change to a carrier threshold is a data change.
 * The table is the same file the .NET package embeds, and a cross-stack test asserts the two are identical.
 *
 * @returns {object} The parsed rules table.
 */
function loadDefaultRules() {
  return JSON.parse(readFileSync(new URL("./rules/campaign-rules.json", import.meta.url), "utf8"));
}

/** The default 10DLC rules table. */
export const campaignRules = Object.freeze(loadDefaultRules());

/** The shortest description the default rules accept. */
export const MINIMUM_DESCRIPTION_LENGTH = campaignRules.minimumDescriptionLength;

/** The number of sample messages the default rules ask for. */
export const MINIMUM_SAMPLE_MESSAGES = campaignRules.minimumSampleMessages;

/** The shortest useful opt-in description under the default rules. */
export const MINIMUM_OPT_IN_LENGTH = campaignRules.minimumOptInLength;

/**
 * Checks a 10DLC campaign registration before it is submitted: the brand, use case, description, sample messages,
 * opt-in, privacy policy, data-sharing statement and message frequency.
 *
 * @param {{
 *   brand: string,
 *   useCase: string,
 *   description: string,
 *   sampleMessages: string[],
 *   optInDescription: string,
 *   privacyPolicyUrl?: string | null,
 *   frequency?: string | null,
 *   dataSharingStatement?: string | null,
 * }} registration The campaign registration.
 * @param {object} [rules] A rules table; defaults to `campaignRules`, so a test can swap in its own table.
 * @returns {DeliverabilityReport} The findings.
 * @throws {TypeError} The registration, a required field or the rules table is missing or of the wrong type.
 */
export function checkCampaign(registration, rules = campaignRules) {
  if (typeof registration !== "object" || registration === null) {
    throw new TypeError("A campaign registration is required.");
  }
  if (typeof registration.description !== "string") {
    throw new TypeError("A campaign description is required.");
  }
  if (!Array.isArray(registration.sampleMessages)) {
    throw new TypeError("The sample messages must be an array.");
  }
  if (typeof registration.optInDescription !== "string") {
    throw new TypeError("A campaign opt-in description is required.");
  }
  if (typeof registration.brand !== "string") {
    throw new TypeError("A campaign brand is required.");
  }
  if (typeof registration.useCase !== "string") {
    throw new TypeError("A campaign use case is required.");
  }
  if (registration.privacyPolicyUrl !== undefined && registration.privacyPolicyUrl !== null
    && typeof registration.privacyPolicyUrl !== "string") {
    throw new TypeError("The privacy policy URL must be a string or null.");
  }
  if (registration.frequency !== undefined && registration.frequency !== null && typeof registration.frequency !== "string") {
    throw new TypeError("The frequency must be a string or null.");
  }
  if (registration.dataSharingStatement !== undefined && registration.dataSharingStatement !== null
    && typeof registration.dataSharingStatement !== "string") {
    throw new TypeError("The data-sharing statement must be a string or null.");
  }
  if (typeof rules !== "object" || rules === null) {
    throw new TypeError("A rules table is required.");
  }

  const report = new DeliverabilityReport();
  const description = registration.description.trim();
  const brand = registration.brand.trim();
  const useCase = registration.useCase.trim();

  if (description === "") {
    report.add(new DeliverabilityFinding("campaign.description.missing", DeliverabilitySeverity.Error, "The campaign needs a description.", "description", Docs.tenDlc));
  } else {
    if (description.length < rules.minimumDescriptionLength) {
      report.add(new DeliverabilityFinding("campaign.description.too-short", DeliverabilitySeverity.Error, "The campaign description is shorter than the minimum the carriers accept.", `${description.length} characters`, Docs.tenDlc));
    }
    if (isVague(description, rules.vagueTerms)) {
      report.add(new DeliverabilityFinding("campaign.description.vague", DeliverabilitySeverity.Warning, "The campaign description is too vague to review; name what the messages contain.", description, Docs.tenDlc));
    }
  }

  for (const match of shortenerMatches(description, rules.publicShorteners)) {
    report.add(new DeliverabilityFinding("campaign.shortener.public", DeliverabilitySeverity.Warning, "A public link shortener hides the destination from the carriers.", match, Docs.tenDlc));
  }

  if (brand === "") {
    report.add(new DeliverabilityFinding("campaign.brand.missing", DeliverabilitySeverity.Error, "The campaign needs a brand.", "brand", Docs.tenDlc));
  }

  const selected = rules.useCases.find((entry) => entry.name.toLowerCase() === useCase.toLowerCase());
  if (selected === undefined) {
    report.add(new DeliverabilityFinding("campaign.use-case.invalid", DeliverabilitySeverity.Error, "The use case is not one The Campaign Registry accepts.", useCase, Docs.tenDlc));
  } else if (description !== ""
    && selected.descriptionKeywords.every((keyword) => !description.toLowerCase().includes(keyword.toLowerCase()))) {
    report.add(new DeliverabilityFinding("campaign.use-case.mismatch", DeliverabilitySeverity.Warning, "The description does not match the use case, so the carriers may reject the registration.", useCase, Docs.tenDlc));
  }

  if (registration.sampleMessages.length < rules.minimumSampleMessages) {
    report.add(new DeliverabilityFinding("campaign.samples.missing", DeliverabilitySeverity.Error, "The campaign needs at least two sample messages.", `${registration.sampleMessages.length} messages`, Docs.tenDlc));
  }
  for (const sample of registration.sampleMessages) {
    if (typeof sample !== "string") {
      throw new TypeError("A sample message must be a string.");
    }
    if (!hasKeyword(sample, rules.optOutKeywords)) {
      report.add(new DeliverabilityFinding("campaign.sample.opt-out", DeliverabilitySeverity.Error, "A sample message has no opt-out instruction.", sample, Docs.tenDlc));
    }
    if (!hasKeyword(sample, rules.helpKeywords)) {
      report.add(new DeliverabilityFinding("campaign.sample.help", DeliverabilitySeverity.Warning, "A sample message has no HELP instruction.", sample, Docs.tenDlc));
    }
    if (brand !== "" && contains(sample, [brand]) === null) {
      report.add(new DeliverabilityFinding("campaign.brand.sample", DeliverabilitySeverity.Warning, "A sample message does not name the brand.", sample, Docs.tenDlc));
    }
    for (const match of shortenerMatches(sample, rules.publicShorteners)) {
      report.add(new DeliverabilityFinding("campaign.shortener.public", DeliverabilitySeverity.Warning, "A public link shortener hides the destination from the carriers.", match, Docs.tenDlc));
    }
  }

  const optIn = registration.optInDescription.trim();
  if (optIn === "") {
    report.add(new DeliverabilityFinding("campaign.opt-in.missing", DeliverabilitySeverity.Error, "The campaign needs an opt-in description.", "optInDescription", Docs.tenDlc));
  } else {
    if (optIn.length < rules.minimumOptInLength) {
      report.add(new DeliverabilityFinding("campaign.opt-in.too-short", DeliverabilitySeverity.Warning, "The campaign opt-in description is shorter than the minimum.", `${optIn.length} characters`, Docs.tenDlc));
    }
    const verbal = contains(optIn, rules.verbalOptInPhrases);
    if (verbal !== null) {
      report.add(new DeliverabilityFinding("campaign.opt-in.verbal", DeliverabilitySeverity.Error, "The opt-in is verbal or implied; the carriers require a recorded, express consent.", verbal, Docs.tenDlc));
    }
  }

  const privacy = typeof registration.privacyPolicyUrl === "string" ? registration.privacyPolicyUrl.trim() : "";
  if (privacy === "") {
    report.add(new DeliverabilityFinding("campaign.privacy.missing", DeliverabilitySeverity.Error, "The campaign needs a privacy policy URL.", "privacyPolicyUrl", Docs.tenDlc));
  } else if (!privacy.toLowerCase().startsWith("https://")) {
    report.add(new DeliverabilityFinding("campaign.privacy.insecure", DeliverabilitySeverity.Error, "The privacy policy URL must use https.", privacy, Docs.tenDlc));
  }

  const statement = typeof registration.dataSharingStatement === "string" ? registration.dataSharingStatement.trim() : "";
  if (statement === "" || contains(statement, rules.dataSharingPhrases) === null) {
    report.add(new DeliverabilityFinding("campaign.data-sharing.missing", DeliverabilitySeverity.Warning, "The registration needs the SMS data-sharing statement for the privacy policy.", statement === "" ? "dataSharingStatement" : statement, Docs.tenDlc));
  }

  const frequency = typeof registration.frequency === "string" ? registration.frequency.trim() : "";
  if (frequency === "" || contains(frequency, rules.frequencyWords) === null) {
    report.add(new DeliverabilityFinding("campaign.frequency.missing", DeliverabilitySeverity.Warning, "The registration must state how often the messages arrive.", frequency === "" ? "frequency" : frequency, Docs.tenDlc));
  } else {
    const perMonth = messagesPerMonth(frequency);
    if (perMonth !== null && perMonth > rules.maximumMessagesPerMonth) {
      report.add(new DeliverabilityFinding("campaign.frequency.excessive", DeliverabilitySeverity.Warning, "The stated frequency is more than the carriers expect for one campaign.", frequency, Docs.tenDlc));
    }
  }

  if (report.errorCount === 0) {
    report.add(new DeliverabilityFinding("campaign.valid", DeliverabilitySeverity.Info, "The campaign registration looks ready.", description, Docs.tenDlc));
  }

  return report;
}

function contains(text, phrases) {
  const lowered = text.toLowerCase();
  for (const phrase of phrases) {
    if (lowered.includes(phrase.toLowerCase())) {
      return phrase;
    }
  }
  return null;
}

function hasKeyword(text, keywords) {
  return contains(text, keywords) !== null;
}

function isVague(description, vagueTerms) {
  const words = description.toLowerCase().split(/[^a-z0-9]+/).filter((word) => word !== "");
  const specific = words.filter((word) => word.length >= 4 && !vagueTerms.some((term) => term.toLowerCase() === word));
  return specific.length < 3;
}

function shortenerMatches(text, shorteners) {
  const pattern = new RegExp(`(?<![a-z0-9.-])(${shorteners.map(escapeRegExp).join("|")})(?![a-z0-9.-])`, "gi");
  return [...text.matchAll(pattern)].map((match) => match[0]);
}

function escapeRegExp(text) {
  return text.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

function messagesPerMonth(frequency) {
  const match = /(\d+)\s*(?:messages?|msgs?|texts?)?\s*(?:per|\/)\s*month/i.exec(frequency);
  return match === null ? null : Number(match[1]);
}
